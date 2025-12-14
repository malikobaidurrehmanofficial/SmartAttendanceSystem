using Microsoft.EntityFrameworkCore;
using myproject.Data;
using myproject.Services;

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

               // 3️⃣ Register Face Services (IMPORTANT: Must be BEFORE builder.Build())
               builder.Services.AddSingleton<FaceEmbeddingService>();
               builder.Services.AddScoped<FaceRecognitionService>();

               // 4️⃣ Build the App AFTER all services are registered
               var app = builder.Build();

               // 5️⃣ Configure Request Pipeline
               if (!app.Environment.IsDevelopment())
               {
                    app.UseExceptionHandler("/Home/Error");
               }

               app.UseStaticFiles();

               app.UseRouting();

               app.UseAuthorization();

               // 6️⃣ Default Route
               app.MapControllerRoute(
                   name: "default",
                   pattern: "{controller=Home}/{action=Index}/{id?}");

               // 7️⃣ Run Application
               app.Run();
          }
     }
}
