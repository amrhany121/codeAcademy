using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using projectwdt.Models;

namespace projectwdt.Controllers
{
    [Authorize]
    public class WishlistController : Controller
    {
        private readonly AppDbContext _context;

        public WishlistController(AppDbContext context)
        {
            _context = context;
        }

        // ===================== ADMIN / CRUD =====================

        // GET: Wishlists
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> Index()
        {
            var userIdString = User.FindFirst("UserId")?.Value;
            int userId = int.Parse(userIdString);

            var userWishlist = await _context.Wishlists
                .Include(w => w.Course)
                .Where(w => w.UserId == userId)
                .ToListAsync();

            return View(userWishlist);
        }

        // GET: Wishlists/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var wishlist = await _context.Wishlists
                .Include(w => w.Course)
                .Include(w => w.User)
                .FirstOrDefaultAsync(m => m.WishlistId == id);

            if (wishlist == null) return NotFound();

            return View(wishlist);
        }

        // GET: Wishlists/Create
        public IActionResult Create()
        {
            ViewData["CourseId"] = new SelectList(_context.Courses, "CourseId", "Title");
            ViewData["UserId"] = new SelectList(_context.Users, "UserId", "Email");
            return View();
        }

        // POST: Wishlists/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("WishlistId,UserId,CourseId,AddedAt")] Wishlist wishlist)
        {
            if (ModelState.IsValid)
            {
                _context.Add(wishlist);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewData["CourseId"] = new SelectList(_context.Courses, "CourseId", "Title", wishlist.CourseId);
            ViewData["UserId"] = new SelectList(_context.Users, "UserId", "Email", wishlist.UserId);

            return View(wishlist);
        }

        // GET: Wishlists/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var wishlist = await _context.Wishlists.FindAsync(id);
            if (wishlist == null) return NotFound();

            ViewData["CourseId"] = new SelectList(_context.Courses, "CourseId", "Title", wishlist.CourseId);
            ViewData["UserId"] = new SelectList(_context.Users, "UserId", "Email", wishlist.UserId);

            return View(wishlist);
        }

        // POST: Wishlists/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("WishlistId,UserId,CourseId,AddedAt")] Wishlist wishlist)
        {
            if (id != wishlist.WishlistId) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(wishlist);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!WishlistExists(wishlist.WishlistId))
                        return NotFound();
                    else
                        throw;
                }

                return RedirectToAction(nameof(Index));
            }

            ViewData["CourseId"] = new SelectList(_context.Courses, "CourseId", "Title", wishlist.CourseId);
            ViewData["UserId"] = new SelectList(_context.Users, "UserId", "Email", wishlist.UserId);

            return View(wishlist);
        }

        // GET: Wishlists/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();

            var wishlist = await _context.Wishlists
                .Include(w => w.Course)
                .Include(w => w.User)
                .FirstOrDefaultAsync(m => m.WishlistId == id);

            if (wishlist == null) return NotFound();

            return View(wishlist);
        }

        // POST: Wishlists/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var wishlist = await _context.Wishlists.FindAsync(id);

            if (wishlist != null)
                _context.Wishlists.Remove(wishlist);

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        private bool WishlistExists(int id)
        {
            return _context.Wishlists.Any(e => e.WishlistId == id);
        }

        // ===================== STUDENT FEATURE =====================

        [Authorize(Roles = "Student")]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AddToWishlist(int courseId)
        {
            var userIdString = User.FindFirst("UserId")?.Value;

            if (userIdString == null)
                return RedirectToAction("Login", "Users");

            int userId = int.Parse(userIdString);

            var exists = await _context.Wishlists
                .AnyAsync(w => w.UserId == userId && w.CourseId == courseId);

            if (!exists)
            {
                var wishlist = new Wishlist
                {
                    UserId = userId,
                    CourseId = courseId,
                    AddedAt = DateTime.Now
                };

                _context.Wishlists.Add(wishlist);
                await _context.SaveChangesAsync();

                TempData["Success"] = "✅ تم إضافة الكورس للمفضلة";
            }
            else
            {
                TempData["Error"] = "⚠️ الكورس موجود بالفعل في المفضلة";
            }

            return RedirectToAction("Details", "Courses", new { id = courseId });
        }

    }
}