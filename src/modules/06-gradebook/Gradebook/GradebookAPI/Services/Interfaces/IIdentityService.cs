using GradebookAPI.DataTransferObjects;

namespace GradebookAPI.Services.Interfaces;

public interface IIdentityService
{
    Task<UserDto?> GetCurrentUserAsync();

    Task<UserDto?> GetUserByIdAsync(string userId);
}