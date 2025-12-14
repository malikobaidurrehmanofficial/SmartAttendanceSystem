using Microsoft.AspNetCore.Mvc;
using myproject.Data;
using myproject.Models;
using myproject.Services;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace myproject.Controllers
{
     public class StudentsController : Controller
     {
          private readonly ApplicationDbContext _db;
          private readonly FaceEmbeddingService _embedding;

          public StudentsController(ApplicationDbContext db, FaceEmbeddingService embedding)
          {
               _db = db;
               _embedding = embedding;
          }

          // ---------------------------------------------------------
          // GET: /Students/Create
          // ---------------------------------------------------------
          public IActionResult Create()
          {
               return View();
          }

          // ---------------------------------------------------------
          // POST: /Students/Create
          // Register new student + save embedding
          // ---------------------------------------------------------
          [HttpPost]
          [HttpPost]
          public async Task<IActionResult> Create(Student student, IFormFile FaceImage)
          {
               if (!ModelState.IsValid)
                    return View(student);

               if (FaceImage == null || FaceImage.Length == 0)
               {
                    ModelState.AddModelError("", "Please upload a face image.");
                    return View(student);
               }

               // Convert image to base64
               using var ms = new MemoryStream();
               await FaceImage.CopyToAsync(ms);
               string base64Image = Convert.ToBase64String(ms.ToArray());

               // Send to Python InsightFace service
               using var client = new HttpClient();
               var payload = new
               {
                    image_base64 = base64Image
               };

               var response = await client.PostAsJsonAsync(
                   $"http://127.0.0.1:8000/register?reg_no={student.RegistrationNumber}",
                   payload
               );

               if (!response.IsSuccessStatusCode)
               {
                    ModelState.AddModelError("", "Face registration failed.");
                    return View(student);
               }

               // Save student normally
               _db.Students.Add(student);
               await _db.SaveChangesAsync();

               return RedirectToAction("Index");
          }

          // ---------------------------------------------------------
          // GET: /Students/Index
          // Show all students
          // ---------------------------------------------------------
          public IActionResult Index()
          {
               return View(_db.Students.ToList());
          }

          // ---------------------------------------------------------
          // GET: /Students/UpdateFace/{id}
          // Page for uploading new image to regenerate embedding
          // ---------------------------------------------------------
          public IActionResult UpdateFace(int id)
          {
               var student = _db.Students.Find(id);
               if (student == null) return NotFound();

               return View(student);
          }

          // ---------------------------------------------------------
          // POST: /Students/UpdateFace/{id}
          // Replace old embedding with new one
          // ---------------------------------------------------------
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

               // Convert image to ImageSharp format
               using var ms = new MemoryStream();
               await FaceImage.CopyToAsync(ms);
               ms.Position = 0;

               using Image<Rgb24> img = SixLabors.ImageSharp.Image.Load<Rgb24>(ms);

               // Regenerate embedding
               float[] embedding = _embedding.GenerateEmbedding(img);

               // Replace the old embedding
               student.FaceEmbeddingJson = string.Join(",", embedding);

               await _db.SaveChangesAsync();

               return RedirectToAction("Index");
          }
     }
}
