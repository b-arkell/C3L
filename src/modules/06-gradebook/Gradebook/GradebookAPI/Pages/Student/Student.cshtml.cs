using GradebookAPI.DataTransferObjects;
using GradebookAPI.Models;
using GradebookAPI.Services;
using GradebookAPI.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GradebookAPI.Pages.Student;

public class StudentModel : PageModel
{
    private readonly ICourseService _courseService;
    private readonly IAssessmentService _assessmentService;
    private readonly IGradeService _gradeService;
    private readonly IGradebookAuthorizationService _authorizationService;
    private readonly ICategoryWeightService _categoryWeightService;
    private readonly IGradeCalculationService _gradeCalculationService;

    public UserDto? CurrentUser { get; private set; }

    public List<CourseDto> Courses { get; private set; } = new();
    public List<Assessment> Assessments { get; private set; } = new();
    public List<Grade> Grades { get; private set; } = new();
    public List<CategoryWeight> CategoryWeights { get; private set; } = new();

    public string? ErrorMessage { get; private set; }

    public decimal? OverallGrade { get; private set; }
    public decimal? FinalGrade { get; private set; }

    [BindProperty(SupportsGet = true)]
    public string? CourseId { get; set; }

    public StudentModel(
        ICourseService courseService,
        IAssessmentService assessmentService,
        IGradeService gradeService,
        IGradebookAuthorizationService authorizationService,
        ICategoryWeightService categoryWeightService,
        IGradeCalculationService gradeCalculationService)
    {
        _courseService = courseService;
        _assessmentService = assessmentService;
        _gradeService = gradeService;
        _authorizationService = authorizationService;
        _categoryWeightService = categoryWeightService;
        _gradeCalculationService = gradeCalculationService;
    }

    public async Task OnGetAsync()
    {
        try
        {
            // Identify the authenticated student.
            CurrentUser = await _authorizationService
                .GetCurrentUserAsync();

            if (CurrentUser == null)
            {
                ErrorMessage = "You must sign in to view your grades.";
                CourseId = null;
                return;
            }

            // Only students can access this dashboard.
            if (CurrentUser.Role != "student")
            {
                ErrorMessage = "This dashboard is intended for students.";
                CourseId = null;
                return;
            }

            // Retrieve active courses in which the student is enrolled.
            var courses = await _courseService.GetCoursesAsync();

            Courses = courses
                .Where(c =>
                    !c.Archived &&
                    c.Enrollments.Contains(CurrentUser.Id))
                .OrderBy(c => c.Code)
                .ToList();

            if (string.IsNullOrWhiteSpace(CourseId))
                return;

            // Verify that the selected course is available to the student.
            if (!Courses.Any(c => c.Id == CourseId))
            {
                ErrorMessage = "The selected course is unavailable.";
                CourseId = null;
                return;
            }

            // Verify authorization before retrieving grade information.
            if (!await _authorizationService
                .CanViewStudentGradesAsync(CourseId, CurrentUser.Id))
            {
                ErrorMessage = "You do not have permission to view these grades.";
                CourseId = null;
                return;
            }

            Assessments = await _assessmentService
                .GetByCourseIdAsync(CourseId);

            // Only retain grades belonging to the authenticated student.
            var assessmentIds = Assessments
                .Select(a => a.Id)
                .ToHashSet();

            var studentGrades = await _gradeService
                .GetByStudentIdAsync(CurrentUser.Id);

            Grades = studentGrades
                .Where(g =>
                    g.StudentId == CurrentUser.Id &&
                    assessmentIds.Contains(g.AssessmentId))
                .ToList();

            CategoryWeights = await _categoryWeightService
                .GetByCourseIdAsync(CourseId);

            // Calculate the student's current course grade.
            OverallGrade = _gradeCalculationService
                .CalculateStudentCoursePercentage(
                    CurrentUser.Id,
                    Assessments,
                    Grades,
                    CategoryWeights);

            // Calculate the final grade when all required work is graded.
            FinalGrade = _gradeCalculationService
                .CalculateStudentCoursePercentage(
                    CurrentUser.Id,
                    Assessments,
                    Grades,
                    CategoryWeights,
                    finalGrade: true);
        }
        catch (HttpRequestException)
        {
            ErrorMessage = "Unable to retrieve external service data.";
        }
        catch (System.Text.Json.JsonException)
        {
            ErrorMessage = "Unable to read external service data.";
        }
        catch (InvalidOperationException)
        {
            ErrorMessage = "A required service is unavailable.";
        }
        catch (TaskCanceledException)
        {
            ErrorMessage = "An external service request timed out.";
        }
        catch (GradeException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (AssessmentException ex)
        {
            ErrorMessage = ex.Message;
        }
        catch (ArgumentException ex)
        {
            ErrorMessage = ex.Message;
        }

        if (ErrorMessage != null)
        {
            CourseId = null;
            Assessments.Clear();
            Grades.Clear();
            CategoryWeights.Clear();
            OverallGrade = null;
            FinalGrade = null;
        }
    }

    // Retrieve the student's grade for a particular assessment.
    public Grade? FindGrade(Guid assessmentId)
    {
        return Grades.FirstOrDefault(g =>
            g.AssessmentId == assessmentId);
    }

    // Calculate the student's percentage for one assessment.
    public decimal? GetAssessmentPercentage(Assessment assessment)
    {
        var grade = FindGrade(assessment.Id);

        if (grade == null)
            return null;

        return _gradeCalculationService
            .CalculateAssessmentPercentage(grade, assessment);
    }
}