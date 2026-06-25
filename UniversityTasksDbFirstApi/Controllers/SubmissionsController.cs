using Microsoft.AspNetCore.Mvc;
using UniversityTasksDbFirstApi.DTOs;
using UniversityTasksDbFirstApi.Services;

namespace UniversityTasksDbFirstApi.Controllers;

[ApiController]
[Route("api/submissions")]
public class SubmissionsController : ControllerBase
{
    private readonly ISubmissionService _service;

    public SubmissionsController(ISubmissionService service)
    {
        _service = service;
    }

    // POST /api/submissions
    [HttpPost]
    public async Task<ActionResult<SubmissionDto>> Create([FromBody] CreateSubmissionDto dto)
    {
        var result = await _service.CreateAsync(dto);

        return result.Status switch
        {
            ResultStatus.Success => CreatedAtAction(nameof(Create),
                new { id = result.Value!.SubmissionId }, result.Value),
            ResultStatus.NotFound => NotFound(result.Error),
            ResultStatus.Conflict => Conflict(result.Error),
            _ => BadRequest(result.Error)
        };
    }

    // PUT /api/submissions/{idSubmission}/grade
    [HttpPut("{idSubmission:int}/grade")]
    public async Task<ActionResult<SubmissionDto>> Grade(int idSubmission, [FromBody] GradeSubmissionDto dto)
    {
        var result = await _service.GradeAsync(idSubmission, dto);

        return result.Status switch
        {
            ResultStatus.Success => Ok(result.Value),
            ResultStatus.NotFound => NotFound(result.Error),
            _ => BadRequest(result.Error)
        };
    }

    // DELETE /api/submissions/{idSubmission}
    [HttpDelete("{idSubmission:int}")]
    public async Task<IActionResult> Delete(int idSubmission)
    {
        var result = await _service.DeleteAsync(idSubmission);

        return result.Status switch
        {
            ResultStatus.Success => NoContent(),
            ResultStatus.NotFound => NotFound(result.Error),
            _ => BadRequest(result.Error)
        };
    }
}
