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
          public DbSet<User> AppUsers { get; set; }

          protected override void OnModelCreating(ModelBuilder modelBuilder)
          {
               base.OnModelCreating(modelBuilder);

               // Map DateOnly to SQL date
               modelBuilder.Entity<Attendance>(entity =>
               {
                    entity.Property(a => a.Date)
                          .HasColumnType("date");
               });
          }
     }
}
