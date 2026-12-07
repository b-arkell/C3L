using GradebookAPI.DataTransferObjects;
using GradebookAPI.Models;
using GradebookAPI.Services;
using GradebookAPI.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace GradebookAPI.Controllers;

public class GradesController : V1ApiController
{
    private readonly IGradeService _gradeService;

    public GradesController(IGradeService gradeService)
    {
        _gradeService = gradeService;
    }

    [HttpPost]
    [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(Grade))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(string))]
    [ProducesResponseType(StatusCodes.Status409Conflict, Type = typeof(string))]
    public async Task<IActionResult> Create(
        [FromBody] CreateGradeRequest request)
    {
        try
        {
            var grade = await _gradeService.CreateAsync(request);

            return CreatedAtAction(
                nameof(GetById),
                new { id = grade.Id },
                grade);
        }
        catch (GradeException ex)
        {
            return HandleGradeException(ex);
        }
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Grade))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(string))]
    public async Task<IActionResult> GetById(Guid id)
    {
        try
        {
            return Ok(await _gradeService.GetByIdAsync(id));
        }
        catch (GradeException ex)
        {
            return HandleGradeException(ex);
        }
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<Grade>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(string))]
    public async Task<IActionResult> GetByAssessmentId(Guid assessmentId)
    {
        try
        {
            return Ok(await _gradeService
                .GetByAssessmentIdAsync(assessmentId));
        }
        catch (GradeException ex)
        {
            return HandleGradeException(ex);
        }
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<Grade>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
    public async Task<IActionResult> GetByStudentId(string studentId)
    {
        try
        {
            return Ok(await _gradeService
                .GetByStudentIdAsync(studentId));
        }
        catch (GradeException ex)
        {
            return HandleGradeException(ex);
        }
    }

    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(IEnumerable<Grade>))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
    public async Task<IActionResult> GetByCourseId(string courseId)
    {
        try
        {
            return Ok(await _gradeService
                .GetByCourseIdAsync(courseId));
        }
        catch (GradeException ex)
        {
            return HandleGradeException(ex);
        }
    }

    [HttpPut]
    [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Grade))]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(string))]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateGradeRequest request)
    {
        try
        {
            return Ok(await _gradeService.UpdateAsync(id, request));
        }
        catch (GradeException ex)
        {
            return HandleGradeException(ex);
        }
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(string))]
    [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(string))]
    public async Task<IActionResult> Delete(Guid id)
    {
        try
        {
            await _gradeService.DeleteAsync(id);

            return NoContent();
        }
        catch (GradeException ex)
        {
            return HandleGradeException(ex);
        }
    }

    private IActionResult HandleGradeException(GradeException ex)
    {
        return ex.ErrorType switch
        {
            GradeErrorType.Validation => BadRequest(ex.Message),
            GradeErrorType.NotFound => NotFound(ex.Message),
            GradeErrorType.Conflict => Conflict(ex.Message),
            _ => StatusCode(500, "An unexpected grade error occurred.")
        };
    }
}