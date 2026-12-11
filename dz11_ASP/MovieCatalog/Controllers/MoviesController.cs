using Microsoft.AspNetCore.Mvc;
using MovieCatalog.Models;

namespace MovieCatalog.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MoviesController : ControllerBase
    {
        private static readonly List<Movie> _movies = new()
        {
            new Movie { Id = 1, Title = "Inception", Genre = "Sci-Fi", Year = 2010, Rating = 8.8 },
            new Movie { Id = 2, Title = "The Dark Knight", Genre = "Action", Year = 2008, Rating = 9.0 },
            new Movie { Id = 3, Title = "Interstellar", Genre = "Sci-Fi", Year = 2014, Rating = 8.7 },
            new Movie { Id = 4, Title = "Dune", Genre = "Sci-Fi", Year = 2021, Rating = 8.0 },
            new Movie { Id = 5, Title = "The Matrix", Genre = "Sci-Fi", Year = 1999, Rating = 8.7 }
        };

        [HttpGet]
        public ActionResult<IEnumerable<Movie>> GetAll()
        {
            return Ok(_movies);
        }

        [HttpGet("{id:int}")]
        public ActionResult<Movie> GetById(int id)
        {
            var movie = _movies.FirstOrDefault(m => m.Id == id);
            if (movie is null)
            {
                return NotFound($"Movie with Id = {id} not found.");
            }

            return Ok(movie);
        }

        [HttpGet("by-title/{title}")]
        public ActionResult<Movie> GetByTitle(string title)
        {
            var movie = _movies.FirstOrDefault(m =>
                m.Title.ToLower().Equals(title.ToLower()));

            if (movie is null)
            {
                return NotFound($"Movie with title '{title}' not found.");
            }

            return Ok(movie);
        }

        [HttpGet("search")]
        public ActionResult<IEnumerable<Movie>> Search([FromQuery] string? genre, [FromQuery] double? minRating)
        {
            IEnumerable<Movie> query = _movies;

            if (!string.IsNullOrWhiteSpace(genre))
            {
                query = query.Where(m => m.Genre.ToLower().Equals(genre.ToLower()));
            }

            if (minRating > 0)
            {
                query = query.Where(m => m.Rating >= minRating.Value);
            }

            return Ok(query.ToList());
        }

        [HttpPost]
        public ActionResult<Movie> Create([FromBody] Movie newMovie)
        {
            if(_movies.Count > 0)
            {
                newMovie.Id = _movies.Max(m => m.Id) + 1;
            }
            else
            {
                newMovie.Id = 1;
            }
            _movies.Add(newMovie);

            return Ok(newMovie);
        }

        [HttpDelete("{id:int}")]
        public IActionResult Delete(int id)
        {
            var movie = _movies.FirstOrDefault(m => m.Id == id);
            if (movie is null)
            {
                return NotFound($"Movie with Id = {id} not found.");
            }

            _movies.Remove(movie);
            return NoContent();
        }
    }
}
