namespace BeautySalon.Api.Controllers;

using BeautySalon.Application.Customers.Queries;
using BeautySalon.Application.Salons.DTOs;
using MediatR;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class CustomersController : ControllerBase
{
    private readonly IMediator _mediator;

    public CustomersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("by-email/{email}/salons")]
    [ProducesResponseType(typeof(List<CustomerSalonDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<List<CustomerSalonDto>>> GetSalonsByEmail(string email)
    {
        var result = await _mediator.Send(new GetCustomerSalonsByEmailQuery(email));
        return Ok(result);
    }
}