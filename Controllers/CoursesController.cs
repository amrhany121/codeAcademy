using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using projectwdt.Models;
using Microsoft.AspNetCore.Hosting; // مكتبة مهمة للتعامل مع الفولدرات
using System.IO; // مكتبة مهمة للتعامل مع الملفات

namespace projectwdt.Controllers
{
    [Authorize]
    public class CoursesController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment; // تعريف بيئة العمل

        // تعديل الـ Constructor لعمل حقن لـ IWebHostEnvironment
        public CoursesController(AppDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        // ===================== PUBLIC (متاح للجميع) =====================

        [AllowAnonymous]
        // GET: Courses
        public async Task<IActionResult> Index()
        {
            var allCourses = _context.Courses.Include(c => c.Category).Include(c => c.Instructor);

            if (User.IsInRole("Admin"))
            {
                return View(await allCourses.ToListAsync());
            }

            if (User.IsInRole("Instructor"))
            {
                // بنفلتر بالاسم اللي مسجل دخول بيه حالياً
                var currentUserName = User.Identity.Name;
                return View(await allCourses.Where(c => c.Instructor.Name == currentUserName).ToListAsync());
            }

            return View(await allCourses.ToListAsync());
        }

        
        [AllowAnonymous]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            var course = await _context.Courses
                .Include(c => c.Category)
                .Include(c => c.Instructor)
                .Include(c => c.Lessons)
                .Include(c => c.Reviews)
                .FirstOrDefaultAsync(m => m.CourseId == id);

            if (course == null) return NotFound();

            bool isEnrolled = false;
            bool isPaid = false;

            if (User.Identity.IsAuthenticated)
            {
                var currentUserName = User.Identity.Name;
                var user = await _context.Users.FirstOrDefaultAsync(u => u.Name == currentUserName || u.Email == currentUserName);

                if (user != null)
                {
                    // 1. هل اليوزر مسجل؟
                    var enrollment = await _context.Enrollments
                        .FirstOrDefaultAsync(e => e.CourseId == id && e.UserId == user.UserId);

                    isEnrolled = enrollment != null;

                    // 2. هل اليوزر دفع فعلاً؟ (نعتمد فقط على خانة IsPaid في جدول Enrollment)
                    // دي الضمان الوحيد إن الكورس يظهر في "كورساتي" وفي الـ "Details" بشكل صحيح
                    isPaid = enrollment != null && enrollment.IsPaid == true;

                    ViewBag.InWishlist = await _context.Wishlists.AnyAsync(w => w.CourseId == id && w.UserId == user.UserId);
                }
            }

            // إرسال البيانات للملف
            ViewBag.IsEnrolled = isEnrolled;
            ViewBag.IsPaid = isPaid;

            ViewBag.LessonsCount = course.Lessons?.Count() ?? 0;
            ViewBag.StudentsCount = await _context.Enrollments.CountAsync(e => e.CourseId == id);
            ViewBag.AverageRating = course.Reviews.Any() ? course.Reviews.Average(r => r.Rating).ToString("0.0") : "لا يوجد";

            return View(course);
        }

        // ===================== STUDENT (خاص بالطالب فقط) =====================

        [Authorize(Roles = "Student")]
        public async Task<IActionResult> MyProgress()
        {
            var userId = GetUserId();
            if (userId == null) return RedirectToAction("Login", "Users");

            var progress = await _context.Enrollments
                .Include(e => e.Course)
                .Where(e => e.UserId == userId)
                .ToListAsync();

            return View(progress);
        }        

        // ===================== ADMIN / INSTRUCTOR (إدارة المحتوى) =====================

