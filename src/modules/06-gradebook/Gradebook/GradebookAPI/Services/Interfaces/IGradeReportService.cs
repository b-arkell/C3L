using GradebookAPI.DataTransferObjects;
using GradebookAPI.Models;

namespace GradebookAPI.Services.Interfaces;

public interface IGradeReportService
{
    string GenerateCourseReport(
        IEnumerable<UserDto> students,
        IEnumerable<Assessment> assessments,
        IEnumerable<Grade> grades,
        IEnumerable<CategoryWeight> categoryWeights);
}