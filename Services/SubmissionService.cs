

using Microsoft.EntityFrameworkCore;
using task8.Data;
using task8.DTOs;
using task8.Models;

namespace task8.Services;

public class SubmissionService(UniversityTasksDbContext db)
{
    public async Task<(bool success, string? error, SubmissionDto? result)> CreateAsync(CreateSubmissionDto dto)
    {
        var student = await db.Students.FindAsync(dto.StudentId);
        if (student == null)
            return (false, "Student not found.", null);
        if (!student.IsActive)
            return (false, "Student is not active.", null);
        
        var assignment = await db.Assignments
            .Include(a => a.Course)
            .FirstOrDefaultAsync(a => a.AssignmentId == dto.AssignmentId);
        if (assignment == null)
            return (false, "Assignment not found.", null);
        if (!assignment.IsPublished)
            return (false, "Assignment is not published.", null);
        
        var enrolled = await db.Enrollments.AnyAsync(e =>
            e.StudentId == dto.StudentId &&
            e.CourseId == assignment.CourseId &&
            (e.Status == "Active" || e.Status == "Completed"));
        if (!enrolled)
            return (false, "Student is not enrolled in the course.", null);
        
        var alreadySubmitted = await db.Submissions.AnyAsync(s =>
            s.AssignmentId == dto.AssignmentId && s.StudentId == dto.StudentId);
        if (alreadySubmitted)
            return (false, "Student already submitted this assignment.", null);
        
        if (string.IsNullOrWhiteSpace(dto.RepositoryUrl) || !dto.RepositoryUrl.StartsWith("https://"))
            return (false, "RepositoryUrl must start with https://.", null);

        var now = DateTime.UtcNow;
        var status = assignment.DueDate < now ? "Late" : "Submitted";

        var submission = new Submission
        {
            AssignmentId = dto.AssignmentId,
            StudentId = dto.StudentId,
            RepositoryUrl = dto.RepositoryUrl,
            SubmittedAt = now,
            Status = status
        };

        db.Submissions.Add(submission);
        await db.SaveChangesAsync();

        var result = new SubmissionDto
        {
            SubmissionId = submission.SubmissionId,
            StudentName = student.FullName,
            AssignmentTitle = assignment.Title,
            RepositoryUrl = submission.RepositoryUrl,
            Status = submission.Status,
            Score = submission.Score,
            Feedback = submission.Feedback
        };

        return (true, null, result);
    }
    
    public async Task<(bool success, string? error)> GradeAsync(int id, GradeSubmissionDto dto)
    {
        var submission = await db.Submissions
            .Include(s => s.Assignment)
            .FirstOrDefaultAsync(s => s.SubmissionId == id);

        if (submission == null)
            return (false, "Submission not found.");
        if (dto.Score < 0)
            return (false, "Score cannot be negative.");
        if (dto.Score > submission.Assignment.MaxPoints)
            return (false, $"Score cannot exceed MaxPoints ({submission.Assignment.MaxPoints}).");
        
        submission.Score = dto.Score;
        submission.Feedback = dto.Feedback;
        submission.Status = "Graded";

        await db.SaveChangesAsync();
        return (true, null);
    }
    
    public async Task<(bool success, string? error)> DeleteAsync(int id)
    {
        var submission = await db.Submissions.FindAsync(id);
        if (submission == null)
            return (false, "Submission not found.");
        if (submission.Status == "Graded")
            return (false, "Cannot delete a graded submission.");

        db.Submissions.Remove(submission);
        await db.SaveChangesAsync();
        return (true, null);
    }
}