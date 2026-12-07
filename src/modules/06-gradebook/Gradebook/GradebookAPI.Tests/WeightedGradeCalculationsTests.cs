using GradebookAPI.Models;
using GradebookAPI.Services;
using Xunit;

namespace GradebookAPI.Tests;

public class WeightedGradeCalculationTests
{
    private readonly GradeCalculationService _service = new();

    private static Assessment CreateAssessment(
        AssessmentCategory category,
        decimal maxScore = 100,
        decimal weight = 0)
    {
        return new Assessment
        {
            Id = Guid.NewGuid(),
            CourseId = "1",
            Title = "Test Assessment",
            Category = category,
            MaxScore = maxScore,
            WeightPercentage = weight
        };
    }

    private static Grade CreateGrade(
        Assessment assessment,
        decimal score,
        string studentId = "student-1")
    {
        return new Grade
        {
            Id = Guid.NewGuid(),
            AssessmentId = assessment.Id,
            StudentId = studentId,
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
    public void WeightedCategory_DifferentWeights_ReturnsWeightedPercentage()
    {
        var first = CreateAssessment(
            AssessmentCategory.Assignment, 100, 25);

        var second = CreateAssessment(
            AssessmentCategory.Assignment, 100, 75);

        var result = _service.CalculateWeightedCategoryPercentage(
            new[] { first, second },
            new[]
            {
                CreateGrade(first, 80),
                CreateGrade(second, 100)
            });

        Assert.Equal(95m, result);
    }

    [Fact]
    public void WeightedCategory_DifferentMaximumScores_NormalizesScores()
    {
        var first = CreateAssessment(
            AssessmentCategory.Assignment, 20, 50);

        var second = CreateAssessment(
            AssessmentCategory.Assignment, 100, 50);

        var result = _service.CalculateWeightedCategoryPercentage(
            new[] { first, second },
            new[]
            {
                CreateGrade(first, 18),
                CreateGrade(second, 70)
            });

        Assert.Equal(80m, result);
    }

    [Fact]
    public void WeightedCategory_NoWeights_UsesTotalPoints()
    {
        var first = CreateAssessment(
            AssessmentCategory.Assignment, 20);

        var second = CreateAssessment(
            AssessmentCategory.Assignment, 100);

        var result = _service.CalculateWeightedCategoryPercentage(
            new[] { first, second },
            new[]
            {
                CreateGrade(first, 18),
                CreateGrade(second, 70)
            });

        Assert.NotNull(result);
        Assert.Equal(73.33m, Math.Round(result.Value, 2));
    }

    [Fact]
    public void WeightedCategory_UngradedAssessment_NormalizesWeights()
    {
        var first = CreateAssessment(
            AssessmentCategory.Assignment, 100, 25);

        var second = CreateAssessment(
            AssessmentCategory.Assignment, 100, 75);

        var result = _service.CalculateWeightedCategoryPercentage(
            new[] { first, second },
            new[] { CreateGrade(first, 80) });

        Assert.Equal(80m, result);
    }

    [Fact]
    public void WeightedCategory_ZeroWeightAssessment_IsExcluded()
    {
        var first = CreateAssessment(
            AssessmentCategory.Assignment, 100, 100);

        var second = CreateAssessment(
            AssessmentCategory.Assignment, 100, 0);

        var result = _service.CalculateWeightedCategoryPercentage(
            new[] { first, second },
            new[]
            {
                CreateGrade(first, 90),
                CreateGrade(second, 0)
            });

        Assert.Equal(90m, result);
    }

    [Fact]
    public void WeightedCategory_NoGrades_ReturnsNull()
    {
        var assessment = CreateAssessment(
            AssessmentCategory.Assignment, 100, 100);

        var result = _service.CalculateWeightedCategoryPercentage(
            new[] { assessment },
            Array.Empty<Grade>());

        Assert.Null(result);
    }

    [Fact]
    public void StudentCoursePercentage_CompletedAssessments_Returns86()
    {
        var assignment = CreateAssessment(
            AssessmentCategory.Assignment);

        var test = CreateAssessment(
            AssessmentCategory.Test);

        var result = _service.CalculateStudentCoursePercentage(
            "student-1",
            new[] { assignment, test },
            new[]
            {
                CreateGrade(assignment, 80),
                CreateGrade(test, 90)
            },
            CreateWeights());

        Assert.Equal(86m, result);
    }

    [Fact]
    public void StudentCoursePercentage_OtherStudentGrades_AreExcluded()
    {
        var assignment = CreateAssessment(
            AssessmentCategory.Assignment);

        var test = CreateAssessment(
            AssessmentCategory.Test);

        var result = _service.CalculateStudentCoursePercentage(
            "student-1",
            new[] { assignment, test },
            new[]
            {
                CreateGrade(assignment, 80),
                CreateGrade(test, 90),
                CreateGrade(assignment, 100, "student-2"),
                CreateGrade(test, 100, "student-2")
            },
            CreateWeights());

        Assert.Equal(86m, result);
    }

    [Fact]
    public void StudentCoursePercentage_MissingCategoryGrade_ReturnsCurrentGrade()
    {
        var assignment = CreateAssessment(
            AssessmentCategory.Assignment);

        var test = CreateAssessment(
            AssessmentCategory.Test);

        var result = _service.CalculateStudentCoursePercentage(
            "student-1",
            new[] { assignment, test },
            new[] { CreateGrade(test, 72) },
            CreateWeights());

        Assert.Equal(72m, result);
    }

    [Fact]
    public void FinalGrade_AllAssessmentsGraded_ReturnsFinalGrade()
    {
        var assignment = CreateAssessment(
            AssessmentCategory.Assignment);

        var test = CreateAssessment(
            AssessmentCategory.Test);

        var result = _service.CalculateStudentCoursePercentage(
            "student-1",
            new[] { assignment, test },
            new[]
            {
                CreateGrade(assignment, 80),
                CreateGrade(test, 90)
            },
            CreateWeights(),
            finalGrade: true);

        Assert.Equal(86m, result);
    }

    [Fact]
    public void FinalGrade_MissingAssessmentGrade_ReturnsNull()
    {
        var assignment = CreateAssessment(
            AssessmentCategory.Assignment);

        var test = CreateAssessment(
            AssessmentCategory.Test);

        var result = _service.CalculateStudentCoursePercentage(
            "student-1",
            new[] { assignment, test },
            new[] { CreateGrade(test, 72) },
            CreateWeights(),
            finalGrade: true);

        Assert.Null(result);
    }

    [Fact]
    public void FinalGrade_MissingRequiredCategory_ReturnsNull()
    {
        var assignment = CreateAssessment(
            AssessmentCategory.Assignment);

        var result = _service.CalculateStudentCoursePercentage(
            "student-1",
            new[] { assignment },
            new[] { CreateGrade(assignment, 80) },
            CreateWeights(),
            finalGrade: true);

        Assert.Null(result);
    }

    [Fact]
    public void StudentCoursePercentage_InvalidWeightTotal_ReturnsNull()
    {
        var assignment = CreateAssessment(
            AssessmentCategory.Assignment);

        var weights = new List<CategoryWeight>
        {
            new CategoryWeight
            {
                Category = "Assignment",
                WeightPercentage = 50
            }
        };

        var result = _service.CalculateStudentCoursePercentage(
            "student-1",
            new[] { assignment },
            new[] { CreateGrade(assignment, 80) },
            weights);

        Assert.Null(result);
    }

    [Fact]
    public void StudentCoursePercentage_ZeroScore_ReturnsZero()
    {
        var assignment = CreateAssessment(
            AssessmentCategory.Assignment);

        var test = CreateAssessment(
            AssessmentCategory.Test);

        var result = _service.CalculateStudentCoursePercentage(
            "student-1",
            new[] { assignment, test },
            new[]
            {
                CreateGrade(assignment, 0),
                CreateGrade(test, 0)
            },
            CreateWeights(),
            finalGrade: true);

        Assert.Equal(0m, result);
    }
}