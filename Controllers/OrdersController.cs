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
    public class OrdersController : Controller
    {
        private readonly AppDbContext _context;

        public OrdersController(AppDbContext context)
        {
            _context = context;
        }

        // GET: Orders
        public async Task<IActionResult> Index()
        {
            var appDbContext = _context.Orders.Include(o => o.Course).Include(o => o.User);
            return View(await appDbContext.ToListAsync());
        }

        // GET: Orders/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var order = await _context.Orders
                .Include(o => o.Course)
                .Include(o => o.User)
                .FirstOrDefaultAsync(m => m.OrderId == id);
            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        // GET: Orders/Create
        public IActionResult Create()
        {
            ViewData["CourseId"] = new SelectList(_context.Courses, "CourseId", "Title");
            ViewData["UserId"] = new SelectList(_context.Users, "UserId", "Email");
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("OrderId,UserId,CourseId,Amount,OrderDate,Status,PaymentTransactionId")] Order order)
        {
            if (ModelState.IsValid)
            {
                _context.Add(order);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            ViewData["CourseId"] = new SelectList(_context.Courses, "CourseId", "Title", order.CourseId);
            ViewData["UserId"] = new SelectList(_context.Users, "UserId", "Email", order.UserId);
            return View(order);
        }

        // GET: Orders/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var order = await _context.Orders.FindAsync(id);
            if (order == null)
            {
                return NotFound();
            }
            ViewData["CourseId"] = new SelectList(_context.Courses, "CourseId", "Title", order.CourseId);
            ViewData["UserId"] = new SelectList(_context.Users, "UserId", "Email", order.UserId);
            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("OrderId,UserId,CourseId,Amount,OrderDate,Status,PaymentTransactionId")] Order order)
        {
            if (id != order.OrderId)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(order);
                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!OrderExists(order.OrderId))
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
            ViewData["CourseId"] = new SelectList(_context.Courses, "CourseId", "Title", order.CourseId);
            ViewData["UserId"] = new SelectList(_context.Users, "UserId", "Email", order.UserId);
            return View(order);
        }

        // --- التعديل هنا لإنهاء مشكلة اليوزر غير الموجود ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Checkout(int courseId)
        {
            // 1. تحديد المستخدم والكورس
            var currentUserName = User.Identity.Name;
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Name == currentUserName || u.Email == currentUserName);
            var course = await _context.Courses.FindAsync(courseId);

            if (user == null || course == null) return NotFound();

            // 2. إعداد روابط العودة (Success & Cancel)
            // تأكد أن هذا الرابط يطابق الرابط الذي يعمل عليه مشروعك حالياً (البورت مثلاً 7161)
            var domain = $"{Request.Scheme}://{Request.Host}/";

            // 3. إنشاء جلسة دفع في Stripe
            var options = new Stripe.Checkout.SessionCreateOptions
            {
                PaymentMethodTypes = new List<string> { "card" },
                LineItems = new List<Stripe.Checkout.SessionLineItemOptions>
        {
            new Stripe.Checkout.SessionLineItemOptions
            {
                PriceData = new Stripe.Checkout.SessionLineItemPriceDataOptions
                {
                    UnitAmount = (long)(course.Price * 100), // السعر بالسنت
                    Currency = "usd",
                    ProductData = new Stripe.Checkout.SessionLineItemPriceDataProductDataOptions
                    {
                        Name = course.Title,
                    },
                },
                Quantity = 1,
            },
        },
                Mode = "payment",
                // لو الدفع نجح هيروح على الأكشن اللي تحت
                SuccessUrl = domain + $"Orders/PaymentSuccess?courseId={courseId}",
                CancelUrl = domain + $"Courses/Details/{courseId}",
            };

            var service = new Stripe.Checkout.SessionService();
            Stripe.Checkout.Session session = service.Create(options);

            // 4. التوجيه لصفحة Stripe
            return Redirect(session.Url);
        }

        [HttpGet]
        public async Task<IActionResult> PaymentSuccess(int courseId)
        {
            var currentUserName = User.Identity.Name;
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Name == currentUserName || u.Email == currentUserName);

            if (user == null) return NotFound();

            // 1. تسجيل الطلب كـ مكتمل في الداتابيز
            var course = await _context.Courses.FindAsync(courseId);
            var order = new Order
            {
                UserId = user.UserId,
                CourseId = courseId,
                Amount = course.Price,
                Status = "Completed", // خلاص دفع بجد
                OrderDate = DateTime.Now,
                PaymentTransactionId = "STRIPE_" + Guid.NewGuid().ToString().Substring(0, 8)
            };
            _context.Orders.Add(order);

            // 2. تفعيل الاشتراك (Enrollment)
            var enrollment = await _context.Enrollments
                .FirstOrDefaultAsync(e => e.UserId == user.UserId && e.CourseId == courseId);

            if (enrollment == null)
            {
                enrollment = new Enrollment
                {
                    UserId = user.UserId,
                    CourseId = courseId,
                    EnrolledAt = DateTime.Now,
                    IsPaid = true
                };
                _context.Enrollments.Add(enrollment);
            }
            else
            {
                enrollment.IsPaid = true;
                _context.Update(enrollment);
            }

            await _context.SaveChangesAsync();

            // 3. عرض صفحة النجاح (تأكد أن عندك View لـ PaymentSuccess)
            return View(order);
        }

        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order != null)
            {
                _context.Orders.Remove(order);
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

        private bool OrderExists(int id)
        {
            return _context.Orders.Any(e => e.OrderId == id);
        }
    }
}