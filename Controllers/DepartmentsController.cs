using HrApi.Dtos;
using HrApi.Services;
using HrApi.TimingFilterN;
using Microsoft.AspNetCore.Mvc;

namespace HrApi.Controllers;

// /api/departments — full CRUD for departments.
// The controller is only the HTTP layer: no business rules here.
// It calls the service; a failed Result<T> becomes an HTTP error through this.ToProblem(error).
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
[ServiceFilter(typeof(TimingFilter))]
public class DepartmentsController(IDepartmentService service, ILogger<DepartmentsController> logger) : ControllerBase
{
    // GET /api/departments
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<DepartmentResponse>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<DepartmentResponse>>> GetAll(CancellationToken ct) =>
        Ok(await service.GetAllAsync(ct));

    // GET /api/departments/2
    [HttpGet("{id:int}")]
    [ProducesResponseType<DepartmentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<DepartmentResponse>> GetById(int id, CancellationToken ct) =>
        await service.GetByIdAsync(id, ct) is { } department ? Ok(department) : NotFound();

    // POST /api/departments      body: { "name": "Design" }
    [HttpPost]
    [ProducesResponseType<DepartmentResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DepartmentResponse>> Create(CreateDepartmentRequest request, CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);
        if (!result.IsSuccess) return this.ToProblem(result.Error);

        logger.LogInformation("Created department {Id}", result.Value.Id);
        return CreatedAtAction(nameof(GetById), new { id = result.Value.Id }, result.Value);
    }

    // PUT /api/departments/2     body: { "name": "Platform" }
    [HttpPut("{id:int}")]
    [ProducesResponseType<DepartmentResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<DepartmentResponse>> Update(int id, UpdateDepartmentRequest request,
        CancellationToken ct)
    {
        var result = await service.UpdateAsync(id, request, ct);
        return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error);
    }

    // DELETE /api/departments/4
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var result = await service.DeleteAsync(id, ct);
        return result.IsSuccess ? NoContent() : this.ToProblem(result.Error);
    }
    // Error -> HTTP code mapping lives in ONE place for the whole app: ErrorHttpExtensions.ToProblem.
}
