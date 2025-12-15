using Microsoft.AspNetCore.Mvc;
using myproject.Data;
using myproject.Models;
using System.Security.Cryptography;
using System.Text;

namespace myproject.Controllers
{
     public class AccountController : Controller
     {
          private readonly ApplicationDbContext _db;
          public AccountController(ApplicationDbContext db)
          {
               _db = db;
          }

          [HttpGet]
          public IActionResult Login()
          {
               return View();
          }

          [HttpPost]
          public IActionResult Login(string username, string password)
          {
               if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
               {
                    ModelState.AddModelError("", "Invalid credentials");
                    return View();
               }

               string hash = PasswordHasher.Hash(password);
               var user = _db.AppUsers.FirstOrDefault(u => u.Username == username && u.PasswordHash == hash && u.IsActive);
               if (user == null)
               {
                    ModelState.AddModelError("", "Invalid credentials");
                    return View();
               }

               HttpContext.Session.SetInt32("UserId", user.Id);
               HttpContext.Session.SetString("Role", user.Role);

               if (user.Role == "Teacher")
               {
                    var teacher = _db.Teachers.FirstOrDefault(t => t.AppUserId == user.Id);
                    if (teacher != null)
                    {
                         HttpContext.Session.SetInt32("TeacherId", teacher.Id);
                         HttpContext.Session.SetString("TeacherName", teacher.Name ?? string.Empty);
                    }
               }

               if (user.Role == "Admin")
                    return RedirectToAction("Dashboard", "Admin");
               else
                    return RedirectToAction("Dashboard", "Teacher");
          }

          [HttpPost]
          public IActionResult Logout()
          {
               HttpContext.Session.Clear();
               return RedirectToAction("Login");
          }

          public static class PasswordHasher
          {
               public static string Hash(string input)
               {
                    using var sha = SHA256.Create();
                    var bytes = Encoding.UTF8.GetBytes(input);
                    var hash = sha.ComputeHash(bytes);
                    return Convert.ToHexString(hash);
               }
          }
     }
}
