namespace GradebookAPI.DataTransferObjects;

public class CourseDto
{
    public string Id { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public List<string> Enrollments { get; set; } = new();
    public string? InstructorId { get; set; }
    public bool Archived { get; set; }
}