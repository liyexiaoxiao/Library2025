using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Oracle.ManagedDataAccess.Client;
using WebLibrary.Pages.Shared.Utils;

namespace WebLibrary.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly IConfiguration _cfg;
        public RegisterModel(IConfiguration cfg) => _cfg = cfg;

        [BindProperty] public string UserName { get; set; } = "";
        [BindProperty] public string Password { get; set; } = "";
        [BindProperty] public string ConfirmPassword { get; set; } = "";
        [BindProperty] public string UserType { get; set; } = "学生";
        [BindProperty] public string? Email { get; set; }
        [BindProperty] public string? Phone { get; set; }

        public string? ErrorMessage { get; set; }

        public IActionResult OnPost()
        {
            // 1. 简单校验
            if (string.IsNullOrWhiteSpace(UserName) || UserName.Length > 20)
            {
                ErrorMessage = "用户名为 1-20 位字符";
                return Page();
            }
            if (string.IsNullOrWhiteSpace(Password) || Password.Length < 6)
            {
                ErrorMessage = "密码至少 6 位";
                return Page();
            }
            if (Password != ConfirmPassword)
            {
                ErrorMessage = "两次密码不一致";
                return Page();
            }
            if (!new[] { "学生", "图书馆管理员", "其他教职工" }.Contains(UserType))
            {
                ErrorMessage = "请选择正确的用户类型";
                return Page();
            }

            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();

            // 2. 唯一性检查
            var check = new OracleCommand(
                "SELECT 1 FROM ADMINISTRATOR.USERS WHERE USER_NAME = :un", conn);
            check.Parameters.Add("un", UserName);
            if (check.ExecuteScalar() != null)
            {
                ErrorMessage = "用户名已存在";
                return Page();
            }

            // 3. 插入
            var cmd = new OracleCommand(
                @"INSERT INTO ADMINISTRATOR.USERS
                  (USER_ID, USER_NAME, PASSWORD, USER_TYPE, EMAIL, PHONE)
                  VALUES
                  (ADMINISTRATOR.USERS_SEQ.NEXTVAL, :un, :pw, :ut, :em, :ph)", conn);

            cmd.Parameters.Add("un", UserName);
            cmd.Parameters.Add("pw", PasswordHelper.HashPassword(Password));
            cmd.Parameters.Add("ut", UserType);
            cmd.Parameters.Add("em", (object?)Email ?? DBNull.Value);
            cmd.Parameters.Add("ph", (object?)Phone ?? DBNull.Value);

            cmd.ExecuteNonQuery();
            return RedirectToPage("/Account/Login");
        }
    }
}