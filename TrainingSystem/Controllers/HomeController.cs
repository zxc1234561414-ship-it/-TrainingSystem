using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using TrainingSystem.Models;

namespace TrainingSystem.Controllers
{
    public class HomeController : Controller
    {
        public IActionResult Index()
        {//首頁
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction(
                    "List",
                    "Course");
            }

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
}
