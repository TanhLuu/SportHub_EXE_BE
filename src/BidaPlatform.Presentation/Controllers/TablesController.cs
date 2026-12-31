using BidaPlatform.Application.Interfaces;
using System.Security.Claims;
using BidaPlatform.Application.Models.Tables.CreateTable;
using BidaPlatform.Application.Models.Tables.UpdateTable;
using BidaPlatform.Application.UseCases.Sessions.UpdatePayment;
using BidaPlatform.Application.UseCases.Sessions.ViewSessions;
using BidaPlatform.Application.UseCases.Sessions.ViewTableSessions;
using BidaPlatform.Application.UseCases.Tables.CreateTable;
using BidaPlatform.Application.UseCases.Tables.DeleteTable;
using BidaPlatform.Application.UseCases.Tables.RestoreTable;
using BidaPlatform.Application.UseCases.Tables.StartSession;
using BidaPlatform.Application.UseCases.Tables.StopSession;
using BidaPlatform.Application.UseCases.Tables.PingDevice;
using BidaPlatform.Application.UseCases.Tables.UpdateTable;
using BidaPlatform.Application.UseCases.Tables.ViewTables;
using BidaPlatform.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BidaPlatform.Presentation.Controllers;

[ApiController]
[Route("api/tables")]
[Authorize(Roles = "SuperAdmin,Manager,Staff")]
public class TablesController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ICurrentUserContext _currentUser;

    public TablesController(IMediator mediator, ICurrentUserContext currentUser)
    {
        _mediator = mediator;
        _currentUser = currentUser;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] Guid venueId, [FromQuery] bool activeOnly = false)
    {
        var result = await _mediator.Send(new ReadAllTablesQuery(_currentUser.UserId, venueId, activeOnly));
        return Ok(result);
    }

    [HttpPost]
    [Authorize(Roles = "SuperAdmin,Manager")]
    public async Task<IActionResult> Create([FromQuery] Guid venueId, [FromBody] CreateTableRequest request)
    {
        await _mediator.Send(new CreateTableCommand(
            _currentUser.UserId,
            venueId,
            request.Name,
            request.Type,
            request.PricePerHour,
            request.DeviceIpAddress,
            request.DeviceName));
        return StatusCode(201);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Manager")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTableRequest request)
    {
        await _mediator.Send(new UpdateTableCommand(_currentUser.UserId, id, request));
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "SuperAdmin,Manager")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _mediator.Send(new DeleteTableCommand(_currentUser.UserId, id));
        return NoContent();
    }

    [HttpPatch("{id:guid}/restore")]
    [Authorize(Roles = "SuperAdmin,Manager")]
    public async Task<IActionResult> Restore(Guid id)
    {
        await _mediator.Send(new RestoreTableCommand(_currentUser.UserId, id));
        return NoContent();
    }

    [HttpPost("{id:guid}/start")]
    public async Task<IActionResult> StartSession(Guid id)
    {
        await _mediator.Send(new StartSessionCommand(_currentUser.UserId, id));
        return Ok(new { message = "Đã bật đèn và bắt đầu session." });
    }

    [HttpPost("{id:guid}/stop")]
    public async Task<IActionResult> StopSession(Guid id, [FromBody] StopSessionBody? body = null)
    {
        var result = await _mediator.Send(new StopSessionCommand(_currentUser.UserId, id, body?.Note, body?.PaymentMethod));
        return Ok(result);
    }

    public record StopSessionBody(string? Note, BilliardPaymentMethod? PaymentMethod = null);

    [HttpPatch("sessions/{sessionId:guid}/payment")]
    public async Task<IActionResult> UpdateSessionPayment(Guid sessionId, [FromBody] UpdatePaymentBody? body)
    {
        if (body is null) return BadRequest("Request body is required.");
        await _mediator.Send(new UpdateSessionPaymentCommand(_currentUser.UserId, sessionId, body.PaymentMethod, body.MarkAsPaid));
        return NoContent();
    }

    public record UpdatePaymentBody(BilliardPaymentMethod? PaymentMethod = null, bool MarkAsPaid = false);

    [HttpPost("{id:guid}/device/ping")]
    public async Task<IActionResult> PingDevice(Guid id)
    {
        return Ok(await _mediator.Send(new PingDeviceCommand(_currentUser.UserId, id)));
    }

    [HttpGet("sessions")]
    public async Task<IActionResult> GetAllSessions([FromQuery] Guid venueId)
    {
        var result = await _mediator.Send(new ReadAllSessionsQuery(_currentUser.UserId, venueId));
        return Ok(result);
    }

    [HttpGet("{id:guid}/sessions")]
    public async Task<IActionResult> GetTableSessions(Guid id)
    {
        var result = await _mediator.Send(new ReadTableSessionsQuery(_currentUser.UserId, id));
        return Ok(result);
    }
}
