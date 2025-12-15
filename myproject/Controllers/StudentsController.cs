using Microsoft.AspNetCore.Mvc;
using myproject.Data;
using myproject.Models;
using myproject.Services;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using myproject.Filters;

namespace myproject.Controllers
{
     [RoleAuthorize("Admin")]
     public class StudentsController : Controller
     {
          private readonly ApplicationDbContext _db;
          private readonly IHttpClientFactory _httpFactory;

          public StudentsController(ApplicationDbContext db, IHttpClientFactory httpFactory)
          {
               _db = db;
               _httpFactory = httpFactory;
          }

          // Explicitly block old create routes
          public IActionResult Create() => NotFound();
          [HttpPost]
          public IActionResult Create(Student student, IFormFile FaceImage) => NotFound();

          public IActionResult Index()
          {
               return View(_db.Students.ToList());
          }

          public IActionResult UpdateFace(int id)
          {
               var student = _db.Students.Find(id);
               if (student == null) return NotFound();
               return View(student);
          }

          [HttpPost]
          public async Task<IActionResult> UpdateFace(int id, IFormFile FaceImage)
          {
               var student = _db.Students.Find(id);
               if (student == null) return NotFound();

               if (FaceImage == null || FaceImage.Length == 0)
               {
                    ModelState.AddModelError("", "Please upload a valid image.");
                    return View(student);
               }

               using var ms = new MemoryStream();
               await FaceImage.CopyToAsync(ms);
               string base64Image = Convert.ToBase64String(ms.ToArray());

               var client = _httpFactory.CreateClient();
               HttpResponseMessage response;
               try
               {
                    response = await client.PostAsJsonAsync(
                        $"http://127.0.0.1:8000/update_face?reg_no={student.RegistrationNumber}",
                        new { image_base64 = base64Image }
                    );
               }
               catch (Exception ex)
               {
                    ModelState.AddModelError("", $"Python service unreachable: {ex.Message}");
                    return View(student);
               }

               if (!response.IsSuccessStatusCode)
               {
                    ModelState.AddModelError("", "Face update failed in Python.");
                    return View(student);
               }

               await _db.SaveChangesAsync();

               return RedirectToAction("Index");
          }
     }
}
