using AutoMapper;
using Bll.DTO;
using Bll.Services;
using BLL.DTO;
using Dll.Filters;
using Domain.Models;
using FluentValidation;
using less10.Contracts;
using less10.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace less10.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Policy = "ManageCatalog")]
    public class MovieController(
        MovieService _movieService,
        MovieSessionService _sessionService,
        SubscriptionAccessService _subscriptionAccess,
        IValidator<CreateMovieRequest> _createValidator,
        IValidator<UpdateMovieRequest> _updateValidator,
        IMapper _mapper,
        ILogger<MovieController> _logger) : ControllerBase
    {
        private bool IsPrivilegedUser =>
            User.IsInRole("Admin") || User.IsInRole("Manager");

        private string? CurrentUserId =>
            User.FindFirst("sub")?.Value;


        private static void ApplyAccessMask(MovieResponse movie, SubscriptionTier userTier, bool isPrivileged)
        {
            movie.HasAccess = isPrivileged || userTier >= movie.RequiredTier;
            if (!movie.HasAccess)
            {
                movie.FilmUrl = string.Empty;
            }
        }

        [AllowAnonymous]
        [HttpGet]
        public async Task<ActionResult<List<MovieResponse>>> GetAll()
        {
            var dtos = await _movieService.GetAllAsync();
            var response = _mapper.Map<List<MovieResponse>>(dtos);

            var userTier = await _subscriptionAccess.GetUserActiveTierAsync(CurrentUserId);
            foreach (var item in response)
            {
                ApplyAccessMask(item, userTier, IsPrivilegedUser);
            }

            _logger.LogInformation("Returned {Count} movies", response.Count);
            return Ok(response);
        }


        [AllowAnonymous]
        [HttpGet("available")]
        public async Task<ActionResult<List<MovieResponse>>> GetAvailable()
        {
            var userTier = await _subscriptionAccess.GetUserActiveTierAsync(CurrentUserId);
            var dtos = await _movieService.GetAvailableAsync(userTier);
            var response = _mapper.Map<List<MovieResponse>>(dtos);

            foreach (var item in response)
            {
                item.HasAccess = true;
            }

            return Ok(response);
        }

        [AllowAnonymous]
        [HttpGet("{id:int}")]
        public async Task<ActionResult<MovieResponse>> GetById(int id)
        {
            var dto = await _movieService.GetByIdAsync(id, includeUnpublished: IsPrivilegedUser);
            if (dto == null)
            {
                _logger.LogWarning("Movie {MovieId} not found", id);
                return NotFound(new { message = "Movie not found" });
            }

            var response = _mapper.Map<MovieResponse>(dto);
            var userTier = await _subscriptionAccess.GetUserActiveTierAsync(CurrentUserId);
            ApplyAccessMask(response, userTier, IsPrivilegedUser);

            _logger.LogInformation("Returned movie {MovieId}", id);
            return Ok(response);
        }

        [AllowAnonymous]
        [HttpGet("{id:int}/sessions")]
        public async Task<ActionResult<List<MovieSessionResponse>>> GetSessions(int id)
        {
            var movie = await _movieService.GetByIdAsync(id, includeUnpublished: IsPrivilegedUser);
            if (movie == null)
            {
                return NotFound(new { message = "Movie not found" });
            }

            var sessions = await _sessionService.GetUpcomingByMovieIdAsync(id);
            return Ok(_mapper.Map<List<MovieSessionResponse>>(sessions));
        }

        [Authorize]
        [HttpGet("{id:int}/watch")]
        public async Task<ActionResult<MovieWatchResponse>> Watch(int id)
        {
            var dto = await _movieService.GetByIdAsync(id, includeUnpublished: IsPrivilegedUser);
            if (dto == null)
            {
                return NotFound(new { message = "Movie not found" });
            }

            var userTier = await _subscriptionAccess.GetUserActiveTierAsync(CurrentUserId);
            if (!IsPrivilegedUser && userTier < dto.RequiredTier)
            {
                _logger.LogWarning(
                    "Access denied to movie {MovieId} for user {UserId}. Required: {Required}, Current: {Current}",
                    id, CurrentUserId, dto.RequiredTier, userTier);

                return StatusCode(StatusCodes.Status403Forbidden, new
                {
                    message = $"Subscription tier '{dto.RequiredTier}' is required to watch this movie."
                });
            }

            return Ok(new MovieWatchResponse
            {
                Title = dto.Title,
                FilmUrl = dto.FilmUrl,
                RequiredTier = dto.RequiredTier
            });
        }

        [HttpPost]
        public async Task<ActionResult<MovieResponse>> Create([FromBody] CreateMovieRequest data)
        {
            var validationResult = await _createValidator.ValidateAsync(data);
            if (!validationResult.IsValid)
            {
                _logger.LogWarning("Invalid movie data sent by {UserName}", User.Identity?.Name);
                return BadRequest(validationResult.Errors);
            }

            var dto = _mapper.Map<CreateMovieDto>(data);
            var createdDto = await _movieService.CreateAsync(dto);
            if (createdDto == null)
            {
                _logger.LogWarning("Duplicate movie creation attempt by {UserName}", User.Identity?.Name);
                return BadRequest("Movie already exists");
            }

            var response = _mapper.Map<MovieResponse>(createdDto);
            _logger.LogInformation("Movie created by {UserName} with tier {Tier}", User.Identity?.Name, response.RequiredTier);
            return Ok(response);
        }

        [HttpPut("{id:int}")]
        public async Task<ActionResult<MovieResponse>> Update(int id, [FromBody] UpdateMovieRequest data)
        {
            var validationResult = await _updateValidator.ValidateAsync(data);
            if (!validationResult.IsValid)
            {
                _logger.LogWarning("Invalid data for movie {MovieId} sent by {UserName}", id, User.Identity?.Name);
                return BadRequest(validationResult.Errors);
            }

            var dto = _mapper.Map<UpdateMovieDto>(data);
            var updatedDto = await _movieService.UpdateAsync(id, dto);
            if (updatedDto == null)
            {
                _logger.LogWarning("Movie {MovieId} not found for update by {UserName}", id, User.Identity?.Name);
                return NotFound("Movie not found");
            }

            var response = _mapper.Map<MovieResponse>(updatedDto);
            _logger.LogInformation("Movie {MovieId} updated by {UserName}", id, User.Identity?.Name);
            return Ok(response);
        }

        [Authorize(Policy = "DeleteMovie")]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var result = await _movieService.DeleteAsync(id);
            if (!result.Succeeded)
            {
                _logger.LogWarning("Cannot delete movie {MovieId}: {Message}", id, result.Message);
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            _logger.LogInformation("Movie {MovieId} deleted by {UserName}", id, User.Identity?.Name);
            return Ok(new { message = result.Message });
        }

        [AllowAnonymous]
        [HttpGet("search")]
        public async Task<ActionResult<PagedResult<MovieResponse>>> Search([FromQuery] MovieFilter filter)
        {
            var pagedDtos = await _movieService.SearchMovieByFilterAsync(filter);
            var items = _mapper.Map<List<MovieResponse>>(pagedDtos.Items);

            var userTier = await _subscriptionAccess.GetUserActiveTierAsync(CurrentUserId);
            foreach (var item in items)
            {
                ApplyAccessMask(item, userTier, IsPrivilegedUser);
            }

            var response = new PagedResult<MovieResponse>
            {
                Items = items,
                TotalCount = pagedDtos.TotalCount,
                Page = pagedDtos.Page,
                PageSize = pagedDtos.PageSize
            };

            return Ok(response);
        }

        [Authorize(Policy = "PublishMovie")]
        [HttpPost("{id:int}/publish")]
        public async Task<IActionResult> Publish(int id)
        {
            bool isPublished = await _movieService.PublishAsync(id);
            if (!isPublished)
            {
                _logger.LogWarning("Movie {MovieId} not found for publish by {UserName}", id, User.Identity?.Name);
                return NotFound("Movie not found");
            }
            _logger.LogInformation("Movie {MovieId} published by {UserName}", id, User.Identity?.Name);
            return Ok(new { message = "Movie published" });
        }

        [HttpPost("{id:int}/unpublish")]
        public async Task<IActionResult> Unpublish(int id)
        {
            bool isUnpublished = await _movieService.UnpublishAsync(id);
            if (!isUnpublished)
            {
                _logger.LogWarning("Movie {MovieId} not found for unpublish by {UserName}", id, User.Identity?.Name);
                return NotFound("Movie not found");
            }
            _logger.LogInformation("Movie {MovieId} unpublished by {UserName}", id, User.Identity?.Name);
            return Ok(new { message = "Movie unpublished" });
        }

        [HttpGet("drafts")]
        public async Task<ActionResult<List<MovieResponse>>> GetDrafts()
        {
            var dtos = await _movieService.GetDraftsAsync();
            var response = _mapper.Map<List<MovieResponse>>(dtos);
            return Ok(response);
        }
    }
}
