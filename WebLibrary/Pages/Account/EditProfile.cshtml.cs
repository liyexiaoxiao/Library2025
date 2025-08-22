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
        [BindProperty] public string? Email { get; set; }
        [BindProperty] public string? Phone { get; set; }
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
                Email = r["email"] == DBNull.Value ? null : r["email"].ToString();
                Phone = r["phone"] == DBNull.Value ? null : r["phone"].ToString();
            }
        }

        public IActionResult OnPost()
        {
            var userIdStr = User.FindFirst("UserId")?.Value;
            if (!int.TryParse(userIdStr, out var userId))
            {
                return Unauthorized();
            }

            // 1. 基础校验
            if (!string.IsNullOrWhiteSpace(NewPassword) && NewPassword != ConfirmPassword)
            {
                ModelState.AddModelError(nameof(NewPassword), "两次新密码不一致");
                return Page();
            }

            // 2. 唯一性校验 
            if (DbUniqueChecker.Exists(_c, "USER_NAME", UserName, excludeId: userId))
            {
                ModelState.AddModelError(nameof(UserName), "用户名已被占用");
                return Page();
            }

            if (!string.IsNullOrWhiteSpace(Email) &&
                DbUniqueChecker.Exists(_c, "EMAIL", Email, excludeId: userId))
            {
                ModelState.AddModelError(nameof(Email), "邮箱已被占用");
                return Page();
            }

            if (!string.IsNullOrWhiteSpace(Phone) &&
                DbUniqueChecker.Exists(_c, "PHONE", Phone, excludeId: userId))
            {
                ModelState.AddModelError(nameof(Phone), "手机号已被占用");
                return Page();
            }

            // 3. 保存
            using var conn = new OracleConnection(_c.GetConnectionString("OracleDb"));
            conn.Open();

            using var cmd = new OracleCommand(@"
            UPDATE Users
            SET user_name = :un,
                email     = :em,
                phone     = :ph
                {0}
            WHERE user_id = :id", conn);

            cmd.BindByName = true;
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
            cmd.Parameters.Add("em", string.IsNullOrWhiteSpace(Email) ? DBNull.Value : Email);
            cmd.Parameters.Add("ph", string.IsNullOrWhiteSpace(Phone) ? DBNull.Value : Phone);
            cmd.Parameters.Add("id", userId);

            cmd.ExecuteNonQuery();
            return RedirectToPage("/Account/Profile");
        }

    }
}