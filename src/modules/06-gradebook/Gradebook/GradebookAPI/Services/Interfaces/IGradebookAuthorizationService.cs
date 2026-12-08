using GradebookAPI.DataTransferObjects;

namespace GradebookAPI.Services.Interfaces;

public interface IGradebookAuthorizationService
{
    Task<UserDto?> GetCurrentUserAsync();

    Task<bool> CanManageCourseAsync(string courseId);

    Task<bool> CanViewStudentGradesAsync(
        string courseId,
        string studentId);
}