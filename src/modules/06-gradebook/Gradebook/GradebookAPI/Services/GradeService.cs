using GradebookAPI.Data;
using GradebookAPI.DataTransferObjects;
using GradebookAPI.Models;
using GradebookAPI.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GradebookAPI.Services;

public class GradeService : IGradeService
{
    private readonly GradebookDbContext _context;
    private readonly ILogger<GradeService> _logger;
    private readonly TimeProvider _timeProvider;

    public GradeService(
        GradebookDbContext context,
        ILogger<GradeService> logger,
        TimeProvider timeProvider)
    {
        _context = context;
        _logger = logger;
        _timeProvider = timeProvider;
    }

    public async Task<Grade> CreateAsync(
        CreateGradeRequest request)
    {
        // Validate the student identifier.
        if (string.IsNullOrWhiteSpace(request.StudentId))
        {
            throw new GradeException(
                GradeErrorType.Validation,
                "Student ID is required.");
        }

        // Validate the assessment identifier.
        if (request.AssessmentId == Guid.Empty)
        {
            throw new GradeException(
                GradeErrorType.Validation,
                "A valid assessment ID is required.");
        }

        ValidateScore(request.Score);

        // Find the assessment being graded.
        var assessment = await _context.Assessments
            .AsNoTracking()
            .FirstOrDefaultAsync(
                a => a.Id == request.AssessmentId);

        if (assessment == null)
        {
            throw new GradeException(
                GradeErrorType.NotFound,
                "Assessment not found.");
        }

        ValidateMaximumScore(
            request.Score,
            assessment.MaxScore);

        var studentId = request.StudentId.Trim();

        // A student can only have one grade per assessment.
        var gradeExists = await _context.Grades
            .AnyAsync(g =>
                g.StudentId == studentId &&
                g.AssessmentId == request.AssessmentId);

        if (gradeExists)
        {
            throw new GradeException(
                GradeErrorType.Conflict,
                "A grade already exists for this student and assessment.");
        }

        var grade = new Grade
        {
            Id = Guid.NewGuid(),
            StudentId = studentId,
            AssessmentId = request.AssessmentId,
            Score = request.Score,
            GradedAt = _timeProvider.GetUtcNow()
        };

        _context.Grades.Add(grade);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Created grade {GradeId} for assessment {AssessmentId}",
            grade.Id,
            grade.AssessmentId);

        return grade;
    }

    public async Task<Grade> GetByIdAsync(Guid id)
    {
        ValidateGradeId(id);

        var grade = await _context.Grades
            .AsNoTracking()
            .FirstOrDefaultAsync(g => g.Id == id);

        if (grade == null)
        {
            throw new GradeException(
                GradeErrorType.NotFound,
                "Grade not found.");
        }

        return grade;
    }

    public async Task<List<Grade>> GetByAssessmentIdAsync(
        Guid assessmentId)
    {
        if (assessmentId == Guid.Empty)
        {
            throw new GradeException(
                GradeErrorType.Validation,
                "A valid assessment ID is required.");
        }

        var assessmentExists = await _context.Assessments
            .AnyAsync(a => a.Id == assessmentId);

        if (!assessmentExists)
        {
            throw new GradeException(
                GradeErrorType.NotFound,
                "Assessment not found.");
        }

        return await _context.Grades
            .AsNoTracking()
            .Where(g => g.AssessmentId == assessmentId)
            .OrderBy(g => g.StudentId)
            .ToListAsync();
    }

    public async Task<List<Grade>> GetByStudentIdAsync(
        string studentId)
    {
        if (string.IsNullOrWhiteSpace(studentId))
        {
            throw new GradeException(
                GradeErrorType.Validation,
                "Student ID is required.");
        }

        studentId = studentId.Trim();

        return await _context.Grades
            .AsNoTracking()
            .Where(g => g.StudentId == studentId)
            .OrderBy(g => g.AssessmentId)
            .ToListAsync();
    }

    public async Task<List<Grade>> GetByCourseIdAsync(
        string courseId)
    {
        if (string.IsNullOrWhiteSpace(courseId))
        {
            throw new GradeException(
                GradeErrorType.Validation,
                "Course ID is required.");
        }

        courseId = courseId.Trim();

        var assessmentIds = await _context.Assessments
            .AsNoTracking()
            .Where(a => a.CourseId == courseId)
            .Select(a => a.Id)
            .ToListAsync();

        return await _context.Grades
            .AsNoTracking()
            .Where(g => assessmentIds.Contains(g.AssessmentId))
            .OrderBy(g => g.AssessmentId)
            .ThenBy(g => g.StudentId)
            .ToListAsync();
    }

    public async Task<Grade> UpdateAsync(
        Guid id,
        UpdateGradeRequest request)
    {
        ValidateGradeId(id);
        ValidateScore(request.Score);

        var grade = await _context.Grades
            .FirstOrDefaultAsync(g => g.Id == id);

        if (grade == null)
        {
            throw new GradeException(
                GradeErrorType.NotFound,
                "Grade not found.");
        }

        var assessment = await _context.Assessments
            .AsNoTracking()
            .FirstOrDefaultAsync(
                a => a.Id == grade.AssessmentId);

        if (assessment == null)
        {
            throw new GradeException(
                GradeErrorType.NotFound,
                "Assessment not found.");
        }

        ValidateMaximumScore(
            request.Score,
            assessment.MaxScore);

        grade.Score = request.Score;
        grade.GradedAt = _timeProvider.GetUtcNow();

        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Updated grade {GradeId} for assessment {AssessmentId}",
            grade.Id,
            grade.AssessmentId);

        return grade;
    }

    public async Task DeleteAsync(Guid id)
    {
        ValidateGradeId(id);

        var grade = await _context.Grades
            .FirstOrDefaultAsync(g => g.Id == id);

        if (grade == null)
        {
            throw new GradeException(
                GradeErrorType.NotFound,
                "Grade not found.");
        }

        _context.Grades.Remove(grade);
        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Deleted grade {GradeId} for assessment {AssessmentId}",
            grade.Id,
            grade.AssessmentId);
    }

    private static void ValidateGradeId(Guid id)
    {
        if (id == Guid.Empty)
        {
            throw new GradeException(
                GradeErrorType.Validation,
                "A valid grade ID is required.");
        }
    }

    private static void ValidateScore(decimal score)
    {
        if (score is < 0 or > 100000)
        {
            throw new GradeException(
                GradeErrorType.Validation,
                "Score must be between 0 and 100000.");
        }
    }

    private static void ValidateMaximumScore(
        decimal score,
        decimal maxScore)
    {
        if (score > maxScore)
        {
            throw new GradeException(
                GradeErrorType.Validation,
                "Score cannot exceed the assessment's maximum score.");
        }
    }
}