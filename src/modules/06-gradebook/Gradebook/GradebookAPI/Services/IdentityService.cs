using System.Net;
using System.Net.Http.Json;
using GradebookAPI.DataTransferObjects;
using GradebookAPI.Services.Interfaces;

namespace GradebookAPI.Services;

public class IdentityService : IIdentityService
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public IdentityService(
        HttpClient httpClient,
        IConfiguration configuration,
        IHttpContextAccessor httpContextAccessor)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _httpContextAccessor = httpContextAccessor;
    }

    public Task<UserDto?> GetCurrentUserAsync()
    {
        return GetUserAsync("me");
    }

    public Task<UserDto?> GetUserByIdAsync(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            throw new ArgumentException(
                "User ID is required.",
                nameof(userId));
        }

        return GetUserAsync(
            $"users/{Uri.EscapeDataString(userId)}");
    }

    private async Task<UserDto?> GetUserAsync(string endpoint)
    {
        var baseUrl = _configuration[
            "ExternalServices:IdentityApiUrl"];

        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new InvalidOperationException(
                "Identity API URL is not configured.");
        }

        var httpContext = _httpContextAccessor.HttpContext;

        if (httpContext == null)
            return null;

        // Retrieve the authentication cookies from the
        // current browser request.
        var cookie = httpContext.Request.Headers.Cookie.ToString();

        if (string.IsNullOrWhiteSpace(cookie))
            return null;

        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"{baseUrl.TrimEnd('/')}/{endpoint}");

        // Forward the caller's session to the Identity module.
        request.Headers.TryAddWithoutValidation(
            "Cookie",
            cookie);

        using var response = await _httpClient.SendAsync(
            request,
            httpContext.RequestAborted);

        if (response.StatusCode == HttpStatusCode.Unauthorized ||
            response.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();

        var result = await response.Content
            .ReadFromJsonAsync<UserResponse>(
                cancellationToken: httpContext.RequestAborted);

        return result?.User
            ?? throw new InvalidOperationException(
                "Invalid response from the Identity service.");
    }
}