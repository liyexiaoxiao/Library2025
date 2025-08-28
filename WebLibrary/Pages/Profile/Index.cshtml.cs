using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
// Scroll
using Scroll.Models;
using Scroll.Services;
// Account
using Oracle.ManagedDataAccess.Client;
using WebLibrary.Pages.Shared.Models;
using DocumentFormat.OpenXml.Spreadsheet;
using WebLibrary.Pages.Shared.Utils;

namespace WebLibrary.Pages
{
    using UserType = Decimal;

    public class ProfileModel : PageModel
    {
        // Recommend
        private readonly ICurated _curated;
        private readonly IPreference _preference;
        private readonly ITop _top;
        public List<BookList>? RecommendedBooks { get; set; }
        public Int64 UserBorrowCount { get; set; }
        public Int64 UserCommentCount { get; set; }

        // Info
        private readonly IConfiguration _conf;
        [BindProperty] public User UserInfo { get; set; }
        [BindProperty] public string UserName { get; set; } = "";
        [BindProperty] public string? Email { get; set; }
        [BindProperty] public string? Phone { get; set; }
        [BindProperty] public string? NewPassword { get; set; }
        [BindProperty] public string? ConfirmPassword { get; set; }
        
        public ProfileModel(ICurated curated, IPreference preference, ITop top, IConfiguration conf)
        {
            // Scroll
            _curated = curated;
            _preference = preference;
            _top = top;

            // Info
            _conf = conf;
        }

        public void OnGet()
        {
            UserInfo = getUserInfo();



            // RecommendedBooks = _curated.CuratedList(UserInfo.UserId);
            RecommendedBooks = _top.TopList();

            UserBorrowCount = _preference.History(UserInfo.UserId).Count;
            UserCommentCount = 233;
        }

        private User getUserInfo()
        {
            var userId = User.FindFirst("UserId")?.Value;
            using var conn = new OracleConnection(_conf.GetConnectionString("OracleDb"));
            conn.Open();
            using var cmd = new OracleCommand("SELECT * FROM Users WHERE user_id=:id", conn);
            cmd.Parameters.Add("id", int.Parse(userId!));
            using var r = cmd.ExecuteReader();
            if (r.Read())
            {
                return new User
                {
                    UserName = r["user_name"].ToString()!,
                    Email = r["email"].ToString()!,
                    Phone = r["phone"].ToString()!,
                    UserType = r["user_type"].ToString()!,
                    Status = r["status"].ToString()!,
                    CreditScore = Convert.ToInt32(r["credit_score"]),
                    IsLimited = Convert.ToBoolean(r["is_limited"])
                };
            }
            else return new User();
        }

        // 主要的OnPost方法
        public async Task<IActionResult> OnPostAsync()
        {
            // 1. 获取用户ID并验证
            if (!TryGetCurrentUserId(out var userId))
                return Unauthorized();

            // 2. 验证输入数据
            if (!ValidateInput())
                return Page();

            // 3. 检查数据唯一性
            if (!await ValidateUniquenessAsync(userId))
                return Page();

            // 4. 分别处理用户信息和密码更新
            var hasProfileChanges = HasProfileChanges();
            var hasPasswordChange = !string.IsNullOrWhiteSpace(NewPassword);

            using var conn = new OracleConnection(_conf.GetConnectionString("OracleDb"));
            await conn.OpenAsync();
            using var transaction = conn.BeginTransaction();

            try
            {
                // 更新基本信息
                if (hasProfileChanges)
                    await UpdateUserProfileAsync(conn, transaction, userId);

                // 更新密码
                if (hasPasswordChange)
                    await UpdateUserPasswordAsync(conn, transaction, userId);

                transaction.Commit();

                // 根据更新内容返回不同的成功消息
                if (hasProfileChanges && hasPasswordChange)
                    TempData["SuccessMessage"] = "个人信息和密码更新成功";
                else if (hasProfileChanges)
                    TempData["SuccessMessage"] = "个人信息更新成功";
                else if (hasPasswordChange)
                    TempData["SuccessMessage"] = "密码更新成功";

                return RedirectToPage("/Account/Profile");
            }
            catch
            {
                transaction.Rollback();
                throw;
            }
        }

