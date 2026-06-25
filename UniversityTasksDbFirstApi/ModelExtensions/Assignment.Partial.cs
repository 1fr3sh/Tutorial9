namespace UniversityTasksDbFirstApi.Models;

// Custom logic for the scaffolded Assignment entity.
public partial class Assignment
{
    public bool IsOverdue(DateTime now)
    {
        return DueDate < now;
    }
}
