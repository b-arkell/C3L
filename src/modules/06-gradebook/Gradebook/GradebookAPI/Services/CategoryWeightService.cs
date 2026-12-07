using GradebookAPI.Data;
using GradebookAPI.Models;
using GradebookAPI.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GradebookAPI.Services;

public class CategoryWeightService : ICategoryWeightService
{
    private readonly GradebookDbContext _context;

    public CategoryWeightService(GradebookDbContext context)
    {
        _context = context;
    }

    public async Task<List<CategoryWeight>> GetByCourseIdAsync(
        string courseId)
    {
        if (string.IsNullOrWhiteSpace(courseId))
        {
            throw new ArgumentException("Course ID is required.");
        }

        return await _context.CategoryWeights
            .AsNoTracking()
            .Where(w => w.CourseId == courseId.Trim())
            .OrderBy(w => w.Category)
            .ToListAsync();
    }

    public async Task SaveAsync(
        string courseId,
        Dictionary<AssessmentCategory, decimal> weights)
    {
        if (string.IsNullOrWhiteSpace(courseId))
        {
            throw new ArgumentException("Course ID is required.");
        }

        ArgumentNullException.ThrowIfNull(weights);

        courseId = courseId.Trim();

        foreach (var weight in weights)
        {
            if (!Enum.IsDefined(weight.Key) ||
                weight.Key == AssessmentCategory.Undefined)
            {
                throw new ArgumentException(
                    "An invalid assessment category was provided.");
            }

            if (weight.Value < 0m || weight.Value > 100m)
            {
                throw new ArgumentException(
                    "Category weights must be between 0 and 100.");
            }
        }

        if (weights.Values.Sum() != 100m)
        {
            throw new ArgumentException(
                "Category weights must total 100%.");
        }

        var existingWeights = await _context.CategoryWeights
            .Where(w => w.CourseId == courseId)
            .ToListAsync();

        foreach (var existingWeight in existingWeights)
        {
            if (!Enum.TryParse<AssessmentCategory>(
                    existingWeight.Category,
                    true,
                    out var category) ||
                !weights.ContainsKey(category))
            {
                _context.CategoryWeights.Remove(existingWeight);
            }
        }

        foreach (var weight in weights)
        {
            var existingWeight = existingWeights.FirstOrDefault(w =>
                string.Equals(
                    w.Category,
                    weight.Key.ToString(),
                    StringComparison.OrdinalIgnoreCase));

            if (existingWeight == null)
            {
                _context.CategoryWeights.Add(new CategoryWeight
                {
                    Id = Guid.NewGuid(),
                    CourseId = courseId,
                    Category = weight.Key.ToString(),
                    WeightPercentage = weight.Value
                });
            }
            else
            {
                existingWeight.WeightPercentage = weight.Value;
            }
        }

        await _context.SaveChangesAsync();
    }
}