using Microsoft.AspNetCore.Mvc;

namespace prjMeteoStyle.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
