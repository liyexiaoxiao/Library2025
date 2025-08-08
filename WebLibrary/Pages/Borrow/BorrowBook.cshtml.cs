using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using WebLibrary.Pages.Shared.Models;
using WebLibrary.Pages.Shared.Utils;

namespace WebLibrary.Pages.Borrow
{
    public class BorrowBookModel : PageModel
    {
        private readonly IConfiguration _c;
        public BorrowBookModel(IConfiguration c) => _c = c;

        [BindProperty] public string BookISBN { get; set; } = "";
        public void OnGet()
        {
        }

        public void OnPost()
        {
            if (!string.IsNullOrEmpty(BookISBN))
            {
                using var conn = new Oracle.ManagedDataAccess.Client.OracleConnection(_c.GetConnectionString("OracleDb"));
                conn.Open();

                using var cmd_find_largest_record_id = new Oracle.ManagedDataAccess.Client.OracleCommand(
                    "SELECT MAX(RECORD_ID) FROM BORROWRECORD", conn);
                var largestRecordId = cmd_find_largest_record_id.ExecuteScalar();
                var newRecordId = largestRecordId != DBNull.Value ? Convert.ToInt32(largestRecordId) + 1 : 1;
                var userId = User.FindFirst("UserId")?.Value;
                using var cmdCheckLimit = new Oracle.ManagedDataAccess.Client.OracleCommand(
                    "SELECT is_limited FROM users WHERE user_id = :userId", conn
                    );
                cmdCheckLimit.Parameters.Add("userId", userId);
                var isLimited = cmdCheckLimit.ExecuteScalar();
                if (isLimited != null && Convert.ToInt32(isLimited) == 1)
                {
                    TempData["ErrorMessage"] = "您的账户当前处于限制状态，无法借阅。";
                    return;
                }

                var borrowDate = DateTime.Now;


                //var dueDate = DateTime.Now.AddDays(30); // Borrow for 30 days

                // 1. 获取角色（英文）
                string role = User.FindFirst(ClaimTypes.Role)?.Value
              ?? throw new Exception("未找到角色信息");

                // 2. 获取用户请求的借阅天数（例如从表单或默认）
                //int requestedDays = 0;  // 示例：用户请求借30天（你可以改为来自表单）

                // 3. 获取用户信用分（从数据库或 Claims）
                string? creditStr = User.FindFirst("CreditScore")?.Value;
                int creditScore = string.IsNullOrEmpty(creditStr) ? 60 : int.Parse(creditStr);

                Console.WriteLine($"Role: {role}, CreditScore: {creditScore}");

                // 4. 调用 BorrowRuleCalculator 计算最终天数
                int finalDays = BorrowRuleCalculator.CalculateBorrowDays(role, creditScore, _c);

                // 5. 得到最终归还日期
                var dueDate = DateTime.Now.AddDays(finalDays);



                var lastFinedDate = DateTime.Now; // Default to now, can be updated later if needed
                var status = "lending";
                var renewTimes = 0;
                using var cmd_find_book_id = new Oracle.ManagedDataAccess.Client.OracleCommand(
                    "SELECT BOOK_ID FROM BOOK WHERE ISBN = :isbn", conn);
                cmd_find_book_id.Parameters.Add("isbn", BookISBN);
                var bookId = cmd_find_book_id.ExecuteScalar();
                using var cmd_find_available_copy = new Oracle.ManagedDataAccess.Client.OracleCommand(
                    "SELECT COPY_ID FROM COPY WHERE BOOK_ID = :bookId AND STATUS = 'AVAILABLE' AND rownum = 1", conn);
                cmd_find_available_copy.Parameters.Add("bookId", bookId);
                var copyId = cmd_find_available_copy.ExecuteScalar();

                if (copyId != null) // 更新BORROWRECORD表、COPY表和 BOOK表
                {
                    using var cmd_insert_record = new Oracle.ManagedDataAccess.Client.OracleCommand(
                        "INSERT INTO BORROWRECORD (RECORD_ID, USER_ID, COPY_ID, BORROW_DATE, DUE_DATE, LAST_FINED_DATE, STATUS, RENEW_TIMES) " +
                        "VALUES (:recordId, :userId, :copyId, :borrowDate, :dueDate, :lastFinedDate, :status, :renewTimes)", conn);
                    cmd_insert_record.Parameters.Add("recordId", newRecordId);
                    cmd_insert_record.Parameters.Add("userId", int.Parse(userId!));
                    cmd_insert_record.Parameters.Add("copyId", int.Parse(copyId.ToString()!));
                    cmd_insert_record.Parameters.Add("borrowDate", borrowDate);
                    cmd_insert_record.Parameters.Add("dueDate", dueDate);
                    cmd_insert_record.Parameters.Add("lastFinedDate", lastFinedDate);
                    cmd_insert_record.Parameters.Add("status", status);
                    cmd_insert_record.Parameters.Add("renewTimes", renewTimes);
                    cmd_insert_record.ExecuteNonQuery();
                    using var cmd_update_copy_status = new Oracle.ManagedDataAccess.Client.OracleCommand(
                        "UPDATE COPY SET status = 'BORROWED' WHERE copy_id = :copyId", conn);
                    cmd_update_copy_status.Parameters.Add("copyId", int.Parse(copyId.ToString()!));
                    cmd_update_copy_status.ExecuteNonQuery();
                    //using var com_update_available_copy = new Oracle.ManagedDataAccess.Client.OracleCommand(
                    //    "UPDATE BOOK SET AVAILABLE_COPIES = AVAILABLE_COPIES - 1 WHERE BOOK_ID = :bookId", conn);
                    //com_update_available_copy.Parameters.Add("bookId", int.Parse(bookId.ToString()!));
                    //com_update_available_copy.ExecuteNonQuery();
                    
                    //更新borrow_count
                    using var cmd_update_borrow_count = new Oracle.ManagedDataAccess.Client.OracleCommand(
                        "UPDATE BOOK SET BORROW_COUNT = NVL(BORROW_COUNT, 0) + 1 WHERE BOOK_ID = :bookId", conn);
                    cmd_update_borrow_count.Parameters.Add("bookId", bookId);
                    cmd_update_borrow_count.ExecuteNonQuery();

                    TempData["Message"] = "借阅成功！请在规定时间内归还或续借。";
                }
                else
                {
                    TempData["ErrorMessage"] = "该图书当前没有可借阅的副本，请稍后再试或选择其他图书。";
                }
            }
            else
            {
                TempData["ErrorMessage"] = "请输入有效的ISBN号。";
            }
        }
    }
}