        [Authorize(Roles = "Admin,Instructor")]
        public IActionResult Create()
        {
            ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "CategoryName");
            ViewData["InstructorId"] = new SelectList(_context.Users.Where(u => u.Role == "Instructor"), "UserId", "Name");
            return View();
        }

        public async Task<IActionResult> MyCourses()
        {
            var userName = User.Identity.Name;
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Name == userName || u.Email == userName);

            if (user == null) return RedirectToAction("Login", "Users");

            // التعديل هنا: زودنا شرط && e.IsPaid
            var myCourses = await _context.Enrollments
                .Where(e => e.UserId == user.UserId && e.IsPaid == true)
                .Include(e => e.Course)
                .Select(e => e.Course)
                .ToListAsync();

            return View(myCourses);
        }
        [HttpPost]
        [Authorize(Roles = "Admin,Instructor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Course course)
        {
            if (ModelState.IsValid)
            {
                // ✅ الجزء الخاص برفع الصورة
                if (course.ImageFile != null)
                {
                    string wwwRootPath = _webHostEnvironment.WebRootPath;
                    string fileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(course.ImageFile.FileName);
                    string path = Path.Combine(wwwRootPath + "/images/", fileName);

                    using (var fileStream = new FileStream(path, FileMode.Create))
                    {
                        await course.ImageFile.CopyToAsync(fileStream);
                    }

                    // حفظ اسم الصورة في قاعدة البيانات
                    course.ImageUrl = fileName;
                }

                _context.Add(course);
                await _context.SaveChangesAsync();
                TempData["Success"] = "✅ تم إضافة الكورس بنجاح";
                return RedirectToAction(nameof(Index));
            }

            ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "CategoryName", course.CategoryId);
            ViewData["InstructorId"] = new SelectList(_context.Users.Where(u => u.Role == "Instructor"), "UserId", "Name", course.InstructorId);
            return View(course);
        }

        [Authorize(Roles = "Admin,Instructor")]
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var course = await _context.Courses.FindAsync(id);
            if (course == null) return NotFound();
            ViewData["CategoryId"] = new SelectList(_context.Categories, "CategoryId", "CategoryName", course.CategoryId);
            ViewData["InstructorId"] = new SelectList(_context.Users.Where(u => u.Role == "Instructor"), "UserId", "Name", course.InstructorId);
            return View(course);
        }

        [HttpPost]
        [Authorize(Roles = "Admin,Instructor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Course course)
        {
            if (id != course.CourseId) return NotFound();

            if (ModelState.IsValid)
            {
                try
                {
                    // ✅ لو المدرس رفع صورة جديدة في التعديل
                    if (course.ImageFile != null)
                    {
                        string fileName = Guid.NewGuid().ToString() + "_" + Path.GetFileName(course.ImageFile.FileName);
                        string path = Path.Combine(_webHostEnvironment.WebRootPath + "/images/", fileName);
                        using (var fileStream = new FileStream(path, FileMode.Create))
                        {
                            await course.ImageFile.CopyToAsync(fileStream);
                        }
                        course.ImageUrl = fileName;
                    }

                    _context.Update(course);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "✅ تم التعديل بنجاح";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!CourseExists(course.CourseId)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }
            return View(course);
        }

        // ... ميثودز الحذف (بدون تغيير) ...
        [Authorize(Roles = "Admin,Instructor")] public async Task<IActionResult> Delete(int? id) { var course = await _context.Courses.Include(c => c.Category).Include(c => c.Instructor).FirstOrDefaultAsync(c => c.CourseId == id); return View(course); }
        [HttpPost, ActionName("Delete")][Authorize(Roles = "Admin,Instructor")][ValidateAntiForgeryToken] public async Task<IActionResult> DeleteConfirmed(int id) { var course = await _context.Courses.FindAsync(id); if (course != null) { _context.Remove(course); await _context.SaveChangesAsync(); } return RedirectToAction(nameof(Index)); }

        // ===================== HELPERS =====================

        private int? GetUserId()
        {
            var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("UserId");
            return userIdClaim != null ? int.Parse(userIdClaim.Value) : null;
        }

        private bool CourseExists(int id) => _context.Courses.Any(e => e.CourseId == id);
    }

}
