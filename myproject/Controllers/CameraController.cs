using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Json;

namespace myproject.Controllers
{
     public class CameraController : Controller
     {
          private readonly HttpClient _httpClient;

          public CameraController(IHttpClientFactory httpClientFactory)
          {
               _httpClient = httpClientFactory.CreateClient();
          }

          // -------------------------------
          // LIVE CAMERA PAGE
          // -------------------------------
          public IActionResult Live()
          {
               return View();
          }

          // -------------------------------
          // SEND FRAME TO PYTHON SERVICE
          // -------------------------------
          [HttpPost]
          public async Task<IActionResult> Recognize([FromBody] FrameRequest request)
          {
               if (string.IsNullOrWhiteSpace(request.ImageBase64))
                    return Json(new { match = false });

               // Prepare payload for Python
               var payload = new
               {
                    image_base64 = request.ImageBase64
               };

               HttpResponseMessage response;

               try
               {
                    response = await _httpClient.PostAsJsonAsync(
                        "http://127.0.0.1:8000/recognize",
                        payload
                    );
               }
               catch
               {
                    // Python service not running
                    return Json(new { match = false });
               }

               if (!response.IsSuccessStatusCode)
                    return Json(new { match = false });

               var result = await response.Content.ReadFromJsonAsync<PythonResult>();

               if (result == null || !result.match)
                    return Json(new { match = false });

               return Json(new
               {
                    match = true,
                    reg = result.registration
               });
          }

          // -------------------------------
          // MODELS
          // -------------------------------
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
