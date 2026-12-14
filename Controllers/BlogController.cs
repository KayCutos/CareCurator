using Microsoft.AspNetCore.Mvc;

namespace CareCurator.Controllers
{
    // Điều hướng người dùng đến trang blog của ứng dụng.
    public class BlogController : Controller
    {
        public IActionResult Index()
        {
            return View("BlogView");
        }
    }
}
