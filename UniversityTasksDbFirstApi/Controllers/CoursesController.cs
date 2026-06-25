using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UniversityTasksDbFirstApi.Data;
using UniversityTasksDbFirstApi.DTOs;

namespace UniversityTasksDbFirstApi.Controllers;

[ApiController]
[Route("api/courses")]
public class CoursesController : ControllerBase
{
    private readonly UniversityTasksDbContext _db;

    public CoursesController(UniversityTasksDbContext db)
    {
        _db = db;
    }

    // GET /api/courses?activeOnly=true
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CourseDto>>> GetCourses([FromQuery] bool activeOnly = false)
    {
        var query = _db.Courses.AsNoTracking();

        if (activeOnly)
        {
            query = query.Where(c => c.IsActive);
        }

        // Projection straight to the DTO -> only the needed columns are selected,
        // and the assignment count is computed in SQL.
        var courses = await query
            .OrderBy(c => c.Code)
            .Select(c => new CourseDto
            {
                CourseId = c.CourseId,
                Code = c.Code,
                Name = c.Name,
                Credits = c.Credits,
                AssignmentCount = c.Assignments.Count
            })
            .ToListAsync();

        return Ok(courses);
    }

    // GET /api/courses/{idCourse}/assignments?publishedOnly=true
    [HttpGet("{idCourse:int}/assignments")]
    public async Task<ActionResult<IEnumerable<AssignmentDto>>> GetCourseAssignments(
        int idCourse, [FromQuery] bool publishedOnly = false)
    {
        var courseExists = await _db.Courses.AnyAsync(c => c.CourseId == idCourse);
        if (!courseExists)
        {
            return NotFound($"Course {idCourse} does not exist.");
        }

        var query = _db.Assignments.AsNoTracking().Where(a => a.CourseId == idCourse);

        if (publishedOnly)
        {
            query = query.Where(a => a.IsPublished);
        }

        var assignments = await query
            .OrderBy(a => a.DueDate)
            .Select(a => new AssignmentDto
            {
                AssignmentId = a.AssignmentId,
                Title = a.Title,
                DueDate = a.DueDate,
                MaxPoints = a.MaxPoints,
                IsPublished = a.IsPublished,
                SubmissionCount = a.Submissions.Count
            })
            .ToListAsync();

        return Ok(assignments);
    }
}
