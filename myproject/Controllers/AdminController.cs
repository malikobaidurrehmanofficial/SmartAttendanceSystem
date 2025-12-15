using Microsoft.AspNetCore.Mvc;
using myproject.Data;
using myproject.Filters;
using myproject.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace myproject.Controllers
{
    [RoleAuthorize("Admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly IHttpClientFactory _httpFactory;
        public AdminController(ApplicationDbContext db, IHttpClientFactory httpFactory)
        {
            _db = db;
            _httpFactory = httpFactory;
        }

        // Dashboard: list teachers
        public async Task<IActionResult> Dashboard()
        {
            var teachers = await _db.Teachers.OrderBy(t => t.Name).ToListAsync();
            return View(teachers);
        }

        // Create teacher
        [HttpGet]
        public IActionResult CreateTeacher()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> CreateTeacher(string name, string username, string password)
        {
            if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ModelState.AddModelError("", "Name, username and password are required.");
                return View();
            }

            // Hash password
            string Hash(string input)
            {
                using var sha = SHA256.Create();
                var bytes = Encoding.UTF8.GetBytes(input);
                var hash = sha.ComputeHash(bytes);
                return Convert.ToHexString(hash);
            }

            // Create AppUser
            var user = new User
            {
                Username = username,
                PasswordHash = Hash(password),
                Role = "Teacher",
                IsActive = true
            };
            _db.AppUsers.Add(user);
            await _db.SaveChangesAsync();

            // Create Teacher linked to AppUser
            var teacher = new Teacher { Name = name, AppUserId = user.Id };
            _db.Teachers.Add(teacher);
            await _db.SaveChangesAsync();
            return RedirectToAction("Dashboard");
        }

        // Delete teacher (only if no students assigned)
        [HttpPost]
        public async Task<IActionResult> DeleteTeacher(int id)
        {
            var teacher = await _db.Teachers.FindAsync(id);
            if (teacher == null) return NotFound();

            bool hasStudents = await _db.Students.AnyAsync(s => s.AssignedTeacherId == id);
            if (hasStudents)
            {
                TempData["Error"] = "Cannot delete teacher with assigned students.";
                return RedirectToAction("Dashboard");
            }

            // Optionally delete AppUser too
            var appUser = await _db.AppUsers.FindAsync(teacher.AppUserId);
            if (appUser != null)
            {
                _db.AppUsers.Remove(appUser);
            }

            _db.Teachers.Remove(teacher);
            await _db.SaveChangesAsync();
            return RedirectToAction("Dashboard");
        }

        // List students
        public async Task<IActionResult> Students()
        {
            var students = await _db.Students.OrderBy(s => s.RegistrationNumber).ToListAsync();
            ViewBag.Teachers = await _db.Teachers.OrderBy(t => t.Name).ToListAsync();
            return View(students);
        }

        // Create student
        [HttpGet]
        public async Task<IActionResult> CreateStudent()
        {
            ViewBag.Teachers = await _db.Teachers.OrderBy(t => t.Name).ToListAsync();
            return View(new Student());
        }

        [HttpPost]
        public async Task<IActionResult> CreateStudent(Student student, IFormFile FaceImage)
        {
            ViewBag.Teachers = await _db.Teachers.OrderBy(t => t.Name).ToListAsync();

            if (!ModelState.IsValid)
            {
                return View(student);
            }

            // Block duplicate RegistrationNumber in SQL
            if (await _db.Students.AnyAsync(s => s.RegistrationNumber == student.RegistrationNumber))
            {
                ModelState.AddModelError("", "Registration number already exists.");
                return View(student);
            }

            if (FaceImage == null || FaceImage.Length == 0)
            {
                ModelState.AddModelError("", "Face image is required.");
                return View(student);
            }

            // Send to Python /register first; only save on success
            using var ms = new MemoryStream();
            await FaceImage.CopyToAsync(ms);
            string base64Image = Convert.ToBase64String(ms.ToArray());

            var client = _httpFactory.CreateClient();
            HttpResponseMessage pyResp;
            try
            {
                pyResp = await client.PostAsJsonAsync($"http://127.0.0.1:8000/register?reg_no={student.RegistrationNumber}", new { image_base64 = base64Image });
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Python service unreachable: {ex.Message}");
                return View(student);
            }

            if (!pyResp.IsSuccessStatusCode)
            {
                ModelState.AddModelError("", "Face registration failed in Python. Student not saved.");
                return View(student);
            }

            _db.Students.Add(student);
            await _db.SaveChangesAsync();
            return RedirectToAction("Students");
        }

        // Edit student
        [HttpGet]
        public async Task<IActionResult> EditStudent(int id)
        {
            var student = await _db.Students.FindAsync(id);
            if (student == null) return NotFound();
            ViewBag.Teachers = await _db.Teachers.OrderBy(t => t.Name).ToListAsync();
            return View(student);
        }

        [HttpPost]
        public async Task<IActionResult> EditStudent(Student student)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Teachers = await _db.Teachers.OrderBy(t => t.Name).ToListAsync();
                return View(student);
            }
            _db.Entry(student).State = EntityState.Modified;
            await _db.SaveChangesAsync();
            return RedirectToAction("Students");
        }

        // Delete student
        [HttpPost]
        public async Task<IActionResult> DeleteStudent(int id)
        {
            var student = await _db.Students.FindAsync(id);
            if (student == null) return NotFound();

            // First delete embeddings from Python, then remove from SQL
            var client = _httpFactory.CreateClient();
            try
            {
                var resp = await client.PostAsync($"http://127.0.0.1:8000/delete?reg_no={student.RegistrationNumber}", content: null);
                if (!resp.IsSuccessStatusCode)
                {
                    TempData["Error"] = "Failed to delete face data in Python. Student not removed.";
                    return RedirectToAction("Students");
                }
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Python service unreachable: {ex.Message}";
                return RedirectToAction("Students");
            }

            _db.Students.Remove(student);
            await _db.SaveChangesAsync();
            return RedirectToAction("Students");
        }
    }
}
