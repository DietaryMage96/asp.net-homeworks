using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using MyAPI.Models;
using System.Security.Cryptography.Xml;

namespace MyAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class GamesController : ControllerBase
    {
        public static List<Game> Games { get; set; } = new List<Game>()
        {
            new Game() {Id = 0, Title = "GTA V", Priority = 1, IsComplited = true},
            new Game() {Id = 1, Title = "GTA VI", Priority = 2, IsComplited = false},
            new Game() {Id = 2, Title = "Minecraft", Priority = 3, IsComplited = false}
        };

        [HttpGet]
        [ProducesResponseType(typeof(List<Game>), StatusCodes.Status200OK)]
        public ActionResult<List<Game>> GetGames()
        {
            return StatusCode(200, Games);
        }

        [HttpGet("{id:int}")]
        [ProducesResponseType(typeof(Game), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<Game> GetGamesForId(int id)
        {
            var game = Games.Find(x => x.Id == id);
            if (game == null)
            {
                return StatusCode(404);
            }
            return StatusCode(200, game);
        }

        [HttpGet("{title}")]
        [ProducesResponseType(typeof(Game), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<Game> GetGamesForTitle(string title)
        {
            var game = Games.Find(x => x.Title.ToLower().Equals(title.ToLower()));
            if (game == null)
            {
                return StatusCode(404);
            }
            return StatusCode(200, game);
        }

        [HttpGet("priority/{priority:int}")]
        [ProducesResponseType(typeof(Game), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<Game> GetGamesForTPriority(int priority)
        {
            var game = Games.Find(x => x.Priority == priority);
            if (game == null)
            {
                return StatusCode(404);
            }
            return StatusCode(200, game);
        }
        [HttpPost]
        [ProducesResponseType(typeof(List<Game>), StatusCodes.Status201Created)]
        public ActionResult<List<Game>> CreateGame(Game game)
        {
            Games.Add(game);
            return StatusCode(201, Games);
        }

        [HttpGet("count")]
        [ProducesResponseType(typeof(int), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<int> GetGamesCount()
        {
            if (Games != null && Games.Count != 0)
            {
                return StatusCode(200, Games.Count);
            }
            return StatusCode(404);
        }

        [HttpGet("{id:int:min(1)}/title")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<string> GetGameByTitle(int id)
        {
            if (Games != null && Games.Count != 0)
            {
                Game find = Games.Find(x => x.Id == id);
                if (find != null)
                {
                    return StatusCode(200, find.Title);
                }
            }
            return StatusCode(404);
        }

        [HttpGet("{id:int:min(1)}/isCompleted")]
        [ProducesResponseType(typeof(bool), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public ActionResult<bool> GetGameIsCompleted(int id)
        {
            if (Games != null && Games.Count != 0)
            {
                Game find = Games.Find(x => x.Id == id);
                if (find != null)
                {
                    return StatusCode(200, find.IsComplited);
                }
            }
            return StatusCode(404);
        }

        [HttpGet("top")]
        [ProducesResponseType(typeof(Game), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(string), StatusCodes.Status404NotFound)]
        public ActionResult<Game> GetGamesTop()
        {
            if (Games == null || Games.Count == 0)
            {
                return StatusCode(404, "List is empty");
            }
            List<Game> finds = Games.OrderBy(x => x.Priority).ThenBy(x => x.Id).ToList();
            Game find = finds.FirstOrDefault();
            if (find != null)
            {
                return StatusCode(200, find);
            }
            return StatusCode(404);
        }

        [HttpPut("{id:int}")]
        [ProducesResponseType(typeof(Game), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(string), StatusCodes.Status409Conflict)]
        public ActionResult<Game> UpdateName([FromRoute] int id, [FromBody] string newTitle)
        {
            var game = Games.FirstOrDefault(x => x.Id == id);
            if (game == null)
            {
                return StatusCode(404);
            }
            bool titleExists = Games.Any(x => x.Id != id && x.Title.ToLower().Equals(newTitle.ToLower()));
            if (titleExists)
            {
                return StatusCode(409, $"A game with the title '{newTitle}' already exists.");
            }
            game.Title = newTitle;
            return StatusCode(200, game);
        }

        [HttpPost("{id:int}/complete")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public IActionResult CompleteGame([FromRoute] int id)
        {
            var game = Games.FirstOrDefault(x => x.Id == id);
            if (game == null)
            {
                return StatusCode(404);
            }
            if (game.IsComplited)
            {
                return StatusCode(409);
            }
            game.IsComplited = true;
            return StatusCode(204);
        }

        [HttpDelete("{id:int}")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(typeof(string), StatusCodes.Status409Conflict)]
        public ActionResult<string> DeleteGame([FromRoute] int id)
        {
            var game = Games.FirstOrDefault(x => x.Id == id);
            if (game == null)
            {
                return StatusCode(404);
            }
            if (game.Priority == 5 && !game.IsComplited)
            {
                return StatusCode(409, "Deleting is not allowed: The game has priority 5 and is not completed.");
            }
            Games.Remove(game);
            return StatusCode(200, "Success");
        }

        [HttpDelete("completed")]
        [ProducesResponseType(typeof(string), StatusCodes.Status200OK)]
        public ActionResult<string> DeleteCompletedGames()
        {
            int deletedCount = Games.RemoveAll(g => g.IsComplited);
            return StatusCode(200, $"Success, {deletedCount} deleted");
        }
    }
}
