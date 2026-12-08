using GradebookAPI.DataTransferObjects;
using GradebookAPI.Models;
using GradebookAPI.Services;
using GradebookAPI.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GradebookAPI.Pages.Instructor
{
    public class InstructorModel : PageModel
    {
        private readonly ICourseService _courseService;
        private readonly IAssessmentService _assessmentService;
        private readonly IIdentityService _identityService;
        private readonly IGradebookAuthorizationService _authorizationService;
        private readonly IGradeService _gradeService;
        private readonly ICategoryWeightService _categoryWeightService;
        private readonly IGradeCalculationService _gradeCalculationService;
        private readonly IGradeReportService _gradeReportService;

        public List<CourseDto> Courses { get; private set; } = new();
        public List<Assessment> Assessments { get; private set; } = new();
        public List<UserDto> Students { get; private set; } = new();
        public List<Grade> Grades { get; private set; } = new();
        public List<CategoryWeight> CategoryWeights
        { get; private set; } = new();

        public List<AssessmentCategory> Categories { get; } =
            Enum.GetValues<AssessmentCategory>()
                .Where(c => c != AssessmentCategory.Undefined)
                .ToList();

        public bool HasValidCategoryWeights =>
            CategoryWeights.Count > 0 &&
            CategoryWeights.Sum(w => w.WeightPercentage) == 100m;

        public UserDto? CurrentUser { get; private set; }
        public string? ErrorMessage { get; private set; }

        [BindProperty(SupportsGet = true)]
        public string? CourseId { get; set; }

        public CreateAssessmentRequest NewAssessment { get; set; } = new()
        {
            Category = AssessmentCategory.Undefined
        };

        public InstructorModel(
            ICourseService courseService,
            IAssessmentService assessmentService,
            IIdentityService identityService,
            IGradebookAuthorizationService authorizationService,
            IGradeService gradeService,
            ICategoryWeightService categoryWeightService,
            IGradeCalculationService gradeCalculationService,
            IGradeReportService gradeReportService)
        {
            _courseService = courseService;
            _assessmentService = assessmentService;
            _identityService = identityService;
            _authorizationService = authorizationService;
            _gradeService = gradeService;
            _categoryWeightService = categoryWeightService;
            _gradeCalculationService = gradeCalculationService;
            _gradeReportService = gradeReportService;
        }

        public async Task OnGetAsync()
        {
            // Clear previously loaded page data.
            ErrorMessage = null;
            CurrentUser = null;
            Courses.Clear();
            Assessments.Clear();
            Students.Clear();
            Grades.Clear();

            try
            {
                // Identify the authenticated user.
                CurrentUser = await _authorizationService
                    .GetCurrentUserAsync();

                if (CurrentUser == null)
                {
                    ErrorMessage = "You must sign in to access the gradebook.";
                    CourseId = null;
                    return;
                }

                // Only instructors and administrators can access
                // the instructor dashboard.
                if (CurrentUser.Role != "instructor" &&
                    CurrentUser.Role != "admin")
                {
                    ErrorMessage = "You do not have permission to access this page.";
                    CourseId = null;
                    return;
                }

                // Retrieve courses from Module 02.
                var courses = await _courseService.GetCoursesAsync();

                // Administrators can manage all active courses.
                // Instructors can only manage their assigned courses.
                Courses = courses
                    .Where(course =>
                        !course.Archived &&
                        (CurrentUser.Role == "admin" ||
                         course.InstructorId == CurrentUser.Id))
                    .ToList();

                if (string.IsNullOrWhiteSpace(CourseId))
                    return;

                // Ensure the selected course belongs to the caller.
                var selectedCourse = Courses.FirstOrDefault(
                    course => course.Id == CourseId);

                if (selectedCourse == null)
                {
                    ErrorMessage = "The selected course is unavailable.";
                    CourseId = null;
                    return;
                }

                // Retrieve assessments belonging to the selected course.
                Assessments = await _assessmentService
                    .GetByCourseIdAsync(CourseId);

                // Retrieve existing grades belonging to the course.
                Grades = await _gradeService
                    .GetByCourseIdAsync(CourseId);

                // Retrieve category weights for the selected course.
                CategoryWeights = await _categoryWeightService
                    .GetByCourseIdAsync(CourseId);

                // Resolve enrolled student IDs through Module 01.
                foreach (var studentId in selectedCourse.Enrollments.Distinct())
                {
                    var student = await _identityService
                        .GetUserByIdAsync(studentId);

                    if (student != null &&
                        student.Active &&
                        student.Role == "student" &&
                        student.Id == studentId)
                    {
                        Students.Add(student);
                    }
                }

                // Display students alphabetically.
                Students = Students
                    .OrderBy(student => student.Name)
                    .ToList();
            }
            catch (HttpRequestException)
            {
                ErrorMessage = "Unable to retrieve external service data.";
            }
            catch (System.Text.Json.JsonException)
            {
                ErrorMessage = "Unable to read external service data.";
            }
            catch (InvalidOperationException)
            {
                ErrorMessage = "An external service is unavailable.";
            }
            catch (TaskCanceledException)
            {
                ErrorMessage = "An external service request timed out.";
            }
            catch (GradeException ex)
            {
                ErrorMessage = ex.Message;
            }
            catch (AssessmentException ex)
            {
                ErrorMessage = ex.Message;
            }

            if (ErrorMessage != null)
            {
                CourseId = null;
                Assessments.Clear();
                Students.Clear();
                Grades.Clear();
                CategoryWeights.Clear();
            }
        }

        public async Task<IActionResult> OnPostCreateAssessmentAsync(
            CreateAssessmentRequest newAssessment)
        {
            NewAssessment = newAssessment;
            CourseId = NewAssessment.CourseId;

            await OnGetAsync();

            if (ErrorMessage != null ||
                string.IsNullOrWhiteSpace(CourseId))
            {
                ModelState.AddModelError(
                    string.Empty,
                    "A valid course must be selected.");

                return Page();
            }

            if (!ModelState.IsValid)
                return Page();

            try
            {
                await _assessmentService.CreateAsync(NewAssessment);

                return RedirectToPage(new { CourseId });
            }
            catch (AssessmentException ex)
            {
                ModelState.AddModelError(
                    string.Empty,
                    ex.Message);

                return Page();
            }
        }

        public async Task<IActionResult> OnPostDeleteAssessmentAsync(
            Guid assessmentId)
        {
            await OnGetAsync();

            if (ErrorMessage != null ||
                string.IsNullOrWhiteSpace(CourseId))
            {
                return Page();
            }

            // Verify that the assessment belongs to the selected course.
            if (!Assessments.Any(a => a.Id == assessmentId))
            {
                ErrorMessage = "Assessment not found in the selected course.";
                return Page();
            }

            try
            {
                await _assessmentService.DeleteAsync(assessmentId);

                return RedirectToPage(new { CourseId });
            }
            catch (AssessmentException ex)
            {
                ErrorMessage = ex.Message;

                return Page();
            }
        }

        // Find an existing grade for a student and assessment.
        public Grade? FindGrade(
            string studentId,
            Guid assessmentId)
        {
            return Grades.FirstOrDefault(g =>
                g.StudentId == studentId &&
                g.AssessmentId == assessmentId);
        }

        // Create a new grade or update an existing grade.
        public async Task<IActionResult> OnPostSaveGradeAsync(
            string studentId,
            Guid assessmentId,
            decimal? score)
        {
            // Reload course data and verify authorization.
            await OnGetAsync();

            if (ErrorMessage != null ||
                string.IsNullOrWhiteSpace(CourseId))
            {
                return Page();
            }

            // Ensure a valid score was submitted.
            if (!ModelState.IsValid || score == null)
            {
                ErrorMessage = "A valid score is required.";
                return Page();
            }

            // Verify that the student is enrolled in the course.
            if (!Students.Any(s => s.Id == studentId))
            {
                ErrorMessage = "The student is not enrolled in this course.";
                return Page();
            }

            // Verify that the assessment belongs to the course.
            if (!Assessments.Any(a => a.Id == assessmentId))
            {
                ErrorMessage = "Assessment not found in this course.";
                return Page();
            }

            try
            {
                var existingGrade = FindGrade(
                    studentId,
                    assessmentId);

                if (existingGrade == null)
                {
                    // Create a grade if one does not already exist.
                    await _gradeService.CreateAsync(
                        new CreateGradeRequest
                        {
                            StudentId = studentId,
                            AssessmentId = assessmentId,
                            Score = score.Value
                        });
                }
                else
                {
                    // Update the existing grade.
                    await _gradeService.UpdateAsync(
                        existingGrade.Id,
                        new UpdateGradeRequest
                        {
                            Score = score.Value
                        });
                }

                return RedirectToPage(new { CourseId });
            }
            catch (GradeException ex)
            {
                ErrorMessage = ex.Message;
                return Page();
            }
        }

        // Delete an existing grade.
        public async Task<IActionResult> OnPostDeleteGradeAsync(
            Guid gradeId)
        {
            // Reload course data and verify authorization.
            await OnGetAsync();

            if (ErrorMessage != null ||
                string.IsNullOrWhiteSpace(CourseId))
            {
                return Page();
            }

            // Find the grade belonging to the selected course.
            var grade = Grades.FirstOrDefault(g => g.Id == gradeId);

            // Verify the grade belongs to an enrolled student
            // and an assessment within the selected course.
            if (grade == null ||
                !Students.Any(s => s.Id == grade.StudentId) ||
                !Assessments.Any(a => a.Id == grade.AssessmentId))
            {
                ErrorMessage = "Grade not found in the selected course.";
                return Page();
            }

            try
            {
                await _gradeService.DeleteAsync(gradeId);

                return RedirectToPage(new { CourseId });
            }
            catch (GradeException ex)
            {
                ErrorMessage = ex.Message;
                return Page();
            }
        }
        public decimal GetCategoryWeight(AssessmentCategory category)
        {
            return CategoryWeights.FirstOrDefault(w =>
                string.Equals(
                    w.Category,
                    category.ToString(),
                    StringComparison.OrdinalIgnoreCase))
                ?.WeightPercentage ?? 0m;
        }

        public decimal? GetOverallGrade(string studentId)
        {
            return _gradeCalculationService
                .CalculateStudentCoursePercentage(
                    studentId,
                    Assessments,
                    Grades,
                    CategoryWeights);
        }

        public decimal? GetFinalGrade(string studentId)
        {
            return _gradeCalculationService
                .CalculateStudentCoursePercentage(
                    studentId,
                    Assessments,
                    Grades,
                    CategoryWeights,
                    finalGrade: true);
        }

        public async Task<IActionResult> OnPostSaveCategoryWeightsAsync(
            Dictionary<AssessmentCategory, decimal> weights)
        {
            await OnGetAsync();

            if (ErrorMessage != null ||
                string.IsNullOrWhiteSpace(CourseId))
            {
                return Page();
            }

            if (!ModelState.IsValid)
            {
                ErrorMessage = "Invalid category weights were provided.";
                return Page();
            }

            try
            {
                await _categoryWeightService.SaveAsync(
                    CourseId,
                    weights);

                return RedirectToPage(new { CourseId });
            }
            catch (ArgumentException ex)
            {
                ErrorMessage = ex.Message;
                return Page();
            }
        }

        public async Task<IActionResult> OnGetExportReportAsync()
        {
            // Reload the course and verify instructor authorization.
            await OnGetAsync();

            if (ErrorMessage != null ||
                string.IsNullOrWhiteSpace(CourseId))
            {
                return Page();
            }

            try
            {
                var csv = _gradeReportService.GenerateCourseReport(
                    Students,
                    Assessments,
                    Grades,
                    CategoryWeights);

                var bytes = System.Text.Encoding.UTF8.GetBytes(csv);

                var safeCourseId = string.Concat(
                    CourseId.Where(c =>
                        char.IsLetterOrDigit(c) ||
                        c == '-' ||
                        c == '_'));

                var fileName = $"grade-report-{safeCourseId}.csv";

                return File(
                    bytes,
                    "text/csv; charset=utf-8",
                    fileName);
            }
            catch (ArgumentException ex)
            {
                ErrorMessage = ex.Message;
                return Page();
            }
        }
    }
}