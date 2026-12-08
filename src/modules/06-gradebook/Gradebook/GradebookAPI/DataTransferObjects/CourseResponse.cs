namespace GradebookAPI.DataTransferObjects;

public class CourseResponse
{
    public List<CourseDto> Courses { get; set; } = new();
}