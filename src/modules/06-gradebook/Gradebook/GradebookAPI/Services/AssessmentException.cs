namespace GradebookAPI.Services;

public enum AssessmentError
{
    Validation,
    NotFound,
    Conflict
}

public class AssessmentException : Exception
{
    public AssessmentError Error { get; }

    public AssessmentException(
        AssessmentError error,
        string message) : base(message)
    {
        Error = error;
    }
}