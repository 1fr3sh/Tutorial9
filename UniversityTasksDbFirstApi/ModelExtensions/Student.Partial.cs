namespace UniversityTasksDbFirstApi.Models;

// Custom logic for the scaffolded Student entity.
// Lives in a separate file so re-running scaffolding never overwrites it.
public partial class Student
{
    public string FullName => $"{FirstName} {LastName}";

    public bool HasAcademicEmail()
    {
        return Email.EndsWith("@students.example.edu", StringComparison.OrdinalIgnoreCase);
    }
}
