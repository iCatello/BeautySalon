namespace BeautySalon.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BeautySalon.Api.DTOs;
using BeautySalon.Application.Common.Interfaces;
using BeautySalon.Domain.Entities;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class ServicesController : ControllerBase
{
    private readonly ISalonDbContext _context;
    private readonly ICurrentUser _currentUser;

    public ServicesController(ISalonDbContext context, ICurrentUser currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    /// <summary>Solo SalonAdmin del salone proprietario del servizio (o Admin globale). Null = consentito.</summary>
    private async Task<ActionResult?> CheckServiceManagerAsync(Guid serviceId, CancellationToken ct)
    {
        var salonId = await _context.Services
            .AsNoTracking()
            .Where(s => s.Id == serviceId)
            .Select(s => (Guid?)s.SalonId)
            .FirstOrDefaultAsync(ct);

        if (salonId is null)
            return NotFound($"Servizio con ID {serviceId} non trovato.");

        return _currentUser.IsSalonAdminOf(salonId.Value) ? null : Forbid();
    }

    // GET: api/services?salonId={guid}
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ServiceResponse>>> GetAll([FromQuery] Guid? salonId, CancellationToken ct)
    {
        // Il listino di un salone è consultabile da ogni utente autenticato; l'elenco globale solo dall'Admin.
        if (!salonId.HasValue && !_currentUser.IsAdmin)
            return BadRequest("Specificare salonId.");

        var query = _context.Services.AsNoTracking();

        if (salonId.HasValue)
        {
            query = query.Where(s => s.SalonId == salonId.Value);

            // I servizi disattivati sono visibili solo allo staff del salone.
            if (!_currentUser.IsStaffOf(salonId.Value))
                query = query.Where(s => s.IsActive);
        }

        var services = await query
            .OrderBy(s => s.SortOrder).ThenBy(s => s.Name)
            .Select(s => new ServiceResponse(
                s.Id,
                s.SalonId,
                s.Name,
                s.Description,
                s.DefaultPrice,
                s.DefaultDurationMinutes,
                s.ProcessingTimeMinutes,
                s.BufferTimeMinutes,
                s.IsActive,
                s.Category,
                s.SortOrder
            ))
            .ToListAsync(ct);

        return Ok(services);
    }

    // GET: api/services/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ServiceResponse>> GetById(Guid id, CancellationToken ct)
    {
        var service = await _context.Services
            .AsNoTracking()
            .FirstOrDefaultAsync(s => s.Id == id, ct);

        if (service is null || (!service.IsActive && !_currentUser.IsStaffOf(service.SalonId)))
            return NotFound($"Servizio con ID {id} non trovato.");

        return Ok(new ServiceResponse(
            service.Id,
            service.SalonId,
            service.Name,
            service.Description,
            service.DefaultPrice,
            service.DefaultDurationMinutes,
            service.ProcessingTimeMinutes,
            service.BufferTimeMinutes,
            service.IsActive,
            service.Category,
            service.SortOrder
        ));
    }

    // POST: api/services
    [HttpPost]
    public async Task<ActionResult<ServiceResponse>> Create(CreateServiceRequest request, CancellationToken ct)
    {
        if (!_currentUser.IsSalonAdminOf(request.SalonId)) return Forbid();

        var salonExists = await _context.Salons.AnyAsync(s => s.Id == request.SalonId, ct);
        if (!salonExists)
            return BadRequest("Il salone specificato non esiste.");

        if (request.DefaultPrice < 0)
            return BadRequest("Il prezzo non può essere negativo.");

        if (request.DefaultDurationMinutes <= 0)
            return BadRequest("La durata del servizio deve essere maggiore di zero.");

        var service = new Service
        {
            SalonId = request.SalonId,
            Name = request.Name,
            Description = request.Description,
            DefaultPrice = request.DefaultPrice,
            DefaultDurationMinutes = request.DefaultDurationMinutes,
            ProcessingTimeMinutes = request.ProcessingTimeMinutes,
            BufferTimeMinutes = request.BufferTimeMinutes,
            Category = request.Category,
            SortOrder = request.SortOrder
        };

        _context.Services.Add(service);
        await _context.SaveChangesAsync(ct);

        var response = new ServiceResponse(
            service.Id,
            service.SalonId,
            service.Name,
            service.Description,
            service.DefaultPrice,
            service.DefaultDurationMinutes,
            service.ProcessingTimeMinutes,
            service.BufferTimeMinutes,
            service.IsActive,
            service.Category,
            service.SortOrder
        );

        return CreatedAtAction(nameof(GetById), new { id = service.Id }, response);
    }

    // PUT: api/services/{id}
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateServiceRequest request, CancellationToken ct)
    {
        var denied = await CheckServiceManagerAsync(id, ct);
        if (denied is not null) return denied;

        var service = await _context.Services.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (service is null)
            return NotFound($"Servizio con ID {id} non trovato.");

        if (request.DefaultPrice < 0 || request.DefaultDurationMinutes <= 0)
            return BadRequest("Valori di prezzo o durata non validi.");

        service.Name = request.Name;
        service.Description = request.Description;
        service.DefaultPrice = request.DefaultPrice;
        service.DefaultDurationMinutes = request.DefaultDurationMinutes;
        service.ProcessingTimeMinutes = request.ProcessingTimeMinutes;
        service.BufferTimeMinutes = request.BufferTimeMinutes;
        service.IsActive = request.IsActive;
        service.Category = request.Category;
        service.SortOrder = request.SortOrder;

        await _context.SaveChangesAsync(ct);
        return NoContent();
    }

    // DELETE: api/services/{id}
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var denied = await CheckServiceManagerAsync(id, ct);
        if (denied is not null) return denied;

        var service = await _context.Services.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (service is null)
            return NotFound($"Servizio con ID {id} non trovato.");

        // Prenotazioni future ancora attive: il servizio non si può togliere
        var hasActiveAppointments = await _context.AppointmentItems
            .AnyAsync(ai => ai.ServiceId == id
                            && ai.EndUtc > DateTime.UtcNow
                            && (ai.Appointment.Status == Domain.Common.Enums.AppointmentStatus.Confirmed
                                || ai.Appointment.Status == Domain.Common.Enums.AppointmentStatus.Draft), ct);

        if (hasActiveAppointments)
            return Conflict("Impossibile eliminare il servizio: esistono prenotazioni future associate. Annullale o spostale prima.");

        // Con storico (anche concluso o annullato) il vincolo del database impedisce l'eliminazione:
        // il servizio viene solo disattivato e non è più prenotabile.
        var hasHistory = await _context.AppointmentItems.AnyAsync(ai => ai.ServiceId == id, ct);
        if (hasHistory)
        {
            service.IsActive = false;
            await _context.SaveChangesAsync(ct);
            return Ok(new { deactivated = true, message = "Il servizio ha uno storico: è stato disattivato invece di essere eliminato." });
        }

        _context.Services.Remove(service);
        await _context.SaveChangesAsync(ct);
        return NoContent();
    }

    // POST: api/services/{id}/operators (Assegna o aggiorna operatore per questo servizio)
    [HttpPost("{id:guid}/operators")]
    public async Task<ActionResult<OperatorServiceResponse>> AssignOperator(Guid id, AssignOperatorServiceRequest request, CancellationToken ct)
    {
        var denied = await CheckServiceManagerAsync(id, ct);
        if (denied is not null) return denied;

        var service = await _context.Services.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (service is null)
            return NotFound($"Servizio con ID {id} non trovato.");

        var op = await _context.Operators.FirstOrDefaultAsync(o => o.Id == request.OperatorId, ct);
        if (op is null)
            return NotFound($"Operatore con ID {request.OperatorId} non trovato.");

        if (op.SalonId != service.SalonId)
            return BadRequest("L'operatore e il servizio devono appartenere allo stesso salone.");

        var link = await _context.OperatorServices
            .FirstOrDefaultAsync(os => os.ServiceId == id && os.OperatorId == request.OperatorId, ct);

        if (link is null)
        {
            link = new OperatorService
            {
                ServiceId = id,
                OperatorId = request.OperatorId,
                CustomDurationMinutes = request.CustomDurationMinutes,
                CustomPrice = request.CustomPrice
            };
            _context.OperatorServices.Add(link);
        }
        else
        {
            link.CustomDurationMinutes = request.CustomDurationMinutes;
            link.CustomPrice = request.CustomPrice;
        }

        await _context.SaveChangesAsync(ct);

        return Ok(new OperatorServiceResponse(
            op.Id,
            $"{op.FirstName} {op.LastName}",
            service.Id,
            service.Name,
            link.CustomDurationMinutes ?? service.DefaultDurationMinutes,
            link.CustomPrice ?? service.DefaultPrice,
            link.CustomDurationMinutes.HasValue || link.CustomPrice.HasValue
        ));
    }

    // GET: api/services/{id}/operators (Elenco operatori abilitati a erogare questo servizio)
    [HttpGet("{id:guid}/operators")]
    public async Task<ActionResult<IEnumerable<OperatorServiceResponse>>> GetOperatorsByService(Guid id, CancellationToken ct)
    {
        var service = await _context.Services.FirstOrDefaultAsync(s => s.Id == id, ct);
        if (service is null)
            return NotFound($"Servizio con ID {id} non trovato.");

        var list = await _context.OperatorServices
            .AsNoTracking()
            .Where(os => os.ServiceId == id)
            .Include(os => os.Operator)
            .Select(os => new OperatorServiceResponse(
                os.Operator.Id,
                $"{os.Operator.FirstName} {os.Operator.LastName}",
                service.Id,
                service.Name,
                os.CustomDurationMinutes ?? service.DefaultDurationMinutes,
                os.CustomPrice ?? service.DefaultPrice,
                os.CustomDurationMinutes.HasValue || os.CustomPrice.HasValue
            ))
            .ToListAsync(ct);

        return Ok(list);
    }

    // DELETE: api/services/{id}/operators/{operatorId} (Rimuove abilitazione operatore al servizio)
    [HttpDelete("{id:guid}/operators/{operatorId:guid}")]
    public async Task<IActionResult> RemoveOperator(Guid id, Guid operatorId, CancellationToken ct)
    {
        var denied = await CheckServiceManagerAsync(id, ct);
        if (denied is not null) return denied;

        var link = await _context.OperatorServices
            .FirstOrDefaultAsync(os => os.ServiceId == id && os.OperatorId == operatorId, ct);

        if (link is null)
            return NotFound("Associazione operatore-servizio non trovata.");

        _context.OperatorServices.Remove(link);
        await _context.SaveChangesAsync(ct);
        return NoContent();
    }
}