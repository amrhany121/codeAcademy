using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using projectwdt.Models;
using System.Diagnostics;
using System.Linq;
using System.Threading.Tasks; // لازم عشان الـ Async

public class HomeController : Controller
{
    private readonly projectwdt.Models.AppDbContext _context;

    public HomeController(projectwdt.Models.AppDbContext context)
    {
        _context = context;
    }

    // حولنا الميثود لـ async عشان الأداء يكون أسرع وأفضل
    public async Task<IActionResult> Index()
    {
        // 1. حساب الأرقام (للإحصائيات)
        ViewBag.CoursesCount = _context.Courses.Count();
        ViewBag.UsersCount = _context.Users.Count();
        ViewBag.CategoriesCount = _context.Categories.Count();
        ViewBag.LessonsCount = _context.Lessons.Count();

        // 2. سحب قائمة الكورسات مع بيانات القسم والمدرس لعرضها للطالب
        var courses = await _context.Courses
            .Include(c => c.Category)   // جلب اسم القسم
            .Include(c => c.Instructor) // جلب اسم المدرس
            .ToListAsync();

        // نبعت قائمة الكورسات للـ View
        return View(courses);
    }
    public IActionResult About()
    {
        return View();
    }

    public IActionResult Contact()
    {
        return View();
    }
    public IActionResult Privacy()
    {
        return View();
    }
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}