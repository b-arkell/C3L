namespace GradebookAPI.DataTransferObjects;

public class UserDto
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Role { get; set; } = string.Empty;

    public bool Active { get; set; }
}