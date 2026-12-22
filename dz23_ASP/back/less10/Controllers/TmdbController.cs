using AutoMapper;
using Bll.Services;
using less10.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace less10.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class TmdbController(
        TmdbService _tmdbService,
        IMapper _mapper) : ControllerBase
    {
        [HttpGet("search")]
        public async Task<ActionResult<List<TmdbMovieResponse>>> Search([FromQuery] string query)
        {
            var result = await _tmdbService.SearchMoviesAsync(query);
            if (!result.Succeeded || result.Data == null)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            return Ok(_mapper.Map<List<TmdbMovieResponse>>(result.Data));
        }

        [HttpPost("import/{tmdbId:int}")]
        public async Task<ActionResult<TmdbImportResponse>> Import(int tmdbId)
        {
            var adminId = User.FindFirst("sub")?.Value;
            var result = await _tmdbService.ImportMovieAsync(tmdbId, adminId);

            if (!result.Succeeded || result.Data == null)
            {
                return StatusCode(result.StatusCode, new { message = result.Message });
            }

            var response = new TmdbImportResponse
            {
                AlreadyImported = result.Data.AlreadyImported,
                Message = result.Message,
                Movie = _mapper.Map<MovieResponse>(result.Data.Movie)
            };

            return StatusCode(result.StatusCode, response);
        }
    }
}
