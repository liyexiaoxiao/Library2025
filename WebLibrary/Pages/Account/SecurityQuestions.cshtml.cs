using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Oracle.ManagedDataAccess.Client;
using WebLibrary.Pages.Shared.Utils;

namespace WebLibrary.Pages.Account
{
    public class SecurityQuestionsModel : PageModel
    {
        private readonly IConfiguration _config;
        public SecurityQuestionsModel(IConfiguration config) => _config = config;

        [BindProperty] public int UserId { get; set; }
        [BindProperty] public string Answer1 { get; set; } = string.Empty;
        [BindProperty] public string Answer2 { get; set; } = string.Empty;

        public string? Question1 { get; set; }
        public string? Question2 { get; set; }
        public void OnGet(string q1, string q2)
        {
            UserId = HttpContext.Session.GetInt32("ResetUserId") ?? 0;
            Question1 = q1;
            Question2 = q2;
        }
        public async Task<IActionResult> OnPostAsync()
        {
            using var conn = new OracleConnection(_config.GetConnectionString("OracleDb"));
            await conn.OpenAsync();
            using var cmd = new OracleCommand(
            "SELECT security_answer1, security_answer2 " +
            "FROM Users WHERE user_id = :id", conn);
            cmd.Parameters.Add("id", UserId);
            using var reader = await cmd.ExecuteReaderAsync();

            if (await reader.ReadAsync())
            {
                string storedAnswer1 = reader.GetString(0);
                string storedAnswer2 = reader.GetString(1);

                if (PasswordHelper.VerifyAnswer(Answer1, storedAnswer1) &&
                    PasswordHelper.VerifyAnswer(Answer2, storedAnswer2))
                {
                    // 答案正确，进入密码重置页面
                    return RedirectToPage("ResetPassword");
                }
            }

            ModelState.AddModelError("", "密保答案不正确");
            return Page();
        }
    }
}
