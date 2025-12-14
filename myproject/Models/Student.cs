using System.ComponentModel.DataAnnotations;

namespace myproject.Models
{
     public class Student
     {
          public int Id { get; set; } // Primary key in DB

          [Required]
          public string RegistrationNumber { get; set; } // e.g., FA23-BCS-055

          [Required]
          public string Name { get; set; }

          // ID given by Azure Face API for this student
          public string? FaceEmbeddingJson { get; set; }

     }
}
