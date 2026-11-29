using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using TechSupportApi.DTOs;
using TechSupportApi.Services;

namespace TechSupportApi.Controllers;

[ApiController]
[Route("api/shuttles")]
public sealed class ShuttleController(IShuttleService service) : ControllerBase
{
    [HttpGet]
    [EndpointSummary("List shuttles")]
    [ProducesResponseType<IReadOnlyList<ShuttleMasterDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ShuttleMasterDto>>> GetAll(CancellationToken cancellationToken) =>
        Ok(await service.GetAllAsync(cancellationToken));

    [HttpGet("{id:long}")]
    [EndpointSummary("Get a shuttle by ID")]
    [ProducesResponseType<ShuttleMasterDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ShuttleMasterDto>> GetById(
        [Range(1, long.MaxValue)] long id, CancellationToken cancellationToken)
    {
        var shuttle = await service.GetByIdAsync(id, cancellationToken);
        return shuttle is null ? NotFound() : Ok(shuttle);
    }

    [HttpGet("alarms")]
    [EndpointSummary("List shuttles whose latest telemetry reports an alarm")]
    [ProducesResponseType<IReadOnlyList<ShuttleAlarmDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ShuttleAlarmDto>>> GetAlarms(CancellationToken cancellationToken) =>
        Ok(await service.GetAlarmsAsync(cancellationToken));

    [HttpPost]
    [EndpointSummary("Create a shuttle")]
    [ProducesResponseType<ShuttleMasterDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ShuttleMasterDto>> Create(
        CreateShuttleRequest request, CancellationToken cancellationToken)
    {
        var shuttle = await service.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = shuttle.ShuttleId }, shuttle);
    }

    [HttpPut("{id:long}")]
    [EndpointSummary("Replace the editable fields of a shuttle")]
    [ProducesResponseType<ShuttleMasterDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ShuttleMasterDto>> Update(
        [Range(1, long.MaxValue)] long id, UpdateShuttleRequest request, CancellationToken cancellationToken)
    {
        var shuttle = await service.UpdateAsync(id, request, cancellationToken);
        return shuttle is null ? NotFound() : Ok(shuttle);
    }

    [HttpDelete("{id:long}")]
    [EndpointSummary("Delete a shuttle without telemetry or event history")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(
        [Range(1, long.MaxValue)] long id, CancellationToken cancellationToken) =>
        await service.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
