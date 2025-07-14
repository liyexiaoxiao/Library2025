using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Oracle.ManagedDataAccess.Client;
using WebLibrary.Utils;

namespace WebLibrary.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly IConfiguration _c;
        public RegisterModel(IConfiguration c) => _c = c;

        [BindProperty] public string UserName { get; set; } = "";
        [BindProperty] public string Password { get; set; } = "";
        [BindProperty] public string ConfirmPassword { get; set; } = "";
        [BindProperty] public string Email { get; set; } = "";
        [BindProperty] public string Phone { get; set; } = "";
        public string? ErrorMessage { get; set; }

        public IActionResult OnPost()
        {
            if (Password != ConfirmPassword)
            {
                ErrorMessage = "两次密码不一致";
                return Page();
            }

            using var conn = new OracleConnection(_c.GetConnectionString("OracleDb"));
            conn.Open();

            var check = new OracleCommand("SELECT 1 FROM Users WHERE user_name=:un OR email=:em", conn);
            check.Parameters.Add("un", UserName);
            check.Parameters.Add("em", Email);
            if (check.ExecuteScalar() != null)
            {
                ErrorMessage = "用户名或邮箱已存在";
                return Page();
            }

            var cmd = new OracleCommand(@"
                INSERT INTO Users (user_name, password, email, phone)
                VALUES (:un, :pw, :em, :ph)", conn);
            cmd.Parameters.Add("un", UserName);
            cmd.Parameters.Add("pw", PasswordHelper.HashPassword(Password));
            cmd.Parameters.Add("em", Email);
            cmd.Parameters.Add("ph", Phone);
            cmd.ExecuteNonQuery();
            return RedirectToPage("/Account/Login");
        }
    }
}