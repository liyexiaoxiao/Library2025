using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Oracle.ManagedDataAccess.Client;

namespace WebLibrary.Pages.Account
{
    public class ForgotPasswordModel : PageModel
    {
        private readonly IConfiguration _config;
        public ForgotPasswordModel(IConfiguration config) => _config = config;

        [BindProperty] public string UserName { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;

        public async Task<IActionResult> OnPostAsync()
        {
            try
            {
                using var conn = new OracleConnection(_config.GetConnectionString("OracleDb"));
                await conn.OpenAsync();

                // 验证用户名是否存在
                using var cmd = new OracleCommand(
                    "SELECT user_id FROM Users WHERE User_Name = :username", conn);
                cmd.Parameters.Add("username", UserName);
                var userId = (int?)await cmd.ExecuteScalarAsync();
                if (userId == null)
                {
                    ErrorMessage = "用户不存在";
                    return Page();
                }

                // 查询安全问题
                using var questioncmd = new OracleCommand(
                    "SELECT question_text FROM SecurityQuestions WHERE user_id = :id ORDER BY question_number", conn);
                questioncmd.Parameters.Add("id", userId.Value);

                var questions = new List<string>();
                using var reader = await questioncmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    questions.Add(reader.GetString(0));
                }

                if (questions.Count < 2)
                {
                    ErrorMessage = "设置的安全问题不足，无法通过安全问题重置密码，请联系管理员协助";
                    return Page();
                }

                HttpContext.Session.SetInt32("ResetUserId", userId.Value);
                return RedirectToPage("SecurityQuestions", new
                {
                    q1 = questions[0],
                    q2 = questions[1]
                });
            }
            catch (Exception ex)
            {
                ErrorMessage = ex.Message;
                return Page();
            }
        }
    }
}
