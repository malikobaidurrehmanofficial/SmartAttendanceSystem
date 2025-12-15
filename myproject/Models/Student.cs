using System.ComponentModel.DataAnnotations;

namespace myproject.Models
{
     public class Student
     {
          public int Id { get; set; } 

          [Required]
          public string RegistrationNumber { get; set; } 
          [Required]
          public string Name { get; set; }

          public int AssignedTeacherId { get; set; }
     }
}
