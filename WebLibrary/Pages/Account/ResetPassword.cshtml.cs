using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Oracle.ManagedDataAccess.Client;

namespace WebLibrary.Pages.Account
{
    public class ResetPasswordModel : PageModel
    {
        private readonly IConfiguration _config;
        [BindProperty] public int UserId { get; set; }
        [BindProperty] public string NewPassword { get; set; }
        [BindProperty] public string ConfirmPassword { get; set; }
        public void OnGet()
        {
			UserId = HttpContext.Session.GetInt32("ResetUserId") ?? 0;
		}

        public async Task<IActionResult> OnPostAsync()
        {
            if(NewPassword != ConfirmPassword)
            {
                ModelState.AddModelError("", "两次输入的密码不一致");
                return Page();
            }
            using var conn = new OracleConnection(_config.GetConnectionString("OracleDb"));
        }
    }
}
