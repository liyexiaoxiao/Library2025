using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Oracle.ManagedDataAccess.Client;

namespace WebLibrary.Pages.Account
{
    public class EditSecurityQuestionsModel : PageModel
    {
        [BindProperty]
        public string? Question1 { get; set; }
        [BindProperty]
        public string? Question2 { get; set; }
        [BindProperty]
        public string? Question3 { get; set; }
        [BindProperty]
        public string? Answer1 { get; set; }
        [BindProperty]
        public string? Answer2 { get; set; }
        [BindProperty]
        public string? Answer3 { get; set; }

        private readonly IConfiguration _c;
        public EditSecurityQuestionsModel(IConfiguration c) => _c = c;

        public void OnGet()
        {
            var userId = User.FindFirst("UserId")?.Value;
            using var conn = new OracleConnection(_c.GetConnectionString("OracleDb"));
            conn.Open();
            using var questionCmd = new OracleCommand(
                @"SELECT question_text1, question_text2, question_text3,
                  answer_text1, answer_text2, answer_text3
                  FROM user_answers
                  WHERE user_id = :id", conn);
            questionCmd.Parameters.Add("id", int.Parse(userId!));
            using var reader = questionCmd.ExecuteReader();
            if (reader.Read())
            {
                Question1 = reader["question_text1"]?.ToString();
                Question2 = reader["question_text2"]?.ToString();
                Question3 = reader["question_text3"]?.ToString();
                Answer1 = reader["answer_text1"]?.ToString();
                Answer2 = reader["answer_text2"]?.ToString();
                Answer3 = reader["answer_text3"]?.ToString();
            }
        }

        public IActionResult OnPost()
        {
            var userId = User.FindFirst("UserId")?.Value;
            if (string.IsNullOrEmpty(userId))
            {
                return BadRequest("User ID is not available.");
            }

            using var conn = new OracleConnection(_c.GetConnectionString("OracleDb"));
            conn.Open();

            // Check if the user already has answers
            using var checkCmd = new OracleCommand(
                "SELECT COUNT(*) FROM user_answers WHERE user_id = :id", conn);
            checkCmd.Parameters.Add("id", int.Parse(userId));
            var exists = Convert.ToInt32(checkCmd.ExecuteScalar()) > 0;

            if (exists)
            {
                // Update existing answers
                using var updateCmd = new OracleCommand(
                    @"UPDATE user_answers
                      SET question_text1 = :q1, question_text2 = :q2, question_text3 = :q3,
                          answer_text1 = :a1, answer_text2 = :a2, answer_text3 = :a3
                      WHERE user_id = :id", conn);
                updateCmd.Parameters.Add("id", int.Parse(userId));
                updateCmd.Parameters.Add("q1", Question1);
                updateCmd.Parameters.Add("q2", Question2);
                updateCmd.Parameters.Add("q3", Question3);
                updateCmd.Parameters.Add("a1", Answer1);
                updateCmd.Parameters.Add("a2", Answer2);
                updateCmd.Parameters.Add("a3", Answer3);
                updateCmd.ExecuteNonQuery();
            }
            else
            {
                // Insert new answers
                using var insertCmd = new OracleCommand(
                    @"INSERT INTO user_answers (user_id, question_text1, question_text2, question_text3,
                                                answer_text1, answer_text2, answer_text3)
                      VALUES (:id, :q1, :q2, :q3, :a1, :a2, :a3)", conn);
                insertCmd.Parameters.Add("id", int.Parse(userId));
                insertCmd.Parameters.Add("q1", Question1);
                insertCmd.Parameters.Add("q2", Question2);
                insertCmd.Parameters.Add("q3", Question3);
                insertCmd.Parameters.Add("a1", Answer1);
                insertCmd.Parameters.Add("a2", Answer2);
                insertCmd.Parameters.Add("a3", Answer3);
                insertCmd.ExecuteNonQuery();
            }

            return RedirectToPage("/Account/SecurityQuestionsUpdated");
        }
    }
}