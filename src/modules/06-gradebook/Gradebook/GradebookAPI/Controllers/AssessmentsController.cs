using GradebookAPI.DataTransferObjects;
using GradebookAPI.Models;
using GradebookAPI.Services;
using GradebookAPI.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace GradebookAPI.Controllers;

public class AssessmentsController : V1ApiController
{
    private readonly IAssessmentService _assessmentService;

    public AssessmentsController(
        IAssessmentService assessmentService)
    {
        _assessmentService = assessmentService;
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(Assessment))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
    public async Task<IActionResult> Create(
        [FromBody] CreateAssessmentRequest request)
    {
        try
        {
            var assessment = await _assessmentService.CreateAsync(request);

            return CreatedAtAction(
                nameof(GetById),
                new { id = assessment.Id },
                assessment);
        }
        catch (AssessmentException ex)
        {
            return HandleAssessmentError(ex);
        }
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Assessment))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(string))]
    public async Task<IActionResult> GetById([FromQuery] Guid id)
    {
        try
        {
            var assessment = await _assessmentService.GetByIdAsync(id);

            return Ok(assessment);
        }
        catch (AssessmentException ex)
        {
            return HandleAssessmentError(ex);
        }
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<Assessment>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
    public async Task<IActionResult> GetByCourseId(
        [FromQuery] string courseId)
    {
        try
        {
            var assessments = await _assessmentService
                .GetByCourseIdAsync(courseId);

            return Ok(assessments);
        }
        catch (AssessmentException ex)
        {
            return HandleAssessmentError(ex);
        }
    }

    [HttpPut]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Assessment))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(string))]
    public async Task<IActionResult> Update(
        [FromQuery] Guid id,
        [FromBody] UpdateAssessmentRequest request)
    {
        try
        {
            var assessment = await _assessmentService
                .UpdateAsync(id, request);

            return Ok(assessment);
        }
        catch (AssessmentException ex)
        {
            return HandleAssessmentError(ex);
        }
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(string))]
    [ProducesResponseType(StatusCodes.Status409Conflict, Type = typeof(string))]
    public async Task<IActionResult> Delete([FromQuery] Guid id)
    {
        try
        {
            await _assessmentService.DeleteAsync(id);

            return NoContent();
        }
        catch (AssessmentException ex)
        {
            return HandleAssessmentError(ex);
        }
    }

    private IActionResult HandleAssessmentError(
        AssessmentException exception)
    {
        return exception.Error switch
        {
            AssessmentError.Validation => BadRequest(exception.Message),
            AssessmentError.NotFound => NotFound(exception.Message),
            AssessmentError.Conflict => Conflict(exception.Message),
            _ => StatusCode(StatusCodes.Status500InternalServerError)
        };
    }
}