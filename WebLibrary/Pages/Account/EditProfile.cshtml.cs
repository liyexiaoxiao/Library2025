using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Oracle.ManagedDataAccess.Client;
using WebLibrary.Pages.Shared.Utils;

namespace WebLibrary.Pages.Account
{
    [Authorize]
    public class EditProfileModel : PageModel
    {
        private readonly IConfiguration _c;
        public EditProfileModel(IConfiguration c) => _c = c;

        [BindProperty] public string UserName { get; set; } = "";
        [BindProperty] public string Email { get; set; } = "";
        [BindProperty] public string Phone { get; set; } = "";
        [BindProperty] public string? NewPassword { get; set; }
        [BindProperty] public string? ConfirmPassword { get; set; }

        public void OnGet()
        {
            var userId = User.FindFirst("UserId")?.Value;
            using var conn = new OracleConnection(_c.GetConnectionString("OracleDb"));
            conn.Open();
            using var cmd = new OracleCommand(
                "SELECT user_name, email, phone FROM Users WHERE user_id=:id", conn);
            cmd.Parameters.Add("id", int.Parse(userId!));
            using var r = cmd.ExecuteReader();
            if (r.Read())
            {
                UserName = r["user_name"].ToString()!;
                Email = r["email"].ToString()!;
                Phone = r["phone"].ToString()!;
            }
        }

        public IActionResult OnPost()
        {
            var userId = User.FindFirst("UserId")?.Value;

            if (!string.IsNullOrWhiteSpace(NewPassword) && NewPassword != ConfirmPassword)
            {
                ModelState.AddModelError(string.Empty, "两次新密码不一致");
                return Page();
            }

            using var conn = new OracleConnection(_c.GetConnectionString("OracleDb"));
            conn.Open();

            var cmd = new OracleCommand(@"
                UPDATE Users
                SET user_name = :un,
                    email     = :em,
                    phone     = :ph
                    {0}
                WHERE user_id = :id", conn);

            if (!string.IsNullOrWhiteSpace(NewPassword))
            {
                cmd.CommandText = string.Format(cmd.CommandText, ", password = :pw");
                cmd.Parameters.Add("pw", PasswordHelper.HashPassword(NewPassword));
            }
            else
            {
                cmd.CommandText = string.Format(cmd.CommandText, "");
            }

            cmd.Parameters.Add("un", UserName);
            cmd.Parameters.Add("em", Email);
            cmd.Parameters.Add("ph", Phone);
            cmd.Parameters.Add("id", int.Parse(userId!));

            cmd.ExecuteNonQuery();
            return RedirectToPage("/Account/Profile");
        }
    }
}
