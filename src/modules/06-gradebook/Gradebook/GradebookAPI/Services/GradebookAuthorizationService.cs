using GradebookAPI.DataTransferObjects;
using GradebookAPI.Services.Interfaces;

namespace GradebookAPI.Services;

public class GradebookAuthorizationService
    : IGradebookAuthorizationService
{
    private readonly IIdentityService _identityService;
    private readonly ICourseService _courseService;

    public GradebookAuthorizationService(
        IIdentityService identityService,
        ICourseService courseService)
    {
        _identityService = identityService;
        _courseService = courseService;
    }

    public async Task<UserDto?> GetCurrentUserAsync()
    {
        var user = await _identityService.GetCurrentUserAsync();

        if (user == null || !user.Active ||
            string.IsNullOrWhiteSpace(user.Id))
        {
            return null;
        }

        return user;
    }

    public async Task<bool> CanManageCourseAsync(string courseId)
    {
        if (string.IsNullOrWhiteSpace(courseId))
            return false;

        var user = await GetCurrentUserAsync();

        if (user == null)
            return false;

        if (user.Role != "instructor" && user.Role != "admin")
            return false;

        var courses = await _courseService.GetCoursesAsync();

        var course = courses.FirstOrDefault(c =>
            c.Id == courseId && !c.Archived);

        if (course == null)
            return false;

        return user.Role == "admin" ||
               course.InstructorId == user.Id;
    }

    public async Task<bool> CanViewStudentGradesAsync(
        string courseId,
        string studentId)
    {
        if (string.IsNullOrWhiteSpace(courseId) ||
            string.IsNullOrWhiteSpace(studentId))
        {
            return false;
        }

        var user = await GetCurrentUserAsync();

        if (user == null)
            return false;

        var courses = await _courseService.GetCoursesAsync();

        var course = courses.FirstOrDefault(c =>
            c.Id == courseId && !c.Archived);

        if (course == null)
            return false;

        if (!course.Enrollments.Contains(studentId))
            return false;

        return user.Role switch
        {
            "admin" => true,

            "instructor" =>
                course.InstructorId == user.Id,

            "student" =>
                user.Id == studentId,

            _ => false
        };
    }
}