using Microsoft.EntityFrameworkCore;
using myproject.Data;
using myproject.Services;
using System.Security.Cryptography;
using System.Text;

namespace myproject
{
     public class Program
     {
          public static void Main(string[] args)
          {
               var builder = WebApplication.CreateBuilder(args);

               // 1️⃣ Add MVC
               builder.Services.AddControllersWithViews();

               // 2️⃣ Add Database Connection
               builder.Services.AddDbContext<ApplicationDbContext>(options =>
               {
                    options.UseSqlServer(
                        builder.Configuration.GetConnectionString("DefaultConnection")
                    );
               });

               // 3️⃣ Register HttpClient
               builder.Services.AddHttpClient();

               // 4️⃣ Add session
               builder.Services.AddDistributedMemoryCache();
               builder.Services.AddSession(options =>
               {
                    options.IdleTimeout = TimeSpan.FromHours(8);
                    options.Cookie.HttpOnly = true;
                    options.Cookie.IsEssential = true;
               });

               // Build the App AFTER all services are registered
               var app = builder.Build();

               // Seed admin user 'bedi' if missing
               using (var scope = app.Services.CreateScope())
               {
                    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                    db.Database.Migrate();
                    var exists = db.AppUsers.Any(u => u.Username == "bedi");
                    if (!exists)
                    {
                         string Hash(string input)
                         {
                              using var sha = SHA256.Create();
                              var bytes = Encoding.UTF8.GetBytes(input);
                              var hash = sha.ComputeHash(bytes);
                              return Convert.ToHexString(hash);
                         }
                         db.AppUsers.Add(new myproject.Models.User
                         {
                              Username = "bedi",
                              PasswordHash = Hash("bedi123"),
                              Role = "Admin",
                              IsActive = true
                         });
                         db.SaveChanges();
                    }
               }

               // Configure Request Pipeline
               if (!app.Environment.IsDevelopment())
               {
                    app.UseExceptionHandler("/Home/Error");
               }

               app.UseStaticFiles();

               app.UseRouting();

               // Enable session before auth usage
               app.UseSession();

               app.UseAuthorization();

               // Default Route
               app.MapControllerRoute(
                   name: "default",
                   pattern: "{controller=Home}/{action=Index}/{id?}");

               app.Run();
          }
     }
}