        // 单独的更新密码方法
        public async Task<IActionResult> OnPostUpdatePasswordAsync()
        {
            if (!TryGetCurrentUserId(out var userId))
                return Unauthorized();

            // 只验证密码相关字段
            if (!ValidatePasswordInput())
                return Page();

            try
            {
                using var conn = new OracleConnection(_conf.GetConnectionString("OracleDb"));
                await conn.OpenAsync();
                using var transaction = conn.BeginTransaction();

                try
                {
                    await UpdateUserPasswordAsync(conn, transaction, userId);
                    transaction.Commit();
                    
                    TempData["SuccessMessage"] = "密码更新成功";
                    return RedirectToPage("/Account/Profile");
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
            catch (Exception ex)
            {
                // _logger.LogError(ex, "更新密码失败，用户ID: {UserId}", userId);
                ModelState.AddModelError("", "密码更新失败，请稍后重试");
                return Page();
            }
        }

        // 单独的更新个人信息方法
        public async Task<IActionResult> OnPostUpdateProfileAsync()
        {
            if (!TryGetCurrentUserId(out var userId))
                return Unauthorized();

            // 只验证个人信息字段
            if (!ValidateProfileInput())
                return Page();

            // 检查唯一性
            if (!await ValidateUniquenessAsync(userId))
                return Page();

            try
            {
                using var conn = new OracleConnection(_conf.GetConnectionString("OracleDb"));
                await conn.OpenAsync();
                using var transaction = conn.BeginTransaction();

                try
                {
                    await UpdateUserProfileAsync(conn, transaction, userId);
                    transaction.Commit();
                    
                    TempData["SuccessMessage"] = "个人信息更新成功";
                    return RedirectToPage("/Account/Profile");
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }
            catch (Exception ex)
            {
                // _logger.LogError(ex, "更新个人信息失败，用户ID: {UserId}", userId);
                ModelState.AddModelError("", "个人信息更新失败，请稍后重试");
                return Page();
            }
        }

        private bool TryGetCurrentUserId(out int userId)
        {
            var userIdStr = User.FindFirst("UserId")?.Value;
            return int.TryParse(userIdStr, out userId);
        }

        private bool HasProfileChanges()
        {
            // 这里可以添加逻辑来检查是否有实际的个人信息变更
            // 比如与数据库中的当前值比较
            return !string.IsNullOrWhiteSpace(UserName) || 
                Email != null || 
                Phone != null;
        }

        private bool ValidateInput()
        {
            return ValidateProfileInput() && ValidatePasswordInput();
        }

        private bool ValidateProfileInput()
        {
            var isValid = true;

            // 验证用户名
            if (string.IsNullOrWhiteSpace(UserName))
            {
                ModelState.AddModelError(nameof(UserName), "用户名不能为空");
                isValid = false;
            }

            // 验证邮箱格式
            if (!string.IsNullOrWhiteSpace(Email))
            {
                var emailRegex = new System.Text.RegularExpressions.Regex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$");
                if (!emailRegex.IsMatch(Email))
                {
                    ModelState.AddModelError(nameof(Email), "邮箱格式不正确");
                    isValid = false;
                }
            }

            // 验证手机号格式
            if (!string.IsNullOrWhiteSpace(Phone))
            {
                var phoneRegex = new System.Text.RegularExpressions.Regex(@"^1[3-9]\d{9}$");
                if (!phoneRegex.IsMatch(Phone))
                {
                    ModelState.AddModelError(nameof(Phone), "手机号格式不正确");
                    isValid = false;
                }
            }

            return isValid;
        }

        private bool ValidatePasswordInput()
        {
            var isValid = true;

            // 只有在输入了新密码时才进行验证
            if (!string.IsNullOrWhiteSpace(NewPassword))
            {
                if (NewPassword != ConfirmPassword)
                {
                    ModelState.AddModelError(nameof(NewPassword), "两次新密码不一致");
                    isValid = false;
                }

                if (NewPassword.Length < 6)
                {
                    ModelState.AddModelError(nameof(NewPassword), "密码长度不能少于6位");
                    isValid = false;
                }

                // 可以添加更多密码强度验证
                if (!HasValidPasswordComplexity(NewPassword))
                {
                    ModelState.AddModelError(nameof(NewPassword), "密码必须包含字母和数字");
                    isValid = false;
                }
            }

            return isValid;
        }

        private bool HasValidPasswordComplexity(string password)
        {
            return System.Text.RegularExpressions.Regex.IsMatch(password, @"^(?=.*[A-Za-z])(?=.*\d)");
        }

        private async Task<bool> ValidateUniquenessAsync(int userId)
        {
            var validationTasks = new List<Task<(bool exists, string field, string message)>>();

            // 并行检查唯一性
            validationTasks.Add(CheckFieldUniquenessAsync("USER_NAME", UserName, userId, nameof(UserName), "用户名已被占用"));
            
            if (!string.IsNullOrWhiteSpace(Email))
            {
                validationTasks.Add(CheckFieldUniquenessAsync("EMAIL", Email, userId, nameof(Email), "邮箱已被占用"));
            }
            
            if (!string.IsNullOrWhiteSpace(Phone))
            {
                validationTasks.Add(CheckFieldUniquenessAsync("PHONE", Phone, userId, nameof(Phone), "手机号已被占用"));
            }

            var results = await Task.WhenAll(validationTasks);
            var isValid = true;

            foreach (var (exists, field, message) in results)
            {
                if (exists)
                {
                    ModelState.AddModelError(field, message);
                    isValid = false;
                }
            }

            return isValid;
        }

        private async Task<(bool exists, string field, string message)> CheckFieldUniquenessAsync(
            string columnName, string value, int excludeId, string fieldName, string errorMessage)
        {
            var exists = await Task.Run(() => DbUniqueChecker.Exists(_conf, columnName, value, excludeId: excludeId));
            return (exists, fieldName, errorMessage);
        }

        private async Task UpdateUserProfileAsync(OracleConnection conn, OracleTransaction transaction, int userId)
        {
            var sql = @"UPDATE Users 
                        SET user_name = :un, 
                            email = :em, 
                            phone = :ph,
                            updated_at = SYSDATE
                        WHERE user_id = :id";

            using var cmd = new OracleCommand(sql, conn) { BindByName = true, Transaction = transaction };
            
            cmd.Parameters.Add("un", OracleDbType.Varchar2).Value = UserName;
            cmd.Parameters.Add("em", OracleDbType.Varchar2).Value = string.IsNullOrWhiteSpace(Email) ? DBNull.Value : Email;
            cmd.Parameters.Add("ph", OracleDbType.Varchar2).Value = string.IsNullOrWhiteSpace(Phone) ? DBNull.Value : Phone;
            cmd.Parameters.Add("id", OracleDbType.Int32).Value = userId;

            await cmd.ExecuteNonQueryAsync();
        }

        private async Task UpdateUserPasswordAsync(OracleConnection conn, OracleTransaction transaction, int userId)
        {
            var sql = @"UPDATE Users 
                        SET password = :pw,
                            password_updated_at = SYSDATE
                        WHERE user_id = :id";

            using var cmd = new OracleCommand(sql, conn) { BindByName = true, Transaction = transaction };
            
            cmd.Parameters.Add("pw", OracleDbType.Varchar2).Value = PasswordHelper.HashPassword(NewPassword!);
            cmd.Parameters.Add("id", OracleDbType.Int32).Value = userId;

            await cmd.ExecuteNonQueryAsync();

            // 密码更新后可以记录日志
            await LogPasswordChangeAsync(conn, transaction, userId);
        }

        private async Task LogPasswordChangeAsync(OracleConnection conn, OracleTransaction transaction, int userId)
        {
            var sql = @"INSERT INTO UserPasswordLog (user_id, changed_at, ip_address) 
                        VALUES (:uid, SYSDATE, :ip)";
            
            using var cmd = new OracleCommand(sql, conn) { BindByName = true, Transaction = transaction };
            
            cmd.Parameters.Add("uid", OracleDbType.Int32).Value = userId;
            cmd.Parameters.Add("ip", OracleDbType.Varchar2).Value = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "";

            await cmd.ExecuteNonQueryAsync();
        }
    }
}
