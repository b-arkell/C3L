using GradebookAPI.Models;
using GradebookAPI.Services.Interfaces;

namespace GradebookAPI.Services;

public class GradeCalculationService : IGradeCalculationService
{
    // Calculate a student's percentage on one assessment.
    public decimal CalculateAssessmentPercentage(
        Grade grade,
        Assessment assessment)
    {
        ArgumentNullException.ThrowIfNull(grade);
        ArgumentNullException.ThrowIfNull(assessment);

        if (grade.AssessmentId != assessment.Id)
            throw new ArgumentException(
                "The grade does not belong to this assessment.");

        if (assessment.MaxScore <= 0)
            throw new ArgumentException(
                "The assessment's maximum score must be positive.");

        if (grade.Score < 0 || grade.Score > assessment.MaxScore)
            throw new ArgumentException(
                "The score must be between zero and the maximum score.");

        return grade.Score / assessment.MaxScore * 100m;
    }

    // Calculate a category percentage using total points.
    public decimal? CalculateCategoryPercentage(
        IEnumerable<Assessment> assessments,
        IEnumerable<Grade> grades)
    {
        ArgumentNullException.ThrowIfNull(assessments);
        ArgumentNullException.ThrowIfNull(grades);

        var assessmentList = assessments.ToList();
        var gradeList = grades.ToList();

        if (assessmentList.Any(a => a.MaxScore <= 0))
            throw new ArgumentException(
                "Assessment maximum scores must be positive.");

        if (assessmentList.Select(a => a.Id).Distinct().Count()
            != assessmentList.Count)
        {
            throw new ArgumentException(
                "Duplicate assessment IDs were provided.");
        }

        if (gradeList.GroupBy(g => g.AssessmentId)
            .Any(group => group.Count() > 1))
        {
            throw new ArgumentException(
                "Only one grade per assessment is allowed.");
        }

        decimal earnedPoints = 0m;
        decimal possiblePoints = 0m;

        foreach (var assessment in assessmentList)
        {
            var grade = gradeList.FirstOrDefault(
                g => g.AssessmentId == assessment.Id);

            if (grade == null)
                continue;

            CalculateAssessmentPercentage(grade, assessment);

            earnedPoints += grade.Score;
            possiblePoints += assessment.MaxScore;
        }

        if (possiblePoints == 0m)
            return null;

        return earnedPoints / possiblePoints * 100m;
    }

    // Calculate a category using individual assessment weights.
    public decimal? CalculateWeightedCategoryPercentage(
        IEnumerable<Assessment> assessments,
        IEnumerable<Grade> grades)
    {
        ArgumentNullException.ThrowIfNull(assessments);
        ArgumentNullException.ThrowIfNull(grades);

        var assessmentList = assessments.ToList();
        var gradeList = grades.ToList();

        // Reuse the existing validation.
        var pointsPercentage = CalculateCategoryPercentage(
            assessmentList,
            gradeList);

        if (assessmentList.Any(a =>
                a.WeightPercentage < 0m ||
                a.WeightPercentage > 100m))
        {
            throw new ArgumentException(
                "Assessment weights must be between 0 and 100.");
        }

        // Use total points when no assessment weights are configured.
        if (assessmentList.All(a => a.WeightPercentage == 0m))
            return pointsPercentage;

        decimal weightedTotal = 0m;
        decimal activeWeight = 0m;

        foreach (var assessment in assessmentList)
        {
            var grade = gradeList.FirstOrDefault(
                g => g.AssessmentId == assessment.Id);

            if (grade == null ||
                assessment.WeightPercentage == 0m)
            {
                continue;
            }

            var percentage = CalculateAssessmentPercentage(
                grade,
                assessment);

            weightedTotal += percentage *
                assessment.WeightPercentage;

            activeWeight += assessment.WeightPercentage;
        }

        if (activeWeight == 0m)
            return null;

        return weightedTotal / activeWeight;
    }

    // Calculate a course percentage using category weights.
    public decimal? CalculateCurrentCoursePercentage(
        IDictionary<AssessmentCategory, decimal?> categoryPercentages,
        IEnumerable<CategoryWeight> categoryWeights)
    {
        ArgumentNullException.ThrowIfNull(categoryPercentages);
        ArgumentNullException.ThrowIfNull(categoryWeights);

        decimal weightedTotal = 0m;
        decimal activeWeight = 0m;

        foreach (var categoryWeight in categoryWeights)
        {
            if (!Enum.TryParse<AssessmentCategory>(
                    categoryWeight.Category,
                    true,
                    out var category) ||
                !Enum.IsDefined(category) ||
                category == AssessmentCategory.Undefined)
            {
                throw new ArgumentException(
                    $"Unknown assessment category: {categoryWeight.Category}");
            }

            if (categoryWeight.WeightPercentage < 0m ||
                categoryWeight.WeightPercentage > 100m)
            {
                throw new ArgumentException(
                    "Category weights must be between 0 and 100.");
            }

            if (!categoryPercentages.TryGetValue(
                    category,
                    out var percentage) ||
                percentage == null)
            {
                continue;
            }

            if (percentage is < 0m or > 100m)
            {
                throw new ArgumentException(
                    "Category percentages must be between 0 and 100.");
            }

            weightedTotal += percentage.Value *
                categoryWeight.WeightPercentage;

            activeWeight += categoryWeight.WeightPercentage;
        }

        if (activeWeight == 0m)
            return null;

        return weightedTotal / activeWeight;
    }

    // Calculate the current or final course grade for one student.
    public decimal? CalculateStudentCoursePercentage(
        string studentId,
        IEnumerable<Assessment> assessments,
        IEnumerable<Grade> grades,
        IEnumerable<CategoryWeight> categoryWeights,
        bool finalGrade = false)
    {
        if (string.IsNullOrWhiteSpace(studentId))
        {
            throw new ArgumentException(
                "Student ID is required.");
        }

        ArgumentNullException.ThrowIfNull(assessments);
        ArgumentNullException.ThrowIfNull(grades);
        ArgumentNullException.ThrowIfNull(categoryWeights);

        var assessmentList = assessments.ToList();

        var studentGrades = grades
            .Where(g => g.StudentId == studentId)
            .ToList();

        var weights = categoryWeights.ToList();

        // A course grade requires a valid weighting configuration.
        if (weights.Count == 0 ||
            weights.Sum(w => w.WeightPercentage) != 100m)
        {
            return null;
        }

        var percentages =
            new Dictionary<AssessmentCategory, decimal?>();

        foreach (var weight in weights)
        {
            if (!Enum.TryParse<AssessmentCategory>(
                    weight.Category,
                    true,
                    out var category) ||
                !Enum.IsDefined(category) ||
                category == AssessmentCategory.Undefined)
            {
                throw new ArgumentException(
                    $"Unknown assessment category: {weight.Category}");
            }

            if (weight.WeightPercentage < 0m ||
                weight.WeightPercentage > 100m)
            {
                throw new ArgumentException(
                    "Category weights must be between 0 and 100.");
            }

            if (percentages.ContainsKey(category))
            {
                throw new ArgumentException(
                    "Duplicate category weights were provided.");
            }

            var categoryAssessments = assessmentList
                .Where(a => a.Category == category)
                .ToList();

            var assessmentIds = categoryAssessments
                .Select(a => a.Id)
                .ToHashSet();

            var categoryGrades = studentGrades
                .Where(g => assessmentIds.Contains(g.AssessmentId))
                .ToList();

            // A final grade requires all contributing assessments
            // in every positively weighted category to be graded.
            if (finalGrade && weight.WeightPercentage > 0m)
            {
                if (categoryAssessments.Count == 0)
                    return null;

                var requiredAssessments = categoryAssessments
                    .Any(a => a.WeightPercentage > 0m)
                    ? categoryAssessments
                        .Where(a => a.WeightPercentage > 0m)
                        .ToList()
                    : categoryAssessments;

                if (requiredAssessments.Any(a =>
                    !categoryGrades.Any(g =>
                        g.AssessmentId == a.Id)))
                {
                    return null;
                }
            }

            percentages[category] =
                CalculateWeightedCategoryPercentage(
                    categoryAssessments,
                    categoryGrades);
        }

        return CalculateCurrentCoursePercentage(
            percentages,
            weights);
    }
}