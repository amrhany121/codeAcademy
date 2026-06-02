using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using projectwdt.Models;
using System.Security.Claims;

namespace projectwdt.Controllers
{
    [Authorize] // كل الـ Actions محتاجة تسجيل دخول
    public class EnrollmentsController : Controller
    {
        private readonly Models.AppDbContext _context;

        public EnrollmentsController(Models.AppDbContext context)
        {
            _context = context;
        }

        // GET: Enrollments/MyEnrollments (عرض الكورسات اللي اشترك فيها الطالب)
        [Authorize(Roles = "Student")]
        public async Task<IActionResult> MyEnrollments()
        {
            var userEmail = User.FindFirstValue(ClaimTypes.Email);
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);

            if (user == null) return RedirectToAction("Login", "Users");

            // جلب الكورسات اللي اشترك فيها الطالب مع تفاصيل الكورس
            var enrollments = await _context.Enrollments
                .Include(e => e.Course)
                    .ThenInclude(c => c.Instructor)
                .Include(e => e.Course)
                    .ThenInclude(c => c.Category)
                .Where(e => e.UserId == user.UserId)
                .OrderByDescending(e => e.EnrolledAt)
                .ToListAsync();

            return View(enrollments);
        }

        // GET: Enrollments/CourseStudents/5 (عرض الطلاب المسجلين في كورس معين - للمدرس والأدمن)
        [Authorize(Roles = "Admin,Instructor")]
        public async Task<IActionResult> CourseStudents(int courseId)
        {
            var course = await _context.Courses
                .Include(c => c.Instructor)
                .FirstOrDefaultAsync(c => c.CourseId == courseId);

            if (course == null) return NotFound();

            // التحقق من أن المدرس هو صاحب الكورس (إذا كان Instructor مش Admin)
            if (User.IsInRole("Instructor"))
            {
                var userEmail = User.FindFirstValue(ClaimTypes.Email);
                var instructor = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);

                if (course.InstructorId != instructor?.UserId)
                {
                    return Forbid(); // المدرس يشوف بس طلاب كورساته
                }
            }

            var students = await _context.Enrollments
                .Include(e => e.User)
                .Where(e => e.CourseId == courseId)
                .OrderByDescending(e => e.EnrolledAt)
                .ToListAsync();

            ViewBag.CourseTitle = course.Title;
            ViewBag.CourseId = courseId;
            return View(students);
        }

        // POST: Enrollments/EnrollNow (الاشتراك في كورس)
        [HttpPost]
        [Authorize(Roles = "Student")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EnrollNow(int courseId)
        {
            var userEmail = User.FindFirstValue(ClaimTypes.Email);
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);
            if (user == null) return RedirectToAction("Login", "Users");

            var course = await _context.Courses.FindAsync(courseId);
            if (course == null) return NotFound();

            // 1. شيك لو مشترك قبل كدة
            var enrollment = await _context.Enrollments
                .FirstOrDefaultAsync(e => e.CourseId == courseId && e.UserId == user.UserId);

            if (enrollment == null)
            {
                enrollment = new Enrollment
                {
                    CourseId = courseId,
                    UserId = user.UserId,
                    EnrolledAt = DateTime.Now,
                    IsPaid = (course.Price == 0) // لو مجاني فعل فوراً
                };
                _context.Enrollments.Add(enrollment);
                await _context.SaveChangesAsync();
            }

            // 2. لو مش مدفوع (بفلوس) ارميه على الـ Checkout بتاع الـ Orders
            if (!enrollment.IsPaid)
            {
                // ✅ التعديل الصح هنا: يروح لـ Checkout عشان يعمل Order
                return RedirectToAction("Checkout", "Orders", new { courseId = courseId });
            }

            return RedirectToAction("MyEnrollments");
        }
        // POST: Enrollments/Unenroll (إلغاء الاشتراك من كورس)
        [HttpPost]
        [Authorize(Roles = "Student")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Unenroll(int enrollmentId)
        {
            var userEmail = User.FindFirstValue(ClaimTypes.Email);
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);

            if (user == null) return RedirectToAction("Login", "Users");

            var enrollment = await _context.Enrollments
                .FirstOrDefaultAsync(e => e.EnrollmentId == enrollmentId && e.UserId == user.UserId);

            if (enrollment == null) return NotFound();

            _context.Enrollments.Remove(enrollment);
            await _context.SaveChangesAsync();

            TempData["Success"] = "تم إلغاء الاشتراك من الكورس بنجاح!";
            return RedirectToAction("MyEnrollments");
        }

        // POST: Enrollments/MarkAsPaid (تأكيد دفع طالب - للمدرس والأدمن)
        [HttpPost]
        [Authorize(Roles = "Admin,Instructor")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MarkAsPaid(int enrollmentId)
        {
            var enrollment = await _context.Enrollments
                .Include(e => e.Course)
                .FirstOrDefaultAsync(e => e.EnrollmentId == enrollmentId);

            if (enrollment == null) return NotFound();

            // التحقق من أن المدرس هو صاحب الكورس
            if (User.IsInRole("Instructor"))
            {
                var userEmail = User.FindFirstValue(ClaimTypes.Email);
                var instructor = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);

                if (enrollment.Course.InstructorId != instructor?.UserId)
                {
                    return Forbid();
                }
            }

            enrollment.IsPaid = true;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"تم تأكيد دفع الطالب {enrollment.User?.Name} بنجاح!";
            return RedirectToAction("CourseStudents", new { courseId = enrollment.CourseId });
        }

        // GET: Enrollments/CheckEnrollment (API للتحقق من اشتراك الطالب)
        [HttpGet]
        public async Task<JsonResult> CheckEnrollment(int courseId)
        {
            if (!User.Identity.IsAuthenticated)
            {
                return Json(new { isEnrolled = false, isPaid = false });
            }

            var userEmail = User.FindFirstValue(ClaimTypes.Email);
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);

            if (user == null)
            {
                return Json(new { isEnrolled = false, isPaid = false });
            }

            var enrollment = await _context.Enrollments
                .FirstOrDefaultAsync(e => e.CourseId == courseId && e.UserId == user.UserId);

            return Json(new
            {
                isEnrolled = enrollment != null,
                isPaid = enrollment?.IsPaid ?? false
            });
        }

        // GET: Enrollments/Admin/AllEnrollments (عرض كل الاشتراكات - للأدمن فقط)
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> AllEnrollments()
        {
            var allEnrollments = await _context.Enrollments
                .Include(e => e.Course)
                .Include(e => e.User)
                .OrderByDescending(e => e.EnrolledAt)
                .ToListAsync();

            return View(allEnrollments);
        }

        // GET: Enrollments/Stats (إحصائيات - للأدمن والمدرس)
        [Authorize(Roles = "Admin,Instructor")]
        public async Task<IActionResult> Stats()
        {
            if (User.IsInRole("Admin"))
            {
                // إحصائيات عامة للأدمن
                ViewBag.TotalEnrollments = await _context.Enrollments.CountAsync();
                ViewBag.TotalPaidEnrollments = await _context.Enrollments.CountAsync(e => e.IsPaid);
                ViewBag.TotalRevenue = await _context.Enrollments
                    .Where(e => e.IsPaid)
                    .SumAsync(e => e.Course.Price);
                ViewBag.TopCourses = await _context.Enrollments
                    .GroupBy(e => e.Course.Title)
                    .Select(g => new { Course = g.Key, Count = g.Count() })
                    .OrderByDescending(g => g.Count)
                    .Take(5)
                    .ToListAsync();
            }
            else // Instructor
            {
                var userEmail = User.FindFirstValue(ClaimTypes.Email);
                var instructor = await _context.Users.FirstOrDefaultAsync(u => u.Email == userEmail);

                // إحصائيات لكورسات المدرس فقط
                ViewBag.TotalEnrollments = await _context.Enrollments
                    .CountAsync(e => e.Course.InstructorId == instructor.UserId);
                ViewBag.TotalPaidEnrollments = await _context.Enrollments
                    .CountAsync(e => e.Course.InstructorId == instructor.UserId && e.IsPaid);
                ViewBag.TotalRevenue = await _context.Enrollments
                    .Where(e => e.Course.InstructorId == instructor.UserId && e.IsPaid)
                    .SumAsync(e => e.Course.Price);
            }

            return View();
        }
    }
}