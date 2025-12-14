using Microsoft.EntityFrameworkCore;
using myproject.Models;

namespace myproject.Data
{
     public class ApplicationDbContext : DbContext
     {
          public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
              : base(options)
          {
          }

          public DbSet<Student> Students { get; set; }
          public DbSet<Attendance> Attendance { get; set; }
          public DbSet<Teacher> Teachers { get; set; }
     }
}
