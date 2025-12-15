using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;
using myproject.Data;
using myproject.Models;
using myproject.Filters;

namespace myproject.Controllers
{
     [RoleAuthorize("Teacher")]
     public class CameraController : Controller
     {
          private readonly HttpClient _httpClient;
          private readonly ApplicationDbContext _db;

          public CameraController(IHttpClientFactory factory, ApplicationDbContext db)
          {
               _httpClient = factory.CreateClient();
               _db = db;
          }

          // ----------------------------------------------------
          // LIVE CAMERA PAGE
          // ----------------------------------------------------
          public IActionResult Live(DateOnly? date)
          {
               var teacherId = HttpContext.Session.GetInt32("TeacherId");
               if (teacherId == null)
                    return RedirectToAction("Login", "Account");

               var selectedDate = date ?? DateOnly.FromDateTime(DateTime.Now);
               HttpContext.Session.SetString("SelectedDate", selectedDate.ToString());

               ViewBag.SelectedDate = selectedDate;
               return View();
          }

          // ----------------------------------------------------
          // RECOGNIZE FACE + AUTO MARK ATTENDANCE
          // ----------------------------------------------------
          [HttpPost]
          public async Task<IActionResult> Recognize([FromBody] FrameRequest request)
          {
               var teacherId = HttpContext.Session.GetInt32("TeacherId");
               if (teacherId == null)
                    return Json(new { match = false });

               if (string.IsNullOrWhiteSpace(request.ImageBase64))
                    return Json(new { match = false });

               var selectedDate = HttpContext.Session.GetString("SelectedDate") is string d &&
                                  DateOnly.TryParse(d, out var parsed)
                                  ? parsed
                                  : DateOnly.FromDateTime(DateTime.Now);

               // Send frame to Python service
               HttpResponseMessage response;
               try
               {
                    response = await _httpClient.PostAsJsonAsync(
                        "http://127.0.0.1:8000/recognize",
                        new { image_base64 = request.ImageBase64 }
                    );
               }
               catch
               {
                    return Json(new { match = false });
               }

               if (!response.IsSuccessStatusCode)
                    return Json(new { match = false });

               var result = await response.Content.ReadFromJsonAsync<PythonResult>();
               if (result == null || !result.match || string.IsNullOrWhiteSpace(result.registration))
                    return Json(new { match = false });

               var reg = result.registration.Trim();

               // Student must belong to this teacher
               var student = _db.Students.FirstOrDefault(s =>
                   s.RegistrationNumber == reg &&
                   s.AssignedTeacherId == teacherId.Value);

               if (student == null)
               {
                    return Json(new
                    {
                         match = true,
                         reg,
                         name = "",
                         status = "NotAssigned"
                    });
               }

               bool alreadyMarked = _db.Attendance.Any(a =>
                   a.StudentRegistrationNumber == reg &&
                   a.TeacherId == teacherId.Value &&
                   a.Date == selectedDate);

               if (!alreadyMarked)
               {
                    _db.Attendance.Add(new Attendance
                    {
                         StudentRegistrationNumber = reg,
                         TeacherId = teacherId.Value,
                         Date = selectedDate,
                         Status = "Present"
                    });
                    await _db.SaveChangesAsync();
               }

               return Json(new
               {
                    match = true,
                    reg,
                    name = student.Name,
                    status = alreadyMarked ? "AlreadyPresent" : "New"
               });
          }

          // ----------------------------------------------------
          // DTOs
          // ----------------------------------------------------
          public class FrameRequest
          {
               public string? ImageBase64 { get; set; }
          }

          public class PythonResult
          {
               public bool match { get; set; }
               public string? registration { get; set; }
               public double score { get; set; }
          }
     }
}
