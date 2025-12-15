namespace myproject.Models
{
     public class User
     {
          public int Id { get; set; }

          public string Username { get; set; } = null!;

          public string PasswordHash { get; set; } = null!;

          public string Role { get; set; } = null!;
          // "Admin" or "Teacher"

          public bool IsActive { get; set; } = true;
     }

}
