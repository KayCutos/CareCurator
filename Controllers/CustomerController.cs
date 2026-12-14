using CareCurator.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CareCurator.Controllers
{
    // Xử lý chức năng dành cho khách hàng như khiếu nại, đánh giá và hồ sơ cá nhân.
    public class CustomerController : Controller
    {
        private readonly CareCuratorContext _context;

        public CustomerController(CareCuratorContext context)
        {
            _context = context;
        }

        private bool IsCustomer() => HttpContext.Session.GetString("UserRole") == "customer";

        private IActionResult UnauthorizedToCustomer() => RedirectToAction("Index", "Account");

        [HttpGet]
        public IActionResult Index()
        {
            if (!IsCustomer()) return UnauthorizedToCustomer();
            return View("Index");
        }

        public async Task<IActionResult> Reviews()
        {
            if (!IsCustomer()) return UnauthorizedToCustomer();

            var uid = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(uid)) return RedirectToAction("Index", "Account");
            if (!long.TryParse(uid, out var userId)) return RedirectToAction("Index", "Account");

            var reviews = await _context.Reviews
                .Include(r => r.Booking).ThenInclude(b => b.Service)
                .Include(r => r.Booking).ThenInclude(b => b.Employee)
                .Where(r => r.Booking.CustomerId == userId)
                .OrderByDescending(r => r.ReviewId)
                .ToListAsync();

            return View(reviews);
        }

        public async Task<IActionResult> Complaints()
        {
            if (!IsCustomer()) return UnauthorizedToCustomer();

            var uid = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(uid)) return RedirectToAction("Index", "Account");
            if (!long.TryParse(uid, out var userId)) return RedirectToAction("Index", "Account");

            var complaints = await _context.Complaints
                .Include(c => c.Booking).ThenInclude(b => b.Service)
                .Where(c => c.Booking.CustomerId == userId)
                .OrderByDescending(c => c.ComplaintId)
                .ToListAsync();

            return View(complaints);
        }

        // POST: /Customer/SubmitReview
        [HttpPost]
        public async Task<IActionResult> SubmitReview(long bookingId, int rating, string? comment)
        {
            if (!IsCustomer()) return Json(new { success = false, message = "Bạn cần đăng nhập với tài khoản khách hàng." });

            var uid = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(uid) || !long.TryParse(uid, out var userId))
                return Json(new { success = false, message = "Không tìm thấy thông tin người dùng." });

            if (rating < 1 || rating > 5) return Json(new { success = false, message = "Rating không hợp lệ." });

            var booking = await _context.Bookings.FindAsync(bookingId);
            if (booking == null) return Json(new { success = false, message = "Không tìm thấy lịch hẹn." });
            if (booking.CustomerId != userId) return Json(new { success = false, message = "Bạn không có quyền đánh giá lịch hẹn này." });
            if (booking.Status != "completed") return Json(new { success = false, message = "Chỉ có thể đánh giá các dịch vụ đã hoàn thành." });

            bool already = await _context.Reviews.AnyAsync(r => r.BookingId == bookingId);
            if (already) return Json(new { success = false, message = "Lịch hẹn này đã được đánh giá." });

            var review = new Review
            {
                BookingId = bookingId,
                Rating = rating,
                Comment = comment
            };

            _context.Reviews.Add(review);
            await _context.SaveChangesAsync();

            // notify admins
            var customerName = HttpContext.Session.GetString("UserName");
            var service = await _context.Services.FindAsync(booking.ServiceId);
            var serviceName = service != null ? service.ServiceName : $"Dịch vụ #{booking.ServiceId}";

            var admins = await _context.Users.Where(u => u.Role == "admin" && u.Status == "active").ToListAsync();
            foreach (var admin in admins)
            {
                _context.Notifications.Add(new Notification
                {
                    UserId = admin.UserId,
                    Message = $"⭐ Khách hàng {customerName} đã gửi đánh giá cho {serviceName} (Mã lịch #{booking.BookingId})",
                    IsRead = false
                });
            }

            if (admins.Any()) await _context.SaveChangesAsync();

            return Json(new { success = true });
        }

        // POST: /Customer/SubmitComplaint
        [HttpPost]
        public async Task<IActionResult> SubmitComplaint(long bookingId, string description)
        {
            if (!IsCustomer()) return Json(new { success = false, message = "Bạn cần đăng nhập với tài khoản khách hàng." });

            var uid = HttpContext.Session.GetString("UserId");
            if (string.IsNullOrEmpty(uid) || !long.TryParse(uid, out var userId))
                return Json(new { success = false, message = "Không tìm thấy thông tin người dùng." });

            if (string.IsNullOrWhiteSpace(description)) return Json(new { success = false, message = "Nội dung khiếu nại không được rỗng." });

            var booking = await _context.Bookings.FindAsync(bookingId);
            if (booking == null) return Json(new { success = false, message = "Không tìm thấy lịch hẹn." });
            if (booking.CustomerId != userId) return Json(new { success = false, message = "Bạn không có quyền khiếu nại lịch hẹn này." });
            if (booking.Status != "completed") return Json(new { success = false, message = "Chỉ có thể khiếu nại các dịch vụ đã hoàn thành." });

            // optional: allow multiple complaints but still create one
            var complaint = new Complaint
            {
                BookingId = bookingId,
                Description = description,
                Status = "pending"
            };

            _context.Complaints.Add(complaint);
            await _context.SaveChangesAsync();

            // notify admins
            var customerName = HttpContext.Session.GetString("UserName");
            var service = await _context.Services.FindAsync(booking.ServiceId);
            var serviceName = service != null ? service.ServiceName : $"Dịch vụ #{booking.ServiceId}";

            var admins = await _context.Users.Where(u => u.Role == "admin" && u.Status == "active").ToListAsync();
            foreach (var admin in admins)
            {
                _context.Notifications.Add(new Notification
                {
                    UserId = admin.UserId,
                    Message = $"⚠️ Khách hàng {customerName} gửi khiếu nại cho {serviceName} (Mã lịch #{booking.BookingId})",
                    IsRead = false
                });
            }

            if (admins.Any()) await _context.SaveChangesAsync();

            return Json(new { success = true });
        }
    }
}
