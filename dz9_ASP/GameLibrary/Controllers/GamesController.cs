using GameLibrary.Models;
using Microsoft.AspNetCore.Mvc;

namespace GameLibrary.Controllers
{
    public class GamesController : Controller
    {
        private static readonly List<Game> _games = new()
        {
            new Game { Id = 1, Title = "The Witcher 3: Wild Hunt", Genre = "RPG", Rating = 9.8, IsCompleted = true },
            new Game { Id = 2, Title = "Cyberpunk 2077", Genre = "Action RPG", Rating = 8.9, IsCompleted = true },
            new Game { Id = 3, Title = "Red Dead Redemption 2", Genre = "Action-Adventure", Rating = 9.7, IsCompleted = false }
        };
        private static string? _message;

        public IActionResult Index()
        {
            ViewBag.Message = _message;
            _message = null;
            ViewBag.IsCompletedPage = false;

            return View(_games);
        }

        public IActionResult Completed()
        {
            var completedGames = _games.Where(g => g.IsCompleted).ToList();
            ViewBag.IsCompletedPage = true;

            return View("Index", completedGames);
        }

        public IActionResult Details(int id)
        {
            var game = _games.FirstOrDefault(g => g.Id == id);
            return View(game);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Create(Game game)
        {
            int nextId = 1;
            if (_games.Count > 0)
            {
                nextId = _games.Max(g => g.Id) + 1;
            }

            game.Id = nextId;
            _games.Add(game);

            _message = $"Гру «{game.Title}» успішно додано!";

            return RedirectToAction("Index");            
        }

        [HttpPost]
        public IActionResult Delete(int id)
        {
            var game = _games.FirstOrDefault(g => g.Id == id);
            if (game != null)
            {
                _games.Remove(game);
                _message = $"Гру «{game.Title}» видалено зі списку.";
            }

            return RedirectToAction("Index");
        }
    }
}
