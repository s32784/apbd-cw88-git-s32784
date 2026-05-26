using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using task8.Data;
using task8.DTOs;

namespace task8.Controllers;

[ApiController]
[Route("api/students")]
public class StudentsController(UniversityTasksDbContext db) : ControllerBase
{
    [HttpGet("{idStudent}/dashboard")]
    public async Task<IActionResult> GetDashboard(int idStudent)
    {
        var student = await db.Students
            .AsNoTracking()
            .Include(s => s.Enrollments)
            .ThenInclude(e => e.Course)
            .Include(s => s.Submissions)
            .ThenInclude(sub => sub.Assignment)
            .FirstOrDefaultAsync(s => s.StudentId == idStudent);

        if (student == null)
            return NotFound("Student not found.");

        var dto = new StudentDashboardDto
        {
            StudentId = student.StudentId,
            IndexNumber = student.IndexNumber,
            FullName = student.FullName,   //partial class
            IsActive = student.IsActive,
            Enrollments = student.Enrollments.Select(e => new EnrollmentInfoDto
            {
                CourseId = e.CourseId,
                CourseName = e.Course.Name,
                Status = e.Status
            }).ToList(),
            Submissions = student.Submissions.Select(s => new SubmissionInfoDto
            {
                SubmissionId = s.SubmissionId,
                AssignmentTitle = s.Assignment.Title,
                Status = s.Status,
                Score = s.Score
            }).ToList()
        };

        return Ok(dto);
    }
}