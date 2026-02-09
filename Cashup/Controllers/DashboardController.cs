using Microsoft.AspNetCore.Mvc;

namespace Cashup.Controllers
{
    public class DashboardController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
