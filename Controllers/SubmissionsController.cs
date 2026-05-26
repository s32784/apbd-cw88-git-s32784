using Microsoft.AspNetCore.Mvc;
using task8.DTOs;
using task8.Services;

namespace task8.Controllers;

[ApiController]
[Route("api/submissions")]
public class SubmissionsController(SubmissionService service) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSubmissionDto dto)
    {
        var (success, error, result) = await service.CreateAsync(dto);
        if (!success)
            return BadRequest(error);

        return CreatedAtAction(nameof(Create), new { id = result!.SubmissionId }, result);
    }
    
    [HttpPut("{idSubmission}/grade")]
    public async Task<IActionResult> Grade(int idSubmission, [FromBody] GradeSubmissionDto dto)
    {
        var (success, error) = await service.GradeAsync(idSubmission, dto);
        if (!success)
        {
            if (error!.Contains("not found")) return NotFound(error);
            return BadRequest(error);
        }
        return Ok("Submission graded.");
    }
    
    [HttpDelete("{idSubmission}")]
    public async Task<IActionResult> Delete(int idSubmission)
    {
        var (success, error) = await service.DeleteAsync(idSubmission);
        if (!success)
        {
            if (error!.Contains("not found")) return NotFound(error);
            return BadRequest(error);
        }
        return NoContent();
    }
}