using LearningPlatformApi.Models;
using LearningPlatformApi.Service;
using Microsoft.AspNetCore.Mvc;

namespace LearningPlatformApi.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class CoursesController : ControllerBase
    {
        private readonly CourseService _courseService;

        public CoursesController(CourseService courseService)
        {
            _courseService = courseService;
        }

        [HttpGet]
        public async Task<ActionResult<List<Course>>> GetAll()
        {
            var courses = await _courseService.GetAllCoursesAsync();
            return Ok(courses);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<Course>> GetById(int id)
        {
            var course = await _courseService.GetCourseByIdAsync(id);
            if (course is null)
                return NotFound(new { message = $"Course with Id = {id} not found." });

            return Ok(course);
        }

        [HttpGet("search")]
        public async Task<ActionResult<List<Course>>> Search(
        [FromQuery] string? title,
        [FromQuery] string? category,
        [FromQuery] string? level,
        [FromQuery] double? maxPrice)
        {
            var results = await _courseService.SearchCoursesAsync(title, category, level, maxPrice);
            return Ok(results);
        }

        [HttpPost]
        public async Task<ActionResult<Course>> Create([FromBody] Course course)
        {
            try
            {
                var created = await _courseService.CreateCourseAsync(course);
                return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var deleted = await _courseService.DeleteCourseAsync(id);
            if (!deleted)
                return NotFound(new { message = $"Course with Id = {id} not found." });

            return NoContent();
        }
    }
}
