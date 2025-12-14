using Microsoft.AspNetCore.Mvc;

namespace myproject.Controllers
{
     public class FaceScanApiController : Controller
     {
          public IActionResult Index()
          {
               return View();
          }
     }
}
