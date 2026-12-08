using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SocialHub.Context;
using SocialHub.Models;

namespace SocialHub.Controllers
{
    public class PostsController : Controller
    {
        private readonly AppDbContext _context;
        public PostsController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index(string? author)
        {
            var query = _context.Posts.AsQueryable();

            if (!string.IsNullOrWhiteSpace(author))
            {
                query = query.Where(p => p.Author.Contains(author));
            }

            ViewBag.SearchAuthor = author;
            var posts = await query.OrderByDescending(p => p.CreatedAt).ToListAsync();
            return View(posts);
        }

        public async Task<IActionResult> Details(int id)
        {
            var post = await _context.Posts
                .Include(p => p.Comments)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (post == null)
                return NotFound();

            return View(post);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(Post post)
        {
            if (!string.IsNullOrEmpty(AccountController.CurrentUser))
            {
                post.Author = AccountController.CurrentUser;
            }

            post.CreatedAt = DateTime.Now;
            _context.Posts.Add(post);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var post = await _context.Posts.FindAsync(id);
            if (post == null)
                return NotFound();

            return View(post);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(int id, Post updatedPost)
        {
            if (id != updatedPost.Id)
                return BadRequest();

            var existingPost = await _context.Posts.FindAsync(id);
            if (existingPost == null)
                return NotFound();

            existingPost.Author = updatedPost.Author;
            existingPost.Title = updatedPost.Title;
            existingPost.Text = updatedPost.Text;

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id = existingPost.Id });
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var post = await _context.Posts.FindAsync(id);
            if (post != null)
            {
                _context.Posts.Remove(post);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> AddComment(int postId, string? author, string text)
        {
            var commentAuthor = !string.IsNullOrEmpty(AccountController.CurrentUser)
                ? AccountController.CurrentUser
                : author;

            if (!string.IsNullOrWhiteSpace(commentAuthor) && !string.IsNullOrWhiteSpace(text))
            {
                var comment = new Comment
                {
                    PostId = postId,
                    Author = commentAuthor,
                    Text = text,
                    CreatedAt = DateTime.Now
                };

                _context.Comments.Add(comment);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Details), new { id = postId });
        }

        [HttpPost]
        public async Task<IActionResult> DeleteComment(int id)
        {
            var comment = await _context.Comments.FindAsync(id);
            if (comment == null)
                return NotFound();

            int postId = comment.PostId;
            _context.Comments.Remove(comment);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Details), new { id = postId });
        }
    }
}
