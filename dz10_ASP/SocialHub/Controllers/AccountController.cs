using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SocialHub.Context;
using SocialHub.Models;

namespace SocialHub.Controllers
{
    public class AccountController : Controller
    {
        private readonly AppDbContext _context;
        public static string? CurrentUser;

        public AccountController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public IActionResult Register() => View();

        [HttpPost]
        public async Task<IActionResult> Register(User user)
        {
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            CurrentUser = user.Username;
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Login() => View();

        [HttpPost]
        public async Task<IActionResult> Login(string username, string password)
        {
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Username == username && u.Password == password);

            if (user != null)
            {
                CurrentUser = user.Username;
                return RedirectToAction("Index", "Home");
            }

            ViewBag.Error = "Невірний логін або пароль";
            return View();
        }

        public IActionResult Logout()
        {
            CurrentUser = null;
            return RedirectToAction("Index", "Home");
        }
    }
}
