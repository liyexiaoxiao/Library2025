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
			if(reader.Read())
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
			using var conn = new OracleConnection(_c.GetConnectionString("OracleDb"));
			conn.Open();
			using var CheckCmd = new OracleCommand(
				"SELECT COUNT(*) FROM user_answers WHERE user_id = :id", conn);
			var exists = Convert.ToInt32(CheckCmd.ExecuteScalar()) > 0;
			OracleCommand updateCmd;
		
			return Page();//暂时加了个
		}
    }
}
