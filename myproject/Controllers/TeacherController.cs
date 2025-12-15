using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using myproject.Data;
using myproject.Filters;
using myproject.Models;

namespace myproject.Controllers
{
     [RoleAuthorize("Teacher")]
     public class TeacherController : Controller
     {
          private readonly ApplicationDbContext _db;

          public TeacherController(ApplicationDbContext db)
          {
               _db = db;
          }

          // ----------------------------------------------------
          // TEACHER DASHBOARD
          // ----------------------------------------------------
          [HttpGet]
          public async Task<IActionResult> Dashboard(DateOnly? date)
          {
               var teacherId = HttpContext.Session.GetInt32("TeacherId");
               var teacherName = HttpContext.Session.GetString("TeacherName");

               if (teacherId == null)
                    return RedirectToAction("Login", "Account");

               ViewBag.TeacherName = teacherName ?? "";

               var selectedDate = date ?? DateOnly.FromDateTime(DateTime.Now);
               ViewBag.SelectedDate = selectedDate;

               // Students assigned to this teacher
               var students = await _db.Students
                   .Where(s => s.AssignedTeacherId == teacherId.Value)
                   .OrderBy(s => s.RegistrationNumber)
                   .ToListAsync();

               // Attendance already marked for this teacher + date
               var presentRegs = await _db.Attendance
                   .Where(a => a.TeacherId == teacherId.Value && a.Date == selectedDate)
                   .Select(a => a.StudentRegistrationNumber)
                   .ToListAsync();

               var present = students
                   .Where(s => presentRegs.Contains(s.RegistrationNumber))
                   .ToList();

               var absent = students
                   .Where(s => !presentRegs.Contains(s.RegistrationNumber))
                   .ToList();

               ViewBag.Marked = present;
               ViewBag.Unmarked = absent;

               return View();
          }

          // ----------------------------------------------------
          // MANUAL MARK ATTENDANCE (OPTIONAL)
          // ----------------------------------------------------
          [HttpPost]
          public async Task<IActionResult> MarkAttendance(string registration, DateOnly? date)
          {
               var teacherId = HttpContext.Session.GetInt32("TeacherId");
               if (teacherId == null)
                    return Json(new { ok = false });

               var selectedDate = date ?? DateOnly.FromDateTime(DateTime.Now);

               bool exists = await _db.Attendance.AnyAsync(a =>
                   a.StudentRegistrationNumber == registration &&
                   a.TeacherId == teacherId.Value &&
                   a.Date == selectedDate);

               if (!exists)
               {
                    _db.Attendance.Add(new Attendance
                    {
                         StudentRegistrationNumber = registration,
                         TeacherId = teacherId.Value,
                         Date = selectedDate,
                         Status = "Present"
                    });
                    await _db.SaveChangesAsync();
               }

               return Json(new { ok = true });
          }
     }
}
