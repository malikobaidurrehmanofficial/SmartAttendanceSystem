namespace myproject.Models
{
     public class Teacher
     {
          public int Id { get; set; }

          public string Name { get; set; }

          // for login (later, we can add proper Identity)
          public string Username { get; set; }
          public string PasswordHash { get; set; }
     }
}
