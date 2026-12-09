namespace BeautySalon.Api.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using BeautySalon.Api.Auth;
using BeautySalon.Api.DTOs;
using BeautySalon.Application.Common.Interfaces;
using BeautySalon.Domain.Entities;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class OperatorsController : ControllerBase
{
    private readonly ISalonDbContext _context;
    private readonly ICurrentUser _currentUser;

    public OperatorsController(ISalonDbContext context, ICurrentUser currentUser)
    {
        _context = context;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Verifica che l'utente possa accedere all'operatore: in lettura basta far parte dello staff del salone,
    /// in scrittura serve essere SalonAdmin di quel salone (o Admin globale). Null = accesso consentito.
    /// </summary>
    private async Task<ActionResult?> CheckOperatorAccessAsync(Guid operatorId, bool write, CancellationToken ct)
    {
        var salonId = await _context.Operators
            .AsNoTracking()
            .Where(o => o.Id == operatorId)
            .Select(o => (Guid?)o.SalonId)
            .FirstOrDefaultAsync(ct);

        if (salonId is null)
            return NotFound($"Operatore con ID {operatorId} non trovato.");

        var allowed = write ? _currentUser.IsSalonAdminOf(salonId.Value) : _currentUser.IsStaffOf(salonId.Value);
        return allowed ? null : Forbid();
    }

    // GET: api/operators?salonId={guid}
    [HttpGet]
    public async Task<ActionResult<IEnumerable<OperatorResponse>>> GetAll([FromQuery] Guid? salonId, CancellationToken ct)
    {
        // Email e telefono degli operatori sono visibili solo allo staff del salone.
        if (salonId.HasValue)
        {
            if (!_currentUser.IsStaffOf(salonId.Value)) return Forbid();
        }
        else if (!_currentUser.IsAdmin)
        {
            return BadRequest("Specificare salonId.");
        }

        var query = _context.Operators.AsNoTracking();

        if (salonId.HasValue)
        {
            query = query.Where(o => o.SalonId == salonId.Value);
        }

        var operators = await query
            .Select(o => new OperatorResponse(
                o.Id,
                o.SalonId,
                o.FirstName,
                o.LastName,
                o.Email,
                o.PhoneNumber,
                o.Role.ToString(),
                o.IsActive
            ))
            .ToListAsync(ct);

        return Ok(operators);
    }

    // GET: api/operators/{id}
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OperatorResponse>> GetById(Guid id, CancellationToken ct)
    {
        var op = await _context.Operators
            .AsNoTracking()
            .FirstOrDefaultAsync(o => o.Id == id, ct);

        if (op is null)
            return NotFound($"Operatore con ID {id} non trovato.");

        if (!_currentUser.IsStaffOf(op.SalonId)) return Forbid();

        return Ok(new OperatorResponse(
            op.Id,
            op.SalonId,
            op.FirstName,
            op.LastName,
            op.Email,
            op.PhoneNumber,
            op.Role.ToString(),
            op.IsActive
        ));
    }

    // POST: api/operators
    [HttpPost]
    public async Task<ActionResult<OperatorResponse>> Create(CreateOperatorRequest request, CancellationToken ct)
    {
        if (!_currentUser.IsSalonAdminOf(request.SalonId)) return Forbid();

        if (string.IsNullOrWhiteSpace(request.Email))
            return BadRequest("Email obbligatoria.");

        var salonExists = await _context.Salons.AnyAsync(s => s.Id == request.SalonId, ct);
        if (!salonExists)
            return BadRequest("Il salone specificato non esiste.");

        var emailExists = await _context.Operators
            .AnyAsync(o => o.SalonId == request.SalonId && o.Email.ToLower() == request.Email.ToLower(), ct);
        if (emailExists)
            return Conflict("Un operatore con questa email è già presente in questo salone.");

        var op = new Operator
        {
            SalonId = request.SalonId,
            FirstName = request.FirstName,
            LastName = request.LastName,
            Email = request.Email.Trim().ToLowerInvariant(),
            PhoneNumber = request.PhoneNumber,
            Role = request.Role,
            IsActive = true
        };

        _context.Operators.Add(op);

        // RF-AUTH-06: crea/collega l'utente di sistema e assegna il ruolo Operator per questo salone,
        // così l'operatore può accedere con il proprio account Google e vedere la propria agenda.
        var operatorEmail = op.Email;
        var operatorUser = await _context.Users.Include(u => u.UserRoles)
            .FirstOrDefaultAsync(u => u.Email.ToLower() == operatorEmail, ct);
        if (operatorUser is null)
        {
            operatorUser = new User { Email = operatorEmail, FirstName = request.FirstName, LastName = request.LastName, IsActive = true };
            _context.Users.Add(operatorUser);
        }
        op.UserId = operatorUser.Id;

        var operatorRole = await _context.Roles.FirstOrDefaultAsync(r => r.Name == RoleNames.Operator, ct);
        if (operatorRole is not null &&
            !operatorUser.UserRoles.Any(ur => ur.RoleId == operatorRole.Id && ur.SalonId == request.SalonId))
        {
            // DbSet.Add: se l'utente esiste già (es. è anche cliente) la collezione genererebbe un UPDATE su una riga inesistente
            _context.UserRoles.Add(new UserRole { UserId = operatorUser.Id, RoleId = operatorRole.Id, SalonId = request.SalonId });
        }

        await _context.SaveChangesAsync(ct);

        var response = new OperatorResponse(
            op.Id,
            op.SalonId,
            op.FirstName,
            op.LastName,
            op.Email,
            op.PhoneNumber,
            op.Role.ToString(),
            op.IsActive
        );

        return CreatedAtAction(nameof(GetById), new { id = op.Id }, response);
    }

    // PUT: api/operators/{id}
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateOperatorRequest request, CancellationToken ct)
    {
        var op = await _context.Operators.FirstOrDefaultAsync(o => o.Id == id, ct);
        if (op is null)
            return NotFound($"Operatore con ID {id} non trovato.");

        if (!_currentUser.IsSalonAdminOf(op.SalonId)) return Forbid();

        op.FirstName = request.FirstName;
        op.LastName = request.LastName;
        op.PhoneNumber = request.PhoneNumber;
        op.Role = request.Role;
        op.IsActive = request.IsActive;

        await _context.SaveChangesAsync(ct);
        return NoContent();
    }

    // GET: api/operators/{id}/schedules
    [HttpGet("{id:guid}/schedules")]
    public async Task<ActionResult<IEnumerable<WorkingScheduleDto>>> GetSchedules(Guid id, CancellationToken ct)
    {
        var denied = await CheckOperatorAccessAsync(id, write: false, ct);
        if (denied is not null) return denied;

        var schedules = await _context.WorkingSchedules
            .AsNoTracking()
            .Where(ws => ws.OperatorId == id)
            .OrderBy(ws => ws.DayOfWeek)
            .Select(ws => new WorkingScheduleDto(
                ws.DayOfWeek,
                ws.StartTime,
                ws.EndTime,
                ws.BreakStartTime,
                ws.BreakEndTime
            ))
            .ToListAsync(ct);

        return Ok(schedules);
    }

    // PUT: api/operators/{id}/schedules
    [HttpPut("{id:guid}/schedules")]
    public async Task<IActionResult> SetSchedules(Guid id, SetWorkingSchedulesRequest request, CancellationToken ct)
    {
        var denied = await CheckOperatorAccessAsync(id, write: true, ct);
        if (denied is not null) return denied;

        var operatorExists = await _context.Operators.AnyAsync(o => o.Id == id, ct);
        if (!operatorExists)
            return NotFound($"Operatore con ID {id} non trovato.");

        // Sostituzione atomica del piano orario settimanale
        var existingSchedules = await _context.WorkingSchedules
            .Where(ws => ws.OperatorId == id)
            .ToListAsync(ct);

        _context.WorkingSchedules.RemoveRange(existingSchedules);

        foreach (var item in request.Schedules)
        {
            _context.WorkingSchedules.Add(new WorkingSchedule
            {
                OperatorId = id,
                DayOfWeek = item.DayOfWeek,
                StartTime = item.StartTime,
                EndTime = item.EndTime,
                BreakStartTime = item.BreakStartTime,
                BreakEndTime = item.BreakEndTime
            });
        }

        await _context.SaveChangesAsync(ct);
        return NoContent();
    }

    // GET: api/operators/{id}/absences
    [HttpGet("{id:guid}/absences")]
    public async Task<ActionResult<IEnumerable<OperatorAbsence>>> GetAbsences(Guid id, CancellationToken ct)
    {
        var denied = await CheckOperatorAccessAsync(id, write: false, ct);
        if (denied is not null) return denied;

        var absences = await _context.OperatorAbsences
            .AsNoTracking()
            .Where(a => a.OperatorId == id)
            .OrderBy(a => a.StartUtc)
            .ToListAsync(ct);

        return Ok(absences);
    }

    // POST: api/operators/{id}/absences
    [HttpPost("{id:guid}/absences")]
    public async Task<IActionResult> AddAbsence(Guid id, CreateAbsenceRequest request, CancellationToken ct)
    {
        var denied = await CheckOperatorAccessAsync(id, write: true, ct);
        if (denied is not null) return denied;

        var operatorExists = await _context.Operators.AnyAsync(o => o.Id == id, ct);
        if (!operatorExists)
            return NotFound($"Operatore con ID {id} non trovato.");

        if (request.StartUtc >= request.EndUtc)
            return BadRequest("La data di inizio deve precedere la data di fine.");

        var absence = new OperatorAbsence
        {
            OperatorId = id,
            StartUtc = request.StartUtc,
            EndUtc = request.EndUtc,
            Reason = request.Reason,
            Notes = request.Notes
        };

        _context.OperatorAbsences.Add(absence);
        await _context.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetAbsences), new { id }, absence);
    }

    // DELETE: api/operators/{id}/absences/{absenceId}
    [HttpDelete("{id:guid}/absences/{absenceId:guid}")]
    public async Task<IActionResult> DeleteAbsence(Guid id, Guid absenceId, CancellationToken ct)
    {
        var denied = await CheckOperatorAccessAsync(id, write: true, ct);
        if (denied is not null) return denied;

        var absence = await _context.OperatorAbsences
            .FirstOrDefaultAsync(a => a.Id == absenceId && a.OperatorId == id, ct);

        if (absence is null)
            return NotFound("Periodo di assenza non trovato.");

        _context.OperatorAbsences.Remove(absence);
        await _context.SaveChangesAsync(ct);

        return NoContent();
    }
}