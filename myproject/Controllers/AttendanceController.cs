using Microsoft.AspNetCore.Mvc;
using myproject.Data;
using Microsoft.EntityFrameworkCore;

namespace myproject.Controllers
{
     public class AttendanceController : Controller
     {
          private readonly ApplicationDbContext _db;
          public AttendanceController(ApplicationDbContext db)
          {
               _db = db;
          }

          // /Attendance?date=YYYY-MM-DD
          public async Task<IActionResult> Index(DateOnly? date)
          {
               DateOnly selectedDate = date ?? DateOnly.FromDateTime(DateTime.Now);
               ViewBag.SelectedDate = selectedDate;

               var records = await _db.Attendance
                    .Where(a => a.Date == selectedDate)
                    .OrderByDescending(a => a.StudentRegistrationNumber)
                    .ToListAsync();

               return View(records);
          }
     }
}
