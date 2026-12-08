using GradebookAPI.DataTransferObjects;
using GradebookAPI.Models;
using GradebookAPI.Services;
using Xunit;

namespace GradebookAPI.Tests;

public class GradeReportServiceTests
{
    private readonly GradeReportService _service =
        new(new GradeCalculationService());

    private static UserDto CreateStudent(
        string id, string name)
    {
        return new UserDto
        {
            Id = id,
            Name = name,
            Role = "student",
            Active = true
        };
    }

    private static Assessment CreateAssessment(
        string title,
        AssessmentCategory category)
    {
        return new Assessment
        {
            Id = Guid.NewGuid(),
            CourseId = "1",
            Title = title,
            Category = category,
            MaxScore = 100,
            WeightPercentage = 100
        };
    }

    private static Grade CreateGrade(
        string studentId,
        Assessment assessment,
        decimal score)
    {
        return new Grade
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            AssessmentId = assessment.Id,
            Score = score
        };
    }

    private static List<CategoryWeight> CreateWeights()
    {
        return new List<CategoryWeight>
        {
            new CategoryWeight
            {
                CourseId = "1",
                Category = "Assignment",
                WeightPercentage = 40
            },
            new CategoryWeight
            {
                CourseId = "1",
                Category = "Test",
                WeightPercentage = 60
            }
        };
    }

    [Fact]
    public void GenerateReport_ContainsRequiredHeaders()
    {
        var assignment = CreateAssessment(
            "Assignment 1",
            AssessmentCategory.Assignment);

        var report = _service.GenerateCourseReport(
            Array.Empty<UserDto>(),
            new[] { assignment },
            Array.Empty<Grade>(),
            CreateWeights());

        Assert.Contains("Student ID", report);
        Assert.Contains("Student Name", report);
        Assert.Contains("Assignment 1", report);
        Assert.Contains("Overall Grade (%)", report);
        Assert.Contains("Final Grade (%)", report);
    }

    [Fact]
    public void GenerateReport_CompletedStudent_ContainsFinalGrade()
    {
        var student = CreateStudent(
            "student-1", "Student One");

        var assignment = CreateAssessment(
            "Assignment 1",
            AssessmentCategory.Assignment);

        var test = CreateAssessment(
            "Test 1",
            AssessmentCategory.Test);

        var report = _service.GenerateCourseReport(
            new[] { student },
            new[] { assignment, test },
            new[]
            {
                CreateGrade(student.Id, assignment, 80),
                CreateGrade(student.Id, test, 90)
            },
            CreateWeights());

        Assert.Contains("student-1", report);
        Assert.Contains("Student One", report);
        Assert.Contains("80", report);
        Assert.Contains("90", report);
        Assert.Contains(",86,86", report);
        Assert.DoesNotContain("Pending", report);
    }

    [Fact]
    public void GenerateReport_IncompleteStudent_ContainsPendingFinalGrade()
    {
        var student = CreateStudent(
            "student-2", "Student Two");

        var assignment = CreateAssessment(
            "Assignment 1",
            AssessmentCategory.Assignment);

        var test = CreateAssessment(
            "Test 1",
            AssessmentCategory.Test);

        var report = _service.GenerateCourseReport(
            new[] { student },
            new[] { assignment, test },
            new[]
            {
                CreateGrade(student.Id, test, 72)
            },
            CreateWeights());

        Assert.Contains("Student Two", report);
        Assert.Contains(",72,Pending", report);
    }

    [Fact]
    public void GenerateReport_MultipleStudents_ContainsSeparateResults()
    {
        var first = CreateStudent(
            "student-1", "Student One");

        var second = CreateStudent(
            "student-2", "Student Two");

        var assignment = CreateAssessment(
            "Assignment 1",
            AssessmentCategory.Assignment);

        var test = CreateAssessment(
            "Test 1",
            AssessmentCategory.Test);

        var report = _service.GenerateCourseReport(
            new[] { first, second },
            new[] { assignment, test },
            new[]
            {
                CreateGrade(first.Id, assignment, 80),
                CreateGrade(first.Id, test, 90),
                CreateGrade(second.Id, test, 72)
            },
            CreateWeights());

        var rows = report.Split(
            '\n', StringSplitOptions.RemoveEmptyEntries);

        Assert.Equal(3, rows.Length);

        var firstRow = Assert.Single(rows,
            row => row.Contains("student-1"));

        var secondRow = Assert.Single(rows,
            row => row.Contains("student-2"));

        Assert.Contains(",86,86", firstRow);
        Assert.Contains(",72,Pending", secondRow);
    }

    [Fact]
    public void GenerateReport_NoStudents_ReturnsOnlyHeader()
    {
        var report = _service.GenerateCourseReport(
            Array.Empty<UserDto>(),
            Array.Empty<Assessment>(),
            Array.Empty<Grade>(),
            CreateWeights());

        var rows = report.Split(
            '\n', StringSplitOptions.RemoveEmptyEntries);

        Assert.Single(rows);
        Assert.Contains("Student ID", rows[0]);
    }

    [Fact]
    public void GenerateReport_StudentNameWithComma_IsQuoted()
    {
        var student = CreateStudent(
            "student-1", "Smith, John");

        var report = _service.GenerateCourseReport(
            new[] { student },
            Array.Empty<Assessment>(),
            Array.Empty<Grade>(),
            CreateWeights());

        Assert.Contains("\"Smith, John\"", report);
    }

    [Fact]
    public void GenerateReport_StudentNameWithQuotes_EscapesQuotes()
    {
        var student = CreateStudent(
            "student-1", "John \"Jack\" Smith");

        var report = _service.GenerateCourseReport(
            new[] { student },
            Array.Empty<Assessment>(),
            Array.Empty<Grade>(),
            CreateWeights());

        Assert.Contains(
            "\"John \"\"Jack\"\" Smith\"", report);
    }

    [Fact]
    public void GenerateReport_FormulaLikeName_IsEscaped()
    {
        var student = CreateStudent(
            "student-1", "=1+1");

        var report = _service.GenerateCourseReport(
            new[] { student },
            Array.Empty<Assessment>(),
            Array.Empty<Grade>(),
            CreateWeights());

        Assert.Contains("'=1+1", report);
    }
}