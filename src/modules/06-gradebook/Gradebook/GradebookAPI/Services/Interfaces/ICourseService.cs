using GradebookAPI.DataTransferObjects;

namespace GradebookAPI.Services.Interfaces;

public interface ICourseService
{
    Task<List<CourseDto>> GetCoursesAsync();
}