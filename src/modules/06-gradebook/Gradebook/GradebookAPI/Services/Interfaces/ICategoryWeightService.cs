using GradebookAPI.Models;

namespace GradebookAPI.Services.Interfaces;

public interface ICategoryWeightService
{
    Task<List<CategoryWeight>> GetByCourseIdAsync(
        string courseId);

    Task SaveAsync(
        string courseId,
        Dictionary<AssessmentCategory, decimal> weights);
}