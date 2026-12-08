using System.Globalization;
using System.Text;
using GradebookAPI.DataTransferObjects;
using GradebookAPI.Models;
using GradebookAPI.Services.Interfaces;

namespace GradebookAPI.Services;

public class GradeReportService : IGradeReportService
{
    private readonly IGradeCalculationService _gradeCalculationService;

    public GradeReportService(
        IGradeCalculationService gradeCalculationService)
    {
        _gradeCalculationService = gradeCalculationService;
    }

    public string GenerateCourseReport(
        IEnumerable<UserDto> students,
        IEnumerable<Assessment> assessments,
        IEnumerable<Grade> grades,
        IEnumerable<CategoryWeight> categoryWeights)
    {
        ArgumentNullException.ThrowIfNull(students);
        ArgumentNullException.ThrowIfNull(assessments);
        ArgumentNullException.ThrowIfNull(grades);
        ArgumentNullException.ThrowIfNull(categoryWeights);

        var studentList = students
            .OrderBy(s => s.Name)
            .ToList();

        var assessmentList = assessments.ToList();
        var gradeList = grades.ToList();
        var weightList = categoryWeights.ToList();

        var csv = new StringBuilder();

        // Construct the report header.
        var headers = new List<string>
        {
            "Student ID",
            "Student Name"
        };

        foreach (var assessment in assessmentList)
        {
            headers.Add(
                $"{assessment.Title} " +
                $"(/{FormatNumber(assessment.MaxScore)})");
        }

        headers.Add("Overall Grade (%)");
        headers.Add("Final Grade (%)");

        csv.AppendLine(
            string.Join(",", headers.Select(EscapeCsv)));

        // Generate one report row for each student.
        foreach (var student in studentList)
        {
            var row = new List<string>
            {
                EscapeCsv(student.Id),
                EscapeCsv(student.Name)
            };

            foreach (var assessment in assessmentList)
            {
                var grade = gradeList.FirstOrDefault(g =>
                    g.StudentId == student.Id &&
                    g.AssessmentId == assessment.Id);

                row.Add(
                    grade == null
                        ? string.Empty
                        : FormatNumber(grade.Score));
            }

            var overallGrade = _gradeCalculationService
                .CalculateStudentCoursePercentage(
                    student.Id,
                    assessmentList,
                    gradeList,
                    weightList);

            var finalGrade = _gradeCalculationService
                .CalculateStudentCoursePercentage(
                    student.Id,
                    assessmentList,
                    gradeList,
                    weightList,
                    finalGrade: true);

            row.Add(
                overallGrade.HasValue
                    ? FormatNumber(overallGrade.Value)
                    : string.Empty);

            row.Add(
                finalGrade.HasValue
                    ? FormatNumber(finalGrade.Value)
                    : "Pending");

            csv.AppendLine(string.Join(",", row));
        }

        return csv.ToString();
    }

    private static string FormatNumber(decimal value)
    {
        return value.ToString(
            "0.##",
            CultureInfo.InvariantCulture);
    }

    private static string EscapeCsv(string value)
    {
        value ??= string.Empty;

        // Prevent spreadsheet formula injection.
        var trimmed = value.TrimStart();

        if ((trimmed.Length > 0 &&
             "=+-@".Contains(trimmed[0])) ||
            value.StartsWith('\t') ||
            value.StartsWith('\r') ||
            value.StartsWith('\n'))
        {
            value = "'" + value;
        }

        // Escape quotation marks and delimit the field.
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}