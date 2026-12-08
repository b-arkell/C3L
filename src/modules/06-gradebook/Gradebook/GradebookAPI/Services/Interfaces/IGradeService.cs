using GradebookAPI.DataTransferObjects;
using GradebookAPI.Models;

namespace GradebookAPI.Services.Interfaces;

public interface IGradeService
{
    Task<Grade> CreateAsync(CreateGradeRequest request);

    Task<Grade> GetByIdAsync(Guid id);

    Task<List<Grade>> GetByAssessmentIdAsync(Guid assessmentId);

    Task<List<Grade>> GetByStudentIdAsync(string studentId);

    Task<List<Grade>> GetByCourseIdAsync(string courseId);

    Task<Grade> UpdateAsync(Guid id, UpdateGradeRequest request);

    Task DeleteAsync(Guid id);
}