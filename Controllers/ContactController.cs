using Microsoft.AspNetCore.Mvc;
using CareCurator.Models;
using System.Threading.Tasks;
using System.Linq;
using Microsoft.Extensions.Logging;
using Microsoft.EntityFrameworkCore;

namespace CareCurator.Controllers
{
    // Xử lý trang liên hệ và lưu hoặc gửi thông tin liên hệ từ khách hàng.
    public class ContactController : Controller
    {
        private readonly CareCuratorContext _context;
        private readonly ILogger<ContactController> _logger;

        public ContactController(CareCuratorContext context, ILogger<ContactController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: /Contact
        public IActionResult Index()
        {
            return View("ContactView");
        }

        // POST: /Contact/Send  —  xử lý form liên hệ
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Send(string fullname, string phone, string email, string message)
        {
            if (string.IsNullOrWhiteSpace(fullname) || string.IsNullOrWhiteSpace(message))
            {
                TempData["ContactError"] = "Vui lòng điền đầy đủ họ tên và nội dung.";
                return RedirectToAction("Index");
            }

            try
            {
                // TODO: tích hợp gửi email thật (SMTP / SendGrid) ở đây
                // Ví dụ: await _emailService.SendAsync(email, fullname, message);

                // Tạo thông báo (in-app) cho tất cả admin đang active
                var admins = _context.Users
                    .Where(u => u.Role == "admin" && u.Status == "active")
                    .ToList();

                if (admins.Any())
                {
                    var notifMessage = $"Liên hệ mới từ {fullname}" +
                                       (string.IsNullOrWhiteSpace(phone) ? "" : $" - SĐT: {phone}") +
                                       (string.IsNullOrWhiteSpace(email) ? "" : $" - Email: {email}") +
                                       $"\nNội dung: {message}";

                    foreach (var admin in admins)
                    {
                        var notification = new Notification
                        {
                            UserId = admin.UserId,
                            Message = notifMessage,
                            IsRead = false
                        };
                        _context.Notifications.Add(notification);
                    }

                    await _context.SaveChangesAsync();
                    _logger.LogInformation($"Contact form submitted by {fullname} and {admins.Count} admin notification(s) created.");
                }
                else
                {
                    _logger.LogWarning("Contact form submitted but no active admins found to notify.");
                }

                TempData["ContactSuccess"] = $"Cảm ơn {fullname}! Chúng tôi sẽ phản hồi trong thời gian sớm nhất.";
                return RedirectToAction("Index");
            }
            catch (DbUpdateException dbEx)
            {
                _logger.LogError($"Database error when saving contact notification: {dbEx.Message}");
                TempData["ContactError"] = "Lỗi hệ thống khi gửi thông báo. Vui lòng thử lại sau.";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                _logger.LogError($"Unexpected error in Contact/Send: {ex.Message}");
                TempData["ContactError"] = "Có lỗi xảy ra. Vui lòng thử lại sau.";
                return RedirectToAction("Index");
            }
        }
    }
}
