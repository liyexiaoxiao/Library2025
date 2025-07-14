using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Oracle.ManagedDataAccess.Client;
using System.Security.Claims;
using WebLibrary.Utils;

namespace WebLibrary.Pages.Account
{
    public class LoginModel : PageModel
    {
        private readonly IConfiguration _c;
        public LoginModel(IConfiguration c) => _c = c;

        [BindProperty] public string UserName { get; set; } = "";
        [BindProperty] public string Password { get; set; } = "";
        public string? ErrorMessage { get; set; }

        public async Task<IActionResult> OnPostAsync()
        {
            using var conn = new OracleConnection(_c.GetConnectionString("OracleDb"));
            conn.Open();
            using var cmd = new OracleCommand("SELECT user_id, password, user_type, status FROM Users WHERE user_name=:un", conn);
            cmd.Parameters.Add("un", UserName);
            using var r = cmd.ExecuteReader();
            if (!r.Read())
            {
                ErrorMessage = "用户不存在";
                return Page();
            }
            if (!PasswordHelper.Verify(Password, r["password"].ToString()))
            {
                ErrorMessage = "密码错误";
                return Page();
            }
            if (r["status"].ToString() != "启用")
            {
                ErrorMessage = "账户被禁用";
                return Page();
            }

            var claims = new List<Claim>
            {
                new(ClaimTypes.Name, UserName),
                new("UserId", r["user_id"].ToString()!),
                new(ClaimTypes.Role, r["user_type"].ToString()!)
            };
            await HttpContext.SignInAsync(new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)));
            return Redirect("/");
        }
    }
}