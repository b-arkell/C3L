using GradebookAPI.Data;
using GradebookAPI.DataTransferObjects;
using GradebookAPI.Models;
using GradebookAPI.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace GradebookAPI.Services;

public class AssessmentService : IAssessmentService
{
    private readonly GradebookDbContext _context;

    public AssessmentService(GradebookDbContext context)
    {
        _context = context;
    }

    private static void ValidateRequest(object request)
    {
        var results = new List<ValidationResult>();

        if (!Validator.TryValidateObject(
            request,
            new ValidationContext(request),
            results,
            validateAllProperties: true))
        {
            throw new AssessmentException(
                AssessmentError.Validation,
                string.Join(" ",
                    results.Select(r => r.ErrorMessage)));
        }
    }

    public async Task<Assessment> CreateAsync(
        CreateAssessmentRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.CourseId))
        {
            throw new AssessmentException(
                AssessmentError.Validation,
                "CourseId is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new AssessmentException(
                AssessmentError.Validation,
                "Title is required.");
        }

        if (!Enum.IsDefined(request.Category) ||
            request.Category == AssessmentCategory.Undefined)
        {
            throw new AssessmentException(
                AssessmentError.Validation,
                "A valid assessment category is required.");
        }

        ValidateRequest(request);

        var assessment = new Assessment
        {
            Id = Guid.NewGuid(),
            CourseId = request.CourseId.Trim(),
            Title = request.Title.Trim(),
            Category = request.Category,
            MaxScore = request.MaxScore,
            WeightPercentage = request.WeightPercentage,
            DueDate = request.DueDate
        };

        _context.Assessments.Add(assessment);

        await _context.SaveChangesAsync();

        return assessment;
    }

    public async Task<Assessment> GetByIdAsync(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new AssessmentException(
                AssessmentError.Validation,
                "A valid assessment ID is required.");
        }

        var assessment = await _context.Assessments
            .AsNoTracking()
            .FirstOrDefaultAsync(a => a.Id == id);

        if (assessment == null)
        {
            throw new AssessmentException(
                AssessmentError.NotFound,
                "Assessment not found.");
        }

        return assessment;
    }

    public async Task<List<Assessment>> GetByCourseIdAsync(
        string courseId)
    {
        if (string.IsNullOrWhiteSpace(courseId))
        {
            throw new AssessmentException(
                AssessmentError.Validation,
                "CourseId is required.");
        }

        return await _context.Assessments
            .AsNoTracking()
            .Where(a => a.CourseId == courseId.Trim())
            .OrderBy(a => a.Title)
            .ToListAsync();
    }

    public async Task<Assessment> UpdateAsync(
        Guid id,
        UpdateAssessmentRequest request)
    {
        if (id == Guid.Empty)
        {
            throw new AssessmentException(
                AssessmentError.Validation,
                "A valid assessment ID is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Title))
        {
            throw new AssessmentException(
                AssessmentError.Validation,
                "Title is required.");
        }

        if (!Enum.IsDefined(request.Category) ||
            request.Category == AssessmentCategory.Undefined)
        {
            throw new AssessmentException(
                AssessmentError.Validation,
                "A valid assessment category is required.");
        }

        ValidateRequest(request);

        var assessment = await _context.Assessments
            .FirstOrDefaultAsync(a => a.Id == id);

        if (assessment == null)
        {
            throw new AssessmentException(
                AssessmentError.NotFound,
                "Assessment not found.");
        }

        // Prevent the maximum score from being reduced below
        // an existing student grade.
        var recordedScores = await _context.Grades
            .Where(g => g.AssessmentId == id)
            .Select(g => g.Score)
            .ToListAsync();

        if (recordedScores.Any(score =>
            score > request.MaxScore))
        {
            throw new AssessmentException(
                AssessmentError.Validation,
                "The maximum score cannot be lower than an existing student grade.");
        }

        assessment.Title = request.Title.Trim();
        assessment.Category = request.Category;
        assessment.MaxScore = request.MaxScore;
        assessment.WeightPercentage = request.WeightPercentage;
        assessment.DueDate = request.DueDate;

        await _context.SaveChangesAsync();

        return assessment;
    }

    public async Task DeleteAsync(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new AssessmentException(
                AssessmentError.Validation,
                "A valid assessment ID is required.");
        }

        var assessment = await _context.Assessments
            .FirstOrDefaultAsync(a => a.Id == id);

        if (assessment == null)
        {
            throw new AssessmentException(
                AssessmentError.NotFound,
                "Assessment not found.");
        }

        var hasGrades = await _context.Grades
            .AnyAsync(g => g.AssessmentId == id);

        if (hasGrades)
        {
            throw new AssessmentException(
                AssessmentError.Conflict,
                "This assessment cannot be deleted because it has recorded grades.");
        }

        _context.Assessments.Remove(assessment);

        await _context.SaveChangesAsync();
    }
}