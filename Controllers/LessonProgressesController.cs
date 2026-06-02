using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using projectwdt.Models;

namespace projectwdt.Controllers
{
    public class LessonProgressesController : Controller
    {
        private readonly AppDbContext _context;

        public LessonProgressesController(AppDbContext context)
        {
            _context = context;
        }

        // GET: LessonProgresses
        public async Task<IActionResult> Index()
        {
            var appDbContext = _context.LessonProgresses.Include(l => l.Lesson).Include(l => l.User);
            return View(await appDbContext.ToListAsync());
        }

        // GET: LessonProgresses/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var lessonProgress = await _context.LessonProgresses
                .Include(l => l.Lesson)
                .Include(l => l.User)
                .FirstOrDefaultAsync(m => m.ProgressId == id);
            if (lessonProgress == null)
            {
                return NotFound();
            }

            return View(lessonProgress);
        }

        // GET: LessonProgresses/Create
        public IActionResult Create()
        {
            ViewData["LessonId"] = new SelectList(_context.Lessons, "LessonId", "Title");
            ViewData["UserId"] = new SelectList(_context.Users, "UserId", "Email");
            return View();
        }

        // POST: LessonProgresses/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("ProgressId,UserId,LessonId,ProgressPercentage,IsCompleted,LastWatchedAt,CompletedAt")] LessonProgress lessonProgress)
        {
            if (ModelState.IsValid)
            {
                _context.Add(lessonProgress);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["LessonId"] = new SelectList(_context.Lessons, "LessonId", "Title", lessonProgress.LessonId);
            ViewData["UserId"] = new SelectList(_context.Users, "UserId", "Email", lessonProgress.UserId);
            return View(lessonProgress);
        }

        // GET: LessonProgresses/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var lessonProgress = await _context.LessonProgresses.FindAsync(id);
            if (lessonProgress == null)
            {
                return NotFound();
            }
            ViewData["LessonId"] = new SelectList(_context.Lessons, "LessonId", "Title", lessonProgress.LessonId);
            ViewData["UserId"] = new SelectList(_context.Users, "UserId", "Email", lessonProgress.UserId);
            return View(lessonProgress);
        }

        // POST: LessonProgresses/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("ProgressId,UserId,LessonId,ProgressPercentage,IsCompleted,LastWatchedAt,CompletedAt")] LessonProgress lessonProgress)
        {
            if (id != lessonProgress.ProgressId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(lessonProgress);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!LessonProgressExists(lessonProgress.ProgressId))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                return RedirectToAction(nameof(Index));
            }
            ViewData["LessonId"] = new SelectList(_context.Lessons, "LessonId", "Title", lessonProgress.LessonId);
            ViewData["UserId"] = new SelectList(_context.Users, "UserId", "Email", lessonProgress.UserId);
            return View(lessonProgress);
        }

        // GET: LessonProgresses/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var lessonProgress = await _context.LessonProgresses
                .Include(l => l.Lesson)
                .Include(l => l.User)
                .FirstOrDefaultAsync(m => m.ProgressId == id);
            if (lessonProgress == null)
            {
                return NotFound();
            }

            return View(lessonProgress);
        }

        // POST: LessonProgresses/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var lessonProgress = await _context.LessonProgresses.FindAsync(id);
            if (lessonProgress != null)
            {
                _context.LessonProgresses.Remove(lessonProgress);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool LessonProgressExists(int id)
        {
            return _context.LessonProgresses.Any(e => e.ProgressId == id);
        }
    }
}
