using Microsoft.EntityFrameworkCore;
using UniversityTasksDbFirstApi.Data;
using UniversityTasksDbFirstApi.DTOs;
using UniversityTasksDbFirstApi.Models;

namespace UniversityTasksDbFirstApi.Services;

public class SubmissionService : ISubmissionService
{
    private readonly UniversityTasksDbContext _db;

    public SubmissionService(UniversityTasksDbContext db)
    {
        _db = db;
    }

    public async Task<ServiceResult<SubmissionDto>> CreateAsync(CreateSubmissionDto dto)
    {
        // RepositoryUrl cannot be blank and should start with https://.
        if (string.IsNullOrWhiteSpace(dto.RepositoryUrl) ||
            !dto.RepositoryUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            return ServiceResult<SubmissionDto>.Validation("RepositoryUrl must not be blank and must start with https://.");
        }

        // The student must exist.
        var student = await _db.Students.FirstOrDefaultAsync(s => s.StudentId == dto.StudentId);
        if (student is null)
        {
            return ServiceResult<SubmissionDto>.NotFound($"Student {dto.StudentId} does not exist.");
        }

        // The student must be active.
        if (!student.IsActive)
        {
            return ServiceResult<SubmissionDto>.Validation("Student is not active.");
        }

        // The assignment must exist and be published.
        var assignment = await _db.Assignments.FirstOrDefaultAsync(a => a.AssignmentId == dto.AssignmentId);
        if (assignment is null)
        {
            return ServiceResult<SubmissionDto>.NotFound($"Assignment {dto.AssignmentId} does not exist.");
        }

        if (!assignment.IsPublished)
        {
            return ServiceResult<SubmissionDto>.Validation("Assignment is not published.");
        }

        // The student must be enrolled in the course that owns the assignment
        // with status Active or Completed.
        var isEnrolled = await _db.Enrollments.AnyAsync(e =>
            e.StudentId == dto.StudentId &&
            e.CourseId == assignment.CourseId &&
            (e.Status == "Active" || e.Status == "Completed"));

        if (!isEnrolled)
        {
            return ServiceResult<SubmissionDto>.Validation(
                "Student is not enrolled (Active/Completed) in the course that owns this assignment.");
        }

        // The same student cannot submit the same assignment twice.
        var alreadySubmitted = await _db.Submissions.AnyAsync(s =>
            s.AssignmentId == dto.AssignmentId && s.StudentId == dto.StudentId);

        if (alreadySubmitted)
        {
            return ServiceResult<SubmissionDto>.Conflict("This student has already submitted this assignment.");
        }

        var now = DateTime.Now;
        var submission = new Submission
        {
            AssignmentId = dto.AssignmentId,
            StudentId = dto.StudentId,
            RepositoryUrl = dto.RepositoryUrl,
            SubmittedAt = now,
            // If the current time is after DueDate, set status to Late; otherwise Submitted.
            Status = now > assignment.DueDate ? "Late" : "Submitted",
            Score = null,
            Feedback = null
        };

        _db.Submissions.Add(submission);
        await _db.SaveChangesAsync();

        return ServiceResult<SubmissionDto>.Ok(new SubmissionDto
        {
            SubmissionId = submission.SubmissionId,
            StudentId = student.StudentId,
            StudentName = student.FullName,
            AssignmentId = assignment.AssignmentId,
            AssignmentTitle = assignment.Title,
            RepositoryUrl = submission.RepositoryUrl,
            Status = submission.Status,
            Score = submission.Score,
            Feedback = submission.Feedback
        });
    }

    public async Task<ServiceResult<SubmissionDto>> GradeAsync(int submissionId, GradeSubmissionDto dto)
    {
        // Load the entity tracked by the Change Tracker (no AsNoTracking here, on purpose).
        var submission = await _db.Submissions
            .Include(s => s.Assignment)
            .Include(s => s.Student)
            .FirstOrDefaultAsync(s => s.SubmissionId == submissionId);

        if (submission is null)
        {
            return ServiceResult<SubmissionDto>.NotFound($"Submission {submissionId} does not exist.");
        }

        // The score cannot be lower than 0.
        if (dto.Score < 0)
        {
            return ServiceResult<SubmissionDto>.Validation("Score cannot be lower than 0.");
        }

        // The score cannot be higher than the assignment's MaxPoints.
        if (dto.Score > submission.Assignment.MaxPoints)
        {
            return ServiceResult<SubmissionDto>.Validation(
                $"Score cannot be higher than the assignment's MaxPoints ({submission.Assignment.MaxPoints}).");
        }

        // Change Tracker in action: mutate the loaded entity, then SaveChangesAsync()
        // generates the UPDATE for only the changed columns.
        submission.Score = dto.Score;
        submission.Feedback = dto.Feedback;
        submission.Status = "Graded";

        await _db.SaveChangesAsync();

        return ServiceResult<SubmissionDto>.Ok(new SubmissionDto
        {
            SubmissionId = submission.SubmissionId,
            StudentId = submission.StudentId,
            StudentName = submission.Student.FullName,
            AssignmentId = submission.AssignmentId,
            AssignmentTitle = submission.Assignment.Title,
            RepositoryUrl = submission.RepositoryUrl,
            Status = submission.Status,
            Score = submission.Score,
            Feedback = submission.Feedback
        });
    }

    public async Task<ServiceResult<bool>> DeleteAsync(int submissionId)
    {
        var submission = await _db.Submissions.FirstOrDefaultAsync(s => s.SubmissionId == submissionId);
        if (submission is null)
        {
            return ServiceResult<bool>.NotFound($"Submission {submissionId} does not exist.");
        }

        // A graded submission cannot be deleted.
        if (submission.Status == "Graded")
        {
            return ServiceResult<bool>.Validation("A graded submission cannot be deleted.");
        }

        _db.Submissions.Remove(submission);
        await _db.SaveChangesAsync();

        return ServiceResult<bool>.Ok(true);
    }
}
