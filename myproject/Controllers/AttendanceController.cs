using Microsoft.AspNetCore.Mvc;

namespace myproject.Controllers
{
     public class AttendanceController : Controller
     {
          public IActionResult Index()
          {
               return View();
          }
     }
}
