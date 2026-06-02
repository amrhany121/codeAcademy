using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;
using projectwdt.Models;
using Microsoft.AspNetCore.Authentication.Google;

namespace projectwdt.Controllers
{
    [Authorize(Roles = "Admin")]
    public class UsersController : Controller
    {
        private readonly AppDbContext _context;

        public UsersController(AppDbContext context)
        {
            _context = context;
        }

        // --- 1. عرض كل المستخدمين ---
        public async Task<IActionResult> Index()
        {
            return View(await _context.Users.ToListAsync());
        }

        // --- 2. صفحة تسجيل الدخول ---
        [AllowAnonymous]
        public IActionResult Login()
        {
            if (User.Identity.IsAuthenticated) return RedirectToAction("Index", "Home");
            return View();
        }

        // --- 3. معالجة تسجيل الدخول ---
        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(string email, string password)
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            // تأكدنا من تحويل الإيميل لسمول لضمان المطابقة
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower() && u.Password == password);

            if (user != null)
            {
                string finalRole = user.Role;

                // تم التعديل للإيميل الجديد هنا لضمان صلاحية الأدمن
                if (user.Email.ToLower() == "7amrhany@gmail.com")
                {
                    finalRole = "Admin";
                }

                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, user.Name),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Role, finalRole),
                    new Claim("UserId", user.UserId.ToString())
                };

                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity));

                return RedirectToAction("Index", "Home");
            }

            ViewBag.Error = "الإيميل أو الباسورد فيهم حاجة غلط..";
            return View();
        }

        // --- 4. تسجيل الدخول بجوجل ---
        [AllowAnonymous]
        public IActionResult GoogleLogin()
        {
            var properties = new AuthenticationProperties { RedirectUri = Url.Action("GoogleResponse") };
            return Challenge(properties, GoogleDefaults.AuthenticationScheme);
        }

        // --- 5. الرد من جوجل ---
        [AllowAnonymous]
        public async Task<IActionResult> GoogleResponse()
        {
            var result = await HttpContext.AuthenticateAsync(GoogleDefaults.AuthenticationScheme);

            if (!result.Succeeded) return RedirectToAction("Login");

            var email = result.Principal.FindFirstValue(ClaimTypes.Email);
            var name = result.Principal.FindFirstValue(ClaimTypes.Name);

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == email.ToLower());

            if (user == null)
            {
                user = new Users
                {
                    Name = name,
                    Email = email,
                    Role = "Student",
                    Password = "GoogleUser_" + Guid.NewGuid().ToString().Substring(0, 8),
                    CreatedAt = DateTime.Now
                };
                _context.Users.Add(user);
                await _context.SaveChangesAsync();
            }

            string finalRole = user.Role;
            // التحقق من الأدمن حتى في دخول جوجل
            if (user.Email.ToLower() == "7amrhany@gmail.com")
            {
                finalRole = "Admin";
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.Name),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, finalRole),
                new Claim("UserId", user.UserId.ToString())
            };

            var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity));
            await HttpContext.SignOutAsync(GoogleDefaults.AuthenticationScheme);

            return RedirectToAction("Index", "Home");
        }
        // أكشن عرض تفاصيل المستخدم
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            // 1. جلب بيانات المستخدم
            var user = await _context.Users.FirstOrDefaultAsync(m => m.UserId == id);
            if (user == null) return NotFound();

            // 2. جلب الكورسات بناءً على InstructorId (وده الحقل اللي في الموديل بتاعك)
            var userCourses = await _context.Courses
                                            .Where(c => c.InstructorId == id)
                                            .ToListAsync();

            ViewBag.UserCourses = userCourses;

            return View(user);
        }
        // --- 6. صفحة إنشاء حساب (GET) ---
        [AllowAnonymous]
        public IActionResult Create()
        {
            var roles = new List<string> { "Student" };

            // هنا السر: لازم تكون داخل بالـ Admin عشان القائمة تظهر كاملة
            if (User.Identity.IsAuthenticated && User.IsInRole("Admin"))
            {
                roles.Add("Instructor");
                roles.Add("Admin");
            }

            ViewBag.Roles = new SelectList(roles);
            return View();
        }

        // --- 7. حفظ الحساب الجديد (POST) ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        [AllowAnonymous]
        public async Task<IActionResult> Create([Bind("Name,Email,Password,Role")] Users users)
        {
            if (!string.IsNullOrEmpty(users.Password) && users.Password.Length < 8)
            {
                ModelState.AddModelError("Password", "لازم الباسورد يكون 8 حروف أو أكتر!");
            }

            if (ModelState.IsValid)
            {
                // أمان إضافي: لو مش أدمن، الرتبة غصب عنه طالب
                if (!(User.Identity.IsAuthenticated && User.IsInRole("Admin")))
                {
                    users.Role = "Student";
                }

                users.CreatedAt = DateTime.Now;
                _context.Add(users);
                await _context.SaveChangesAsync();
                return RedirectToAction("Login");
            }

            // في حالة فشل الـ Validation، نعيد ملء القائمة
            var roles = new List<string> { "Student" };
            if (User.Identity.IsAuthenticated && User.IsInRole("Admin"))
            {
                roles.AddRange(new[] { "Instructor", "Admin" });
            }
            ViewBag.Roles = new SelectList(roles);
            return View(users);
        }

        [AllowAnonymous]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Index", "Home");
        }

        // --- ميثودز التعديل والحذف والباسورد (سليمة كما هي) ---
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();
            var user = await _context.Users.FindAsync(id);
            if (user == null) return NotFound();
            ViewBag.Roles = new SelectList(new List<string> { "Student", "Instructor", "Admin" }, user.Role);
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("UserId,Name,Email,Password,Role,CreatedAt")] Users users)
        {
            if (id != users.UserId) return NotFound();
            if (ModelState.IsValid)
            {
                _context.Update(users);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(users);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var user = await _context.Users.FindAsync(id);
            if (user != null) _context.Users.Remove(user);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        [AllowAnonymous]
        public IActionResult ForgotPassword() { return View(); }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> ForgotPassword(string email)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email == email);
            if (user != null)
            {
                var resetLink = Url.Action("ResetPassword", "Users", new { email = email }, Request.Scheme);
                System.Diagnostics.Debug.WriteLine($"LINK: {resetLink}");
                ViewBag.Message = "تم إرسال الرابط (افتح شاشة Output في VS)";
            }
            else { ViewBag.Message = "الإيميل مش موجود!"; }
            return View();
        }

        [AllowAnonymous]
        public IActionResult ResetPassword(string email) { ViewBag.Email = email; return View(); }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> UpdatePassword(string email, string newPassword)
        {
            var user = _context.Users.FirstOrDefault(u => u.Email == email);
            if (user != null && newPassword.Length >= 8)
            {
                user.Password = newPassword;
                _context.Update(user);
                await _context.SaveChangesAsync();
                return RedirectToAction("Login");
            }
            return View("ResetPassword");
        }
    }
}