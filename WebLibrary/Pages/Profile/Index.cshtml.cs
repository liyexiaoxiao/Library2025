using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
// Scroll
using Scroll.Models;
using Scroll.Services;
// Account
using Microsoft.AspNetCore.Authorization;
using Oracle.ManagedDataAccess.Client;
using WebLibrary.Pages.Shared.Models;
using DocumentFormat.OpenXml.Spreadsheet;
using WebLibrary.Pages.Shared.Utils;
using DocumentFormat.OpenXml.Drawing.Charts;
using DocumentFormat.OpenXml.EMMA;


namespace WebLibrary.Pages.Profile
{
    using UserType = Decimal;
    using CateNameType = String;

    [Authorize]
    public class ProfileModel : PageModel
    {
        private readonly ICurated _curated;
        private readonly IPreference _preference;
        private readonly ITop _top;
        private readonly IConfiguration _conf;

        // Common
        public UserType uid;
        // Cover
        public Int64 UserBorrowCount { get; set; }
        public Int64 UserCommentCount { get; set; }
        // Recommend
        public List<BookList>? RecommendedBooks { get; set; }
        // History
        public List<BorrowList>? HistoryBooks { get; set; }
        public Dictionary<CateNameType, Int64> InterestCates { get; set; }
        // Reviews

        // Info
        [BindProperty] public User UserInfo { get; set; }
        [BindProperty] public string? NewPassword { get; set; }
        [BindProperty] public string? ConfirmPassword { get; set; }

        public ProfileModel(ICurated curated, IPreference preference, ITop top, IConfiguration conf)
        {
            // Recommend
            _curated = curated;
            _preference = preference;
            _top = top;

            // Info
            _conf = conf;
            UserInfo = new User();
        }

        public void OnGet()
        {
            // Common
            if (!int.TryParse(User.FindFirst("UserId")?.Value, out var userId))
                //return Unauthorized();
                return;
            uid = userId;

            // Info
            UserInfo = GetUserProfile();

            // Recommend
            // RecommendedBooks = _curated.CuratedList(uid);
            RecommendedBooks = _top.TopList();
            HistoryBooks = _preference.History(uid);
            InterestCates = _preference.Interest(uid);
            // Cover
            UserBorrowCount = HistoryBooks.Count;
            UserCommentCount = 233;
            
        }

        // 更新个人信息的AJAX处理器
        public async Task<IActionResult> OnPostUpdateProfileAsync()
        {
            if (!int.TryParse(User.FindFirst("UserId")?.Value, out var userId))
                return Unauthorized();

            // 基本验证
            if (string.IsNullOrWhiteSpace(UserInfo.UserName))
            {
                return BadRequest("用户名不能为空");
            }

            // 唯一性检查
            if (!ValidateUniqueness(userId))
            {
                return BadRequest("用户名、邮箱或手机号已被占用");
            }

            // 更新个人信息
            UpdateUserProfile(userId);
            TempData["SuccessMessage"] = "个人信息更新成功！";
            
            return new OkResult();
        }

        // 更新密码的AJAX处理器
        public async Task<IActionResult> OnPostUpdatePasswordAsync()
        {
            if (!int.TryParse(User.FindFirst("UserId")?.Value, out var userId))
                return Unauthorized();

            // 密码验证
            if (string.IsNullOrWhiteSpace(NewPassword))
            {
                return BadRequest("请输入新密码");
            }

            if (NewPassword.Length < 6)
            {
                return BadRequest("密码长度不能少于6位");
            }

            if (NewPassword != ConfirmPassword)
            {
                return BadRequest("两次密码输入不一致");
            }

            // 更新密码
            UpdatePassword(userId);
            TempData["SuccessMessage"] = "密码更新成功！";
            
            return new OkResult();
        }

        // 兼容原有的POST方法（如果前端还有普通表单提交）
        //public IActionResult OnPost()
        //{
        //    if (!int.TryParse(User.FindFirst("UserId")?.Value, out var userId))
        //        return Unauthorized();

        //    // 密码确认检查
        //    if (!string.IsNullOrWhiteSpace(NewPassword) && NewPassword != ConfirmPassword)
        //    {
        //        ModelState.AddModelError(nameof(NewPassword), "两次输入的密码不一致");
        //        return Page();
        //    }

        //    // 唯一性检查
        //    if (!ValidateUniqueness(userId)) return Page();

        //    // 更新数据库
        //    UpdateUserProfile(userId);
        //    TempData["SuccessMessage"] = "信息更新成功！";
        //    return RedirectToPage();
        //}

        private User GetUserProfile()
        {
            var userId = int.Parse(User.FindFirst("UserId")!.Value);
            using var conn = new OracleConnection(_conf.GetConnectionString("OracleDb"));
            conn.Open();
            using var cmd = new OracleCommand(
                "SELECT user_name, email, phone, user_type, status, credit_score, is_limited " +
                "FROM Users " +
                "WHERE user_id=:id", 
                conn);
            cmd.Parameters.Add("id", userId);
            using var r = cmd.ExecuteReader();
            if (r.Read())
            {
                return new User
                {
                    UserName = r["user_name"].ToString()!,
                    Email = r["email"] == DBNull.Value ? null : r["email"].ToString(),
                    Phone = r["phone"] == DBNull.Value ? null : r["phone"].ToString(),
                    UserType = r["user_type"].ToString()!,
                    Status = r["status"].ToString()!,
                    CreditScore = Convert.ToInt32(r["credit_score"]),
                    IsLimited = Convert.ToBoolean(r["is_limited"])
                };
            }
            else return new User();
        }

        private bool ValidateUniqueness(int userId)
        {
            if (DbUniqueChecker.Exists(_conf, "USER_NAME", UserInfo.UserName, excludeId: userId))
                return false;

            if (!string.IsNullOrWhiteSpace(UserInfo.Email) &&
                DbUniqueChecker.Exists(_conf, "EMAIL", UserInfo.Email, excludeId: userId))
                return false;

            if (!string.IsNullOrWhiteSpace(UserInfo.Phone) &&
                DbUniqueChecker.Exists(_conf, "PHONE", UserInfo.Phone, excludeId: userId))
                return false;

            return true;
        }

        private void UpdateUserProfile(int userId)
        {
            using var conn = new OracleConnection(_conf.GetConnectionString("OracleDb"));
            conn.Open();

            using var cmd = new OracleCommand(
                "UPDATE Users " +
                "SET " +
                "user_name = :un, " +
                "email = :em, " +
                "phone = :ph " +
                "WHERE user_id = :id", 
                conn);
            cmd.BindByName = true;
            cmd.Parameters.Add("un", UserInfo.UserName);
            cmd.Parameters.Add("em", string.IsNullOrWhiteSpace(UserInfo.Email) ? DBNull.Value : UserInfo.Email);
            cmd.Parameters.Add("ph", string.IsNullOrWhiteSpace(UserInfo.Phone) ? DBNull.Value : UserInfo.Phone);
            cmd.Parameters.Add("id", userId);

            cmd.ExecuteNonQuery();
        }

        private void UpdatePassword(int userId)
        {
            using var conn = new OracleConnection(_conf.GetConnectionString("OracleDb"));
            conn.Open();

            using var cmd = new OracleCommand(
                "UPDATE Users SET password = :pw WHERE user_id = :id", conn);
            cmd.BindByName = true;
            cmd.Parameters.Add("pw", PasswordHelper.HashPassword(NewPassword!));
            cmd.Parameters.Add("id", userId);

            cmd.ExecuteNonQuery();
        }
    }
}
