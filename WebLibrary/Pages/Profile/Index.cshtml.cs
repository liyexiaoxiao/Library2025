using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
// Scroll
using Scroll.Models;
using Scroll.Services;
// Account
using Oracle.ManagedDataAccess.Client;
using WebLibrary.Pages.Shared.Models;

namespace WebLibrary.Pages
{
    using UserType = Decimal;

    public class ProfileModel : PageModel
    {
        // Scroll
        private readonly ICurated _curated;
        private readonly IPreference _preference;
        private readonly ITop _top;
        public List<BookList>? RecommendedBooks { get; set; }
        public Int64 UserBorrowCount { get; set; }
        public Int64 UserCommentCount { get; set; }

        // Account
        private readonly IConfiguration _conf;
        public User UserInfo { get; set; }
        
        public ProfileModel(ICurated curated, IPreference preference, ITop top, IConfiguration conf)
        {
            // Scroll
            _curated = curated;
            _preference = preference;
            _top = top;

            // Account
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

        // Acount
        public User getUserInfo()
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
    }
}
