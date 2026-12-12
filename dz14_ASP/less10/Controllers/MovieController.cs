using AutoMapper;
using Bll.DTO;
using Bll.Services;
using BLL.DTO;
using Dll.Filters;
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
        IValidator<CreateMovieRequest> _createValidator,
        IValidator<UpdateMovieRequest> _updateValidator,
        IMapper _mapper,
        ILogger<MovieController> _logger) : ControllerBase
    {

        [AllowAnonymous]
        [HttpGet]
        public async Task<ActionResult<List<MovieResponse>>> GetAll()
        {
            var dtos = await _movieService.GetAllAsync();
            var response = _mapper.Map<List<MovieResponse>>(dtos);

            _logger.LogInformation("Returned {Count} movies", response.Count);

            return Ok(response);
        }

        [AllowAnonymous]
        [HttpGet("{id:int}")]
        public async Task<ActionResult<MovieResponse>> GetById(int id)
        {
            var dto = await _movieService.GetByIdAsync(id);
            if (dto == null)
            {
                _logger.LogWarning("Movie {MovieId} not found", id);
                return NotFound("Movie not found");
            }
            

            var response = _mapper.Map<MovieResponse>(dto);
            _logger.LogInformation("Returned movie {MovieId}", id);
            return Ok(response);
        }

        [HttpPost]
        public async Task<ActionResult<MovieResponse>> Create([FromBody] CreateMovieRequest data)
        {
            var validationResult = await _createValidator.ValidateAsync(data);
            if (!validationResult.IsValid){
                _logger.LogWarning("Invalid movie data sent by {UserName}", User.Identity?.Name);
                return BadRequest(validationResult.Errors);
            }

            var dto = _mapper.Map<CreateMovieDto>(data);

            var createdDto = await _movieService.CreateAsync(dto);
            if (createdDto == null) {
                _logger.LogWarning("Duplicate movie creation attempt by {UserName}", User.Identity?.Name);
                return BadRequest("Movie already exists");
            }

            var response = _mapper.Map<MovieResponse>(createdDto);
            _logger.LogInformation("Movie created by {UserName}", User.Identity?.Name);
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
            bool isDeleted = await _movieService.DeleteAsync(id);
            if (!isDeleted)
            {
                _logger.LogWarning("Movie {MovieId} not found for delete by {UserName}", id, User.Identity?.Name);
                return NotFound("Movie not found");
            }
            _logger.LogInformation("Movie {MovieId} deleted by {UserName}", id, User.Identity?.Name);
            return Ok("Movie deleted");
        }

        [AllowAnonymous]
        [HttpGet("search")]
        public async Task<ActionResult<PagedResult<MovieResponse>>> Search([FromQuery] MovieFilter filter)
        {
            var pagedDtos = await _movieService.SearchMovieByFilterAsync(filter);

            var response = new PagedResult<MovieResponse>
            {
                Items = _mapper.Map<List<MovieResponse>>(pagedDtos.Items),
                TotalCount = pagedDtos.TotalCount,
                Page = pagedDtos.Page,
                PageSize = pagedDtos.PageSize
            };

            _logger.LogInformation(
                "Returned {Count} of {TotalCount} movies from search (Page {Page})",
                response.Items.Count,
                response.TotalCount,
                response.Page);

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
            return Ok("Movie published");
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
            return Ok("Movie unpublished");
        }
    }
}
