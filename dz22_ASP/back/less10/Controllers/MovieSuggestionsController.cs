using AutoMapper;
using Bll.DTO;
using Bll.Services;
using FluentValidation;
using less10.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace less10.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class MovieSuggestionsController(
        MovieSuggestionService _suggestionService,
        IValidator<CreateMovieSuggestionRequest> _createValidator,
        IValidator<UpdateMovieSuggestionStatusRequest> _statusValidator,
        IMapper _mapper,
        ILogger<MovieSuggestionsController> _logger) : ControllerBase
    {
        private string? CurrentUserId => User.FindFirst("sub")?.Value;

        [Authorize(Policy = "UserPolicy")]
        [HttpPost]
        public async Task<ActionResult<MovieSuggestionResponse>> Create([FromBody] CreateMovieSuggestionRequest request)
        {
            var userId = CurrentUserId;
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var validationResult = await _createValidator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                return BadRequest(new
                {
                    message = "Movie suggestion validation failed.",
                    errors = validationResult.Errors.Select(e => e.ErrorMessage).ToList()
                });
            }

            var dto = _mapper.Map<CreateMovieSuggestionDto>(request);
            var result = await _suggestionService.CreateAsync(userId, User.Identity?.Name, dto);

            if (!result.Succeeded || result.Data == null)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            var response = _mapper.Map<MovieSuggestionResponse>(result.Data);
            _logger.LogInformation("Movie suggestion {SuggestionId} submitted by {UserName}", response.Id, User.Identity?.Name);
            return StatusCode(StatusCodes.Status201Created, response);
        }

        [Authorize(Policy = "UserPolicy")]
        [HttpGet("my")]
        public async Task<ActionResult<List<MovieSuggestionResponse>>> GetMy()
        {
            var userId = CurrentUserId;
            if (string.IsNullOrEmpty(userId))
            {
                return Unauthorized();
            }

            var dtos = await _suggestionService.GetMyAsync(userId);
            return Ok(_mapper.Map<List<MovieSuggestionResponse>>(dtos));
        }

        [Authorize(Policy = "ManageCatalog")]
        [HttpGet]
        public async Task<ActionResult<List<MovieSuggestionResponse>>> GetAll()
        {
            var dtos = await _suggestionService.GetAllAsync();
            return Ok(_mapper.Map<List<MovieSuggestionResponse>>(dtos));
        }

        [Authorize(Policy = "ManageCatalog")]
        [HttpPut("{id:int}/status")]
        public async Task<ActionResult<MovieSuggestionResponse>> UpdateStatus(
    int id,
            [FromBody] UpdateMovieSuggestionStatusRequest request)
        {
            var reviewerId = CurrentUserId;
            if (string.IsNullOrEmpty(reviewerId))
            {
                return Unauthorized();
            }

            var validationResult = await _statusValidator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                return BadRequest(new
                {
                    message = "Status validation failed.",
                    errors = validationResult.Errors.Select(e => e.ErrorMessage).ToList()
                });
            }

            var dto = _mapper.Map<UpdateMovieSuggestionStatusDto>(request);
            var result = await _suggestionService.UpdateStatusAsync(id, reviewerId, User.Identity?.Name, dto);

            if (!result.Succeeded || result.Data == null)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            var response = _mapper.Map<MovieSuggestionResponse>(result.Data);
            _logger.LogInformation(
                "Movie suggestion {SuggestionId} updated to {Status} by {UserName}",
                response.Id, response.Status, User.Identity?.Name);
            return Ok(response);
        }
    }
}
