using Microsoft.AspNetCore.Mvc;
using myproject.Services;

namespace myproject.Controllers
{
     public class CameraController : Controller
     {
          private readonly FaceRecognitionService _faceRecognition;

          public CameraController(FaceRecognitionService faceRecognition)
          {
               _faceRecognition = faceRecognition;
          }

          [HttpPost]
          public IActionResult Recognize([FromBody] FrameRequest request)
          {
               if (request.ImageBase64 == null)
                    return Json(new { success = false, message = "No image" });

               byte[] imageBytes = Convert.FromBase64String(request.ImageBase64);

               var student = _faceRecognition.IdentifyStudentFromFrame(imageBytes);

               if (student == null)
                    return Json(new { success = true, match = false });

               return Json(new
               {
                    success = true,
                    match = true,
                    name = student.Name,
                    reg = student.RegistrationNumber
               });
          }

          public IActionResult Live()
          {
               return View();
          }


          public class FrameRequest
          {
               public string? ImageBase64 { get; set; }
          }
     }
}
