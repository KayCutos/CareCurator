using Microsoft.AspNetCore.Mvc;

namespace CareCurator.Controllers
{
    // Điều hướng người dùng đến trang giới thiệu thông tin của CareCurator.
    public class AboutUsController : Controller
    {
        public IActionResult Index()
        {
            return View("AboutUsView");
        }
    }
}
