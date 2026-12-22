using AutoMapper;
using Bll.DTO;
using Bll.Services;
using Dll.Filters;
using Domain.Models;
using FluentValidation;
using less10.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace less10.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Policy = "ManageCatalog")]
    public class MovieSessionController(
        MovieSessionService _sessionService,
        IValidator<CreateMovieSessionRequest> _createValidator,
        IValidator<UpdateMovieSessionRequest> _updateValidator,
        IMapper _mapper,
        ILogger<MovieSessionController> _logger) : ControllerBase
    {
        [AllowAnonymous]
        [HttpGet]
        public async Task<ActionResult<List<MovieSessionResponse>>> GetAll([FromQuery] MovieSessionFilter filter)
        {
            var result = await _sessionService.GetByFilterAsync(filter);
            if (!result.Succeeded || result.Data == null)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(_mapper.Map<List<MovieSessionResponse>>(result.Data));
        }

        [AllowAnonymous]
        [HttpGet("{id:int}")]
        public async Task<ActionResult<MovieSessionResponse>> GetById(int id)
        {
            var dto = await _sessionService.GetByIdAsync(id);
            if (dto == null)
            {
                return NotFound(new { message = $"Session with id '{id}' was not found." });
            }

            return Ok(_mapper.Map<MovieSessionResponse>(dto));
        }

        [HttpPost]
        public async Task<ActionResult<MovieSessionResponse>> Create([FromBody] CreateMovieSessionRequest data)
        {
            var validationResult = await _createValidator.ValidateAsync(data);
            if (!validationResult.IsValid)
            {
                return BadRequest(new
                {
                    message = "Session validation failed.",
                    errors = validationResult.Errors.Select(e => e.ErrorMessage).ToList()
                });
            }

            var dto = _mapper.Map<CreateMovieSessionDto>(data);
            var result = await _sessionService.CreateAsync(dto);

            if (!result.Succeeded || result.Data == null)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            var response = _mapper.Map<MovieSessionResponse>(result.Data);
            _logger.LogInformation("Session {SessionId} created by {UserName}", response.Id, User.Identity?.Name);
            return StatusCode(StatusCodes.Status201Created, response);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<MovieSessionResponse>> Update(int id, [FromBody] UpdateMovieSessionRequest data)
        {
            var validationResult = await _updateValidator.ValidateAsync(data);
            if (!validationResult.IsValid)
            {
                return BadRequest(new
                {
                    message = "Session validation failed.",
                    errors = validationResult.Errors.Select(e => e.ErrorMessage).ToList()
                });
            }

            var dto = _mapper.Map<UpdateMovieSessionDto>(data);
            var result = await _sessionService.UpdateAsync(id, dto);

            if (!result.Succeeded || result.Data == null)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            var response = _mapper.Map<MovieSessionResponse>(result.Data);
            _logger.LogInformation("Session {SessionId} updated by {UserName}", response.Id, User.Identity?.Name);
            return Ok(response);
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _sessionService.DeleteAsync(id);
            if (!result.Succeeded)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            _logger.LogInformation("Session {SessionId} deleted by {UserName}", id, User.Identity?.Name);
            return Ok(new { message = result.Message });
        }
    }
}
