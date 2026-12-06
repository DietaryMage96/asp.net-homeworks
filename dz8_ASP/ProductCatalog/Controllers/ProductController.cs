using Microsoft.AspNetCore.Mvc;
using ProductCatalog.Models;

namespace ProductCatalog.Controllers
{
    public class ProductController : Controller
    {
        private static readonly List<Product> _products = new()
        {
            new Product { Id = 1, Name = "Ноутбук ASUS", Price = 32000 },
            new Product { Id = 2, Name = "Мишка Logitech", Price = 1200 },
            new Product { Id = 3, Name = "Клавіатура механічна", Price = 2800 }
        };

        private static string? _message;

        public IActionResult Index()
        {
            ViewBag.Message = _message;
            _message = null;

            return View(_products);
        }

        public IActionResult Details(int id)
        {
            var product = _products.FirstOrDefault(p => p.Id == id);
            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        public IActionResult Search(string? name)
        {
            ViewBag.SearchQuery = name;

            if (string.IsNullOrWhiteSpace(name))
            {
                return View("Index", _products);
            }

            var filtered = _products
                .Where(p => p.Name.ToLower().Contains(name.ToLower()))
                .ToList();

            return View("Index", filtered);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View();
        }

        [HttpPost]
        public IActionResult Create(Product product)
        {
            int nextId = 1;
            if (_products.Count > 0)
            {
                nextId = _products.Max(p => p.Id) + 1;
            }

            product.Id = nextId;
            _products.Add(product);

            _message = $"Товар «{product.Name}» успішно додано!";

            return RedirectToAction("Index");
        }
    }
}
