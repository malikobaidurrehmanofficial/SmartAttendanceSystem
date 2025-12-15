using System.ComponentModel.DataAnnotations;

namespace myproject.Models
{
     public class Attendance
     {
          public int Id { get; set; }

          [Required]
          public string StudentRegistrationNumber { get; set; } = string.Empty;

          [Required]
          public int TeacherId { get; set; }

          // Date-only (no time component field)
          public DateOnly Date { get; set; }

          [Required]
          public string Status { get; set; } = "Present";
     }
}
