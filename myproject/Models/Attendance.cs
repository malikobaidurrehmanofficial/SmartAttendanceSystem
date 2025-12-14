using myproject.Models;
using System.ComponentModel.DataAnnotations;

namespace myproject.Models
{
     public class Attendance
     {
          public int Id { get; set; } // Primary key

          [Required]
          public int StudentId { get; set; } // Foreign key to Student

          public Student Student { get; set; } // Navigation property

          public DateTime Date { get; set; } = DateTime.Now;

          public string Status { get; set; } = "Present";
     }
}
