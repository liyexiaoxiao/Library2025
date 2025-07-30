using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Oracle.ManagedDataAccess.Client;
using System.Data;
using WebLibrary.Pages.Shared.Utils;
using Microsoft.Extensions.Configuration;


namespace WebLibrary.Pages.Admin
{
    [Authorize(Roles = "管理员")]
    public class UserManagementModel : PageModel
    {
        private readonly IConfiguration _config;
        public UserManagementModel(IConfiguration config) => _config = config;
        public List<UserInfo> Users { get; set; } = new List<UserInfo>();

        public int CurrentPage { get; set; } = 1;
        public int TotalPages { get; set; } = 1;
        public int PageSize { get; set; } = 10;

        [BindProperty(SupportsGet = true)]
        public string? SearchTerm { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? UserTypeFilter { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? StatusFilter { get; set; }

        public class UserInfo
        {
            public int UserId { get; set; }
            public string UserName { get; set; } = "";
            public string Email { get; set; } = "";
            public string UserType { get; set; } = "学生";
            public bool IsActive { get; set; } = true;
            public int CreditScore { get; set; } = 100;
        }
        [BindProperty]
        public int UserId { get; set; }

        [BindProperty]
        public bool ForceChange { get; set; } = true;
        public void OnGet(int page = 1)
        {
            CurrentPage = page;
            LoadUsers();
        }

        private void LoadUsers()
        {
            using var conn = new OracleConnection(_config.GetConnectionString("OracleDb"));
            conn.Open();

            // 构建基础查询
            string baseQuery = @"
                SELECT UserId, UserName, Email, UserType, Status, CreditScore
                FROM Users 
                WHERE 1=1";

            if (!string.IsNullOrEmpty(SearchTerm))
            {
                baseQuery += " AND (LOWER(UserName) LIKE :search OR LOWER(Email) LIKE :search)";
            }
            if (!string.IsNullOrEmpty(UserTypeFilter))
            {
                baseQuery += " AND UserType = :userType";
            }

            if (!string.IsNullOrEmpty(StatusFilter))
            {
                baseQuery += " AND Status = :isActive";
            }

            var countCmd = new OracleCommand($"SELECT COUNT(*) FROM ({baseQuery})", conn);
            AddParameters(countCmd);
            int totalCount = Convert.ToInt32(countCmd.ExecuteScalar());

            TotalPages = (int)Math.Ceiling(totalCount / (double)PageSize);
            CurrentPage = Math.Clamp(CurrentPage, 1, TotalPages);
            int offset = (CurrentPage - 1) * PageSize;

            string pagedQuery = $@"
                SELECT * 
                FROM (
                    SELECT a.*, ROWNUM rnum 
                    FROM ({baseQuery} ORDER BY user_id) a 
                    WHERE ROWNUM <= :endRow
                ) 
                WHERE rnum > :startRow";

            using var cmd = new OracleCommand(pagedQuery, conn);
            AddParameters(cmd);
            cmd.Parameters.Add("endRow", offset + PageSize);
            cmd.Parameters.Add("startRow", offset);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                Users.Add(new UserInfo
                {
                    UserId = reader.GetInt32(0),
                    UserName = reader.GetString(1),
                    Email = reader.GetString(2),
                    UserType = reader.GetString(3),
                    IsActive = reader.GetString(4) == "启用",
                    CreditScore = reader.GetInt32(5),
                });
            }
        }

        private void AddParameters(OracleCommand cmd)
        {
            if (!string.IsNullOrEmpty(SearchTerm))
                    {
                cmd.Parameters.Add("search", $"%{SearchTerm.ToLower()}%");
            }

            if (!string.IsNullOrEmpty(UserTypeFilter))
            {
                cmd.Parameters.Add("userType", UserTypeFilter);
        }

            if (!string.IsNullOrEmpty(StatusFilter))
            {
                cmd.Parameters.Add("isActive", StatusFilter == "active" ? "启用" : "禁用");
            }
        }
        public IActionResult OnPostResetPassword()
        {
            // 获取当前管理员ID
            var adminId = User.FindFirst("UserId")?.Value;
            if (adminId == null)
        {
                TempData["ErrorMessage"] = "管理员身份验证失败";
                return RedirectToPage();
            }

            // 生成随机密码
            string newPassword = GenerateRandomPassword();

            using var conn = new OracleConnection(_config.GetConnectionString("OracleDb"));
            conn.Open();

            using var transaction = conn.BeginTransaction();
            try
            {
                // 更新用户密码
                var updateCmd = new OracleCommand(
                    "UPDATE Users SET password = :pwd" +
                    "WHERE user_id = :id", conn);
                updateCmd.Parameters.Add("pwd", PasswordHelper.HashPassword(newPassword));
                updateCmd.Parameters.Add("id", UserId);
                updateCmd.ExecuteNonQuery();

                transaction.Commit();

                // 获取用户名用于显示
                var nameCmd = new OracleCommand(
                    "SELECT user_name FROM Users WHERE user_id = :id", conn);
                nameCmd.Parameters.Add("id", UserId);
                string userName = nameCmd.ExecuteScalar()?.ToString() ?? "用户";

                TempData["SuccessMessage"] = $"用户 {userName} 的密码已重置！新密码为: <strong>{newPassword}</strong>。请告知用户及时修改密码。";
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                TempData["ErrorMessage"] = $"密码重置失败: {ex.Message}";
            }

            return RedirectToPage();
        }

        private string GenerateRandomPassword()
        {
            const string chars = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz23456789!@#$%^&*";
            var rng = new Random();
            return new string(Enumerable.Repeat(chars, 10)
                .Select(s => s[rng.Next(s.Length)]).ToArray());
        }

        public IActionResult OnPostbanUser(int userId)
        {
            var adminId = User.FindFirst("UserId")?.Value;
            if (adminId == null)
            {
                TempData["ErrorMessage"] = "管理员身份验证失败";
                return RedirectToPage();
            }

            using var conn = new OracleConnection(_config.GetConnectionString("OracleDb"));
            conn.Open();

            try
            {
                // 更新用户状态
                var cmd = new OracleCommand(
                    "UPDATE Users SET Status = :status WHERE UserId = :id", conn);
                cmd.Parameters.Add("status", "禁用");
                cmd.Parameters.Add("id", userId);
                cmd.ExecuteNonQuery();
                TempData["SuccessMessage"] = $"用户状态已禁用";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"状态更新失败: {ex.Message}";
            }
            return RedirectToPage();
        }
    }
}