using GradebookAPI.DataTransferObjects;
using GradebookAPI.Services;
using GradebookAPI.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace GradebookAPI.Pages.Instructor
{
    public class EditAssessmentModel : PageModel
    {
        private readonly IAssessmentService _assessmentService;
        private readonly IGradebookAuthorizationService _authorizationService;

        [BindProperty(SupportsGet = true)]
        public Guid Id { get; set; }

        [BindProperty(SupportsGet = true)]
        public string CourseId { get; set; } = string.Empty;

        [BindProperty]
        public UpdateAssessmentRequest Input { get; set; } = new();

        public EditAssessmentModel(
            IAssessmentService assessmentService,
            IGradebookAuthorizationService authorizationService)
        {
            _assessmentService = assessmentService;
            _authorizationService = authorizationService;
        }

        private async Task<IActionResult?> ValidateCourseAccessAsync()
        {
            try
            {
                var user = await _authorizationService
                    .GetCurrentUserAsync();

                if (user == null)
                    return Unauthorized();

                if (!await _authorizationService
                    .CanManageCourseAsync(CourseId))
                {
                    return StatusCode(StatusCodes.Status403Forbidden);
                }

                return null;
            }
            catch (HttpRequestException)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable);
            }
            catch (System.Text.Json.JsonException)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable);
            }
            catch (InvalidOperationException)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable);
            }
            catch (TaskCanceledException)
            {
                return StatusCode(StatusCodes.Status503ServiceUnavailable);
            }
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var accessError = await ValidateCourseAccessAsync();

            if (accessError != null)
                return accessError;

            try
            {
                var assessment = await _assessmentService
                    .GetByIdAsync(Id);

                if (assessment.CourseId != CourseId)
                    return NotFound();

                Input = new UpdateAssessmentRequest
                {
                    Title = assessment.Title,
                    Category = assessment.Category,
                    MaxScore = assessment.MaxScore,
                    WeightPercentage = assessment.WeightPercentage,
                    DueDate = assessment.DueDate
                };

                return Page();
            }
            catch (AssessmentException ex)
            {
                if (ex.Error == AssessmentError.NotFound)
                    return NotFound();

                return BadRequest(ex.Message);
            }
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var accessError = await ValidateCourseAccessAsync();

            if (accessError != null)
                return accessError;

            try
            {
                var assessment = await _assessmentService
                    .GetByIdAsync(Id);

                if (assessment.CourseId != CourseId)
                    return NotFound();

                if (!ModelState.IsValid)
                    return Page();

                await _assessmentService.UpdateAsync(Id, Input);

                return RedirectToPage(
                    "/Instructor/Instructor",
                    new { CourseId });
            }
            catch (AssessmentException ex)
            {
                if (ex.Error == AssessmentError.NotFound)
                    return NotFound();

                ModelState.AddModelError(
                    string.Empty,
                    ex.Message);

                return Page();
            }
        }
    }
}