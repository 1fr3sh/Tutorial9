using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversityTasksDbFirstApi.Data;
using UniversityTasksDbFirstApi.DTOs;

namespace UniversityTasksDbFirstApi.Controllers;

[ApiController]
[Route("api/students")]
public class StudentsController : ControllerBase
{
    private readonly UniversityTasksDbContext _db;

    public StudentsController(UniversityTasksDbContext db)
    {
        _db = db;
    }

    // GET /api/students/{idStudent}/dashboard
    [HttpGet("{idStudent:int}/dashboard")]
    public async Task<ActionResult<StudentDashboardDto>> GetDashboard(int idStudent)
    {
        // A single projected query loads the student together with enrollments and
        // submissions. EF translates this into joined SQL, so there is no N+1 problem.
        var dashboard = await _db.Students
            .AsNoTracking()
            .Where(s => s.StudentId == idStudent)
            .Select(s => new StudentDashboardDto
            {
                StudentId = s.StudentId,
                IndexNumber = s.IndexNumber,
                FullName = s.FirstName + " " + s.LastName,
                IsActive = s.IsActive,
                Enrollments = s.Enrollments
                    .Select(e => new DashboardEnrollmentDto
                    {
                        CourseId = e.CourseId,
                        CourseCode = e.Course.Code,
                        CourseName = e.Course.Name,
                        Status = e.Status
                    })
                    .ToList(),
                Submissions = s.Submissions
                    .Select(sub => new DashboardSubmissionDto
                    {
                        SubmissionId = sub.SubmissionId,
                        AssignmentId = sub.AssignmentId,
                        AssignmentTitle = sub.Assignment.Title,
                        Status = sub.Status,
                        Score = sub.Score
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync();

        if (dashboard is null)
        {
            return NotFound($"Student {idStudent} does not exist.");
        }

        return Ok(dashboard);
    }
}
