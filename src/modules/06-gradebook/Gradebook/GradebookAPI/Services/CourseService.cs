using GradebookAPI.DataTransferObjects;
using GradebookAPI.Services.Interfaces;
using System.Net.Http.Json;

namespace GradebookAPI.Services;

public class CourseService : ICourseService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;

    public CourseService(
        HttpClient httpClient,
        IConfiguration configuration)
    {
        _httpClient = httpClient;
        _configuration = configuration;
    }

    public async Task<List<CourseDto>> GetCoursesAsync()
    {
        var url = _configuration["ExternalServices:CoursesApiUrl"]
            ?? throw new InvalidOperationException(
                "Courses API URL is not configured.");

        var response = await _httpClient
            .GetFromJsonAsync<CourseResponse>(url);

        return response?.Courses
            ?? throw new InvalidOperationException(
                "No course data was returned.");
    }
}