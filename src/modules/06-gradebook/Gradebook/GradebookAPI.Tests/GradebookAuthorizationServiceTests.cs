using GradebookAPI.DataTransferObjects;
using GradebookAPI.Services;
using GradebookAPI.Services.Interfaces;

namespace GradebookAPI.Tests;

public class GradebookAuthorizationServiceTests
{
    // Simulates the Identity module.
    private class FakeIdentityService : IIdentityService
    {
        public UserDto? CurrentUser { get; set; }

        public Task<UserDto?> GetCurrentUserAsync()
        {
            return Task.FromResult(CurrentUser);
        }

        public Task<UserDto?> GetUserByIdAsync(string userId)
        {
            return Task.FromResult<UserDto?>(null);
        }
    }

    // Simulates the Courses module.
    private class FakeCourseService : ICourseService
    {
        public List<CourseDto> Courses { get; set; } = new();

        public Task<List<CourseDto>> GetCoursesAsync()
        {
            return Task.FromResult(Courses);
        }
    }

    // Creates an authorization service with controlled test data.
    private static GradebookAuthorizationService CreateService(
        string? userId,
        string role,
        bool active = true,
        bool archived = false)
    {
        var identityService = new FakeIdentityService
        {
            CurrentUser = userId == null
                ? null
                : new UserDto
                {
                    Id = userId,
                    Name = "Test User",
                    Role = role,
                    Active = active
                }
        };

        var courseService = new FakeCourseService
        {
            Courses = new List<CourseDto>
            {
                new CourseDto
                {
                    Id = "course-1",
                    Code = "CSCN72030",
                    Title = "System Architecture",
                    InstructorId = "instructor-1",
                    Archived = archived,
                    Enrollments = new List<string>
                    {
                        "student-1",
                        "student-2"
                    }
                }
            }
        };

        return new GradebookAuthorizationService(
            identityService,
            courseService);
    }

    [Fact]
    public async Task GetCurrentUser_AuthenticatedUser_ReturnsUser()
    {
        var service = CreateService(
            "instructor-1", "instructor");

        var result = await service.GetCurrentUserAsync();

        Assert.NotNull(result);
        Assert.Equal("instructor-1", result.Id);
        Assert.Equal("instructor", result.Role);
    }

    [Fact]
    public async Task GetCurrentUser_UnauthenticatedUser_ReturnsNull()
    {
        var service = CreateService(null, "");

        var result = await service.GetCurrentUserAsync();

        Assert.Null(result);
    }

    [Fact]
    public async Task GetCurrentUser_InactiveUser_ReturnsNull()
    {
        var service = CreateService(
            "instructor-1", "instructor", active: false);

        var result = await service.GetCurrentUserAsync();

        Assert.Null(result);
    }

    [Fact]
    public async Task GetCurrentUser_EmptyUserId_ReturnsNull()
    {
        var service = CreateService("", "instructor");

        var result = await service.GetCurrentUserAsync();

        Assert.Null(result);
    }

    [Theory]
    [InlineData("instructor-1", "instructor", true)]
    [InlineData("instructor-2", "instructor", false)]
    [InlineData("admin-1", "admin", true)]
    [InlineData("student-1", "student", false)]
    [InlineData("user-1", "unknown", false)]
    [InlineData(null, "", false)]
    public async Task CanManageCourse_ValidatesRoleAndOwnership(
        string? userId,
        string role,
        bool expected)
    {
        var service = CreateService(userId, role);

        var result = await service.CanManageCourseAsync(
            "course-1");

        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task CanManageCourse_InactiveInstructor_ReturnsFalse()
    {
        var service = CreateService(
            "instructor-1", "instructor", active: false);

        var result = await service.CanManageCourseAsync(
            "course-1");

        Assert.False(result);
    }

    [Theory]
    [InlineData("instructor-1", "instructor")]
    [InlineData("admin-1", "admin")]
    public async Task CanManageCourse_ArchivedCourse_ReturnsFalse(
        string userId,
        string role)
    {
        var service = CreateService(
            userId, role, archived: true);

        var result = await service.CanManageCourseAsync(
            "course-1");

        Assert.False(result);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("missing-course")]
    public async Task CanManageCourse_InvalidCourse_ReturnsFalse(
        string courseId)
    {
        var service = CreateService("admin-1", "admin");

        var result = await service.CanManageCourseAsync(
            courseId);

        Assert.False(result);
    }

    [Theory]
    [InlineData("student-1", "student", "student-1", true)]
    [InlineData("student-1", "student", "student-2", false)]
    [InlineData("student-2", "student", "student-2", true)]
    [InlineData("instructor-1", "instructor", "student-1", true)]
    [InlineData("instructor-2", "instructor", "student-1", false)]
    [InlineData("admin-1", "admin", "student-1", true)]
    [InlineData("admin-1", "admin", "student-3", false)]
    [InlineData("student-3", "student", "student-3", false)]
    [InlineData("user-1", "unknown", "student-1", false)]
    [InlineData(null, "", "student-1", false)]
    public async Task CanViewStudentGrades_ValidatesPermissions(
        string? userId,
        string role,
        string studentId,
        bool expected)
    {
        var service = CreateService(userId, role);

        var result = await service.CanViewStudentGradesAsync(
            "course-1", studentId);

        Assert.Equal(expected, result);
    }

    [Fact]
    public async Task CanViewStudentGrades_InactiveStudent_ReturnsFalse()
    {
        var service = CreateService(
            "student-1", "student", active: false);

        var result = await service.CanViewStudentGradesAsync(
            "course-1", "student-1");

        Assert.False(result);
    }

    [Theory]
    [InlineData("student-1", "student")]
    [InlineData("instructor-1", "instructor")]
    [InlineData("admin-1", "admin")]
    public async Task CanViewStudentGrades_ArchivedCourse_ReturnsFalse(
        string userId,
        string role)
    {
        var service = CreateService(
            userId, role, archived: true);

        var result = await service.CanViewStudentGradesAsync(
            "course-1", "student-1");

        Assert.False(result);
    }

    [Theory]
    [InlineData("", "student-1")]
    [InlineData("missing-course", "student-1")]
    [InlineData("course-1", "")]
    [InlineData("course-1", " ")]
    public async Task CanViewStudentGrades_InvalidIdentifiers_ReturnsFalse(
        string courseId,
        string studentId)
    {
        var service = CreateService("admin-1", "admin");

        var result = await service.CanViewStudentGradesAsync(
            courseId, studentId);

        Assert.False(result);
    }
}