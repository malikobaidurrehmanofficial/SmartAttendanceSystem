using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace myproject.Filters
{
     public class RoleAuthorizeAttribute : Attribute, IAuthorizationFilter
     {
          private readonly string _role;
          public RoleAuthorizeAttribute(string role)
          {
               _role = role;
          }

          public void OnAuthorization(AuthorizationFilterContext context)
          {
               var http = context.HttpContext;
               var userId = http.Session.GetInt32("UserId");
               var role = http.Session.GetString("Role");

               if (userId == null || string.IsNullOrEmpty(role))
               {
                    context.Result = new RedirectToActionResult("Login", "Account", null);
                    return;
               }

               if (!string.Equals(role, _role, StringComparison.OrdinalIgnoreCase))
               {
                    context.Result = new RedirectToActionResult("Login", "Account", null);
               }
          }
     }
}
