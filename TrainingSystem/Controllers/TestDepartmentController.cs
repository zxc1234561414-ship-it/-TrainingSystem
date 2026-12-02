
using Microsoft.AspNetCore.Mvc;
using TrainingSystem.Services.SSO;

namespace TrainingSystem.Controllers;

[ApiController]
[Route("api/[controller]")]
public class TestDepartmentController : ControllerBase
{
    private readonly SsoDepartmentService _departmentService;

    public TestDepartmentController(
        SsoDepartmentService departmentService)
    {
        _departmentService = departmentService;
    }

    [HttpGet("{departmentId}")]
    public async Task<IActionResult> Get(int departmentId)
    {
        var ids = await _departmentService
            .GetDepartmentAndDescendantIdsAsync(departmentId);

        return Ok(ids);
    }
}
