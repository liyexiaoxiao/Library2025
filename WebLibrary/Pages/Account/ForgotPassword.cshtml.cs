using System;
using System.ComponentModel.DataAnnotations;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Oracle.ManagedDataAccess.Client;
using WebLibrary.Utils;

namespace WebLibrary.Pages.Account
{
    public class ForgotPasswordModel : PageModel
    {
        private readonly IConfiguration _config;
        public ForgotPasswordModel(IConfiguration config) => _config = config;

        [BindProperty] public string Email { get; set; }=string.Empty;

        public async Task<IActionResult> OnPostAsync()
        {
            using var conn = new OracleConnection(_config.GetConnectionString("OracleDb"));
            await conn.OpenAsync();

            // 验证邮箱是否存在
            var cmd = new OracleCommand(
            "SELECT user_id FROM Users WHERE Email = :email", conn);
            cmd.Parameters.Add("email", Email);
            var userId = (int?)await cmd.ExecuteScalarAsync();
            if (userId == null)
            {
                ModelState.AddModelError("", "用户不存在");
                return Page();
            }

            //查询密保问题
            var questioncmd = new OracleCommand(
                "SELECT question_text"+"FROM SequrityQuestions"+"WHERE user_id = :id"+"ORDER BY question_number", conn);
            questioncmd.Parameters.Add("id", userId.Value);

            var questions = new List<string>();
            using var reader = await questioncmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                questions.Add(reader.GetString(0));
            }

            if (questions.Count < 2) {
                ModelState.AddModelError("", "设置的密保问题少于两个，无法通过密保问题重置密码，请联系管理员以协助");
                return Page();
            }
            HttpContext.Session.SetInt32("ResetUserId", userId.Value);
            return RedirectToPage("SecurityQuestions", new
            {
                q1 = questions[0],
                q2 = questions[1]
            });
        }
    }
}
