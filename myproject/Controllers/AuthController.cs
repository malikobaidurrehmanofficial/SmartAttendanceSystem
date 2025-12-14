using Microsoft.AspNetCore.Mvc;

namespace myproject.Controllers
{
     public class AuthController : Controller
     {
          public IActionResult Index()
          {
               return View();
          }
     }
}
