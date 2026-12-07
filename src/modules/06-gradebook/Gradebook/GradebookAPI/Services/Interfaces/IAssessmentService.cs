using GradebookAPI.DataTransferObjects;
using GradebookAPI.Models;

namespace GradebookAPI.Services.Interfaces;

public interface IAssessmentService
{
    Task<Assessment> CreateAsync(
        CreateAssessmentRequest request);

    Task<Assessment> GetByIdAsync(Guid id);

    Task<List<Assessment>> GetByCourseIdAsync(
        string courseId);

    Task<Assessment> UpdateAsync(
        Guid id,
        UpdateAssessmentRequest request);

    Task DeleteAsync(Guid id);
}