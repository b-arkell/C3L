namespace GradebookAPI.Services;

public enum GradeErrorType
{
    Validation,
    NotFound,
    Conflict
}

public class GradeException : Exception
{
    public GradeErrorType ErrorType { get; }

    public GradeException(
        GradeErrorType errorType,
        string message) : base(message)
    {
        ErrorType = errorType;
    }
}