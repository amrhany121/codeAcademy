using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using projectwdt.Models;

namespace projectwdt.Controllers
{
    public class LessonsController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public LessonsController(AppDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        // GET: Lessons
        public async Task<IActionResult> Index()
        {
            var allLessons = _context.Lessons.Include(l => l.Course).ThenInclude(c => c.Instructor);

            if (User.IsInRole("Admin"))
            {
                return View(await allLessons.ToListAsync());
            }

            if (User.IsInRole("Instructor"))
            {
                var currentUserName = User.Identity.Name;
                return View(await allLessons.Where(l => l.Course.Instructor.Name == currentUserName).ToListAsync());
            }

            return View(await allLessons.ToListAsync());
        }

        // 1. ميثود الـ GET لفتح صفحة إضافة درس (دي اللي كانت ناقصة وعاملة Error 405)
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var currentUserName = User.Identity.Name;

            // بنجيب اليوزر بناءً على الاسم اللي متسجل في السيستم
            var user = await _context.Users
                .FirstOrDefaultAsync(u => u.Name == currentUserName || u.Email == currentUserName);

            if (user == null) return NotFound();

            if (User.IsInRole("Admin"))
            {
                ViewData["CourseId"] = new SelectList(_context.Courses, "CourseId", "Title");
            }
            else
            {
                // تأكد إن جدول Courses فيه عمود اسمه UserId رابط بالمدرس
                var teacherCourses = _context.Courses
                    .Where(c => c.InstructorId == user.UserId)
                    .ToList();

                ViewData["CourseId"] = new SelectList(teacherCourses, "CourseId", "Title");
            }

            return View();
        }

        // 2. ميثود الـ POST لحفظ الدرس ورفع الفيديو
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Lesson lesson, IFormFile videoFile)
        {
            if (videoFile != null && videoFile.Length > 0)
            {
                var allowedExtensions = new[] { ".mp4", ".mov", ".avi", ".mkv", ".webm" };
                var fileExtension = Path.GetExtension(videoFile.FileName).ToLowerInvariant();

                if (!allowedExtensions.Contains(fileExtension))
                {
                    ModelState.AddModelError("videoFile", "❌ يرجى رفع ملف فيديو بصيغة صالحة");
                }
                else
                {
                    string fileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(videoFile.FileName);
                    // تأكد إن الفولدر ده موجود يدوي في wwwroot/uploads/videos
                    string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "videos");

                    if (!Directory.Exists(uploadsFolder)) Directory.CreateDirectory(uploadsFolder);

                    string filePath = Path.Combine(uploadsFolder, fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await videoFile.CopyToAsync(stream);
                    }
                    // حفظ المسار في الداتابيز
                    lesson.VideoUrl = "/uploads/videos/" + fileName;
                }
            }

            if (ModelState.IsValid)
            {
                _context.Add(lesson);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }

            ViewData["CourseId"] = new SelectList(_context.Courses, "CourseId", "Title", lesson.CourseId);
            return View(lesson);
        }

        // GET: Lessons/Watch
        [Authorize]
        public async Task<IActionResult> Watch(int courseId, int? lessonId)
        {
            var userIdString = User.FindFirst("UserId")?.Value;
            if (userIdString == null) return RedirectToAction("Login", "Users");
            int userId = int.Parse(userIdString);

            var isEnrolled = await _context.Enrollments
                .AnyAsync(e => e.CourseId == courseId && e.UserId == userId);

            if (!isEnrolled)
            {
                TempData["Error"] = "⚠️ يجب التسجيل في الكورس أولاً لمشاهدة الدروس";
                return RedirectToAction("Details", "Courses", new { id = courseId });
            }

            var lessons = await _context.Lessons
                .Where(l => l.CourseId == courseId)
                .OrderBy(l => l.Order)
                .ToListAsync();

            if (lessons == null || lessons.Count == 0)
            {
                TempData["Error"] = "❌ لا توجد دروس في هذا الكورس بعد";
                return RedirectToAction("Details", "Courses", new { id = courseId });
            }

            Lesson currentLesson = lessonId == null ? lessons.FirstOrDefault() : lessons.FirstOrDefault(l => l.LessonId == lessonId);

            if (currentLesson == null) return NotFound();

            ViewBag.AllLessons = lessons;
            ViewBag.CourseId = courseId;

            var progress = await _context.LessonProgresses
                .FirstOrDefaultAsync(lp => lp.UserId == userId && lp.LessonId == currentLesson.LessonId);
            ViewBag.ProgressPercentage = progress?.ProgressPercentage ?? 0;

            return View(currentLesson);
        }
        // GET: Lessons/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var lesson = await _context.Lessons.FindAsync(id);
            if (lesson == null)
            {
                return NotFound();
            }
            // ... باقي الكود وتجهيز ViewBag
            return View(lesson);
        }

        // ميثود الحذف السريع لو احتاجتها
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null) return NotFound();
            var lesson = await _context.Lessons.FindAsync(id);
            if (lesson != null)
            {
                _context.Lessons.Remove(lesson);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private bool LessonExists(int id)
        {
            return _context.Lessons.Any(e => e.LessonId == id);
        }
    }

}