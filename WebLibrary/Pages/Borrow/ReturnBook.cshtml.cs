using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Oracle.ManagedDataAccess.Client;

namespace WebLibrary.Pages.Borrow
{
    public class ReturnBookModel : PageModel
    {
        private readonly IConfiguration _c;
        public ReturnBookModel(IConfiguration c) => _c = c;
        public List<BorrowingBook> BorrowingBooks { get; set; } = new();

        public void OnGet()
        {
            var userId = User.FindFirst("UserId")?.Value;
            if (userId == null) return;
            using var conn = new Oracle.ManagedDataAccess.Client.OracleConnection(_c.GetConnectionString("OracleDb"));
            conn.Open();

            using var cmd_update_record = new OracleCommand(
                "UPDATE BORROWRECORD SET LAST_FINED_DATE = DUE_DATE WHERE LAST_FINED_DATE is NULL", conn);
            cmd_update_record.ExecuteNonQuery();

            using var cmd = new OracleCommand(
                @"SELECT b.title, br.due_date, br.record_id, br.copy_id
                  FROM BorrowRecord br
                  JOIN Copy c ON br.copy_id = c.copy_id
                  JOIN Book b ON c.book_id = b.book_id
                  WHERE br.user_id = :userId AND (br.status = 'lending' OR br.status = 'fined')
                  ORDER BY br.due_date ASC", conn);
            cmd.Parameters.Add("userId", int.Parse(userId));
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var dueDate = Convert.ToDateTime(reader["due_date"]);
                var daysLeft = (dueDate - DateTime.Now).Days;
                string status = daysLeft <= 3 ? $"{daysLeft} 天后到期" : "正常";
                if (daysLeft < 0)
                {
                    status = "逾期";
                }
                else if (daysLeft == 0)
                {
                    status = "今天到期";
                }
                BorrowingBooks.Add(new BorrowingBook
                {
                    BookTitle = reader["title"].ToString(),
                    DueDate = dueDate,
                    Delay = DateTime.Now - dueDate > TimeSpan.Zero ? DateTime.Now - dueDate : TimeSpan.Zero,
                    Status = status,
                    RecordId = Convert.ToInt32(reader["record_id"]),
                    CopyId = Convert.ToInt32(reader["copy_id"]),
                    Fine = CalculateFine(Convert.ToInt32(reader["copy_id"])),
                });
            }
            conn.Close();
        }

        public async Task<IActionResult> OnPostReturnAsync(int recordId, int copyId)
        {
            try
            {
                var userId = User.FindFirst("UserId")?.Value;
                if (userId == null)
                {
                    TempData["ErrorMessage"] = "用户未登录。";
                    return RedirectToPage();
                }

                using var conn = new Oracle.ManagedDataAccess.Client.OracleConnection(_c.GetConnectionString("OracleDb"));
                await conn.OpenAsync();

                // 1. 验证借阅记录存在且属于当前用户
                var cmdVerify = new OracleCommand(
                    "SELECT 1 FROM BORROWRECORD WHERE RECORD_ID = :recordId AND USER_ID = :userId AND (STATUS = 'lending' OR STATUS = 'fined')", conn);
                cmdVerify.Parameters.Add("recordId", recordId);
                cmdVerify.Parameters.Add("userId", int.Parse(userId));
                var exists = await cmdVerify.ExecuteScalarAsync();

                if (exists == null)
                {
                    TempData["ErrorMessage"] = "未找到对应的借阅记录或该记录不属于当前用户。";
                    return RedirectToPage();
                }

                //检查是否有罚款需要支付
                if (CalculateFine(copyId) > 0)
                {
                    TempData["ErrorMessage"] = $"请先支付罚款{CalculateFine(copyId)}元后再归还图书。";
                    return RedirectToPage();
                }

                // 2. 更新借阅记录状态为'RETURNED'并设置归还日期
                var cmdUpdateRecord = new OracleCommand(
                    "UPDATE BORROWRECORD SET STATUS = 'RETURNED', RETURN_DATE = :returnDate WHERE RECORD_ID = :recordId", conn);
                cmdUpdateRecord.Parameters.Add("returnDate", DateTime.Now);
                cmdUpdateRecord.Parameters.Add("recordId", recordId);
                await cmdUpdateRecord.ExecuteNonQueryAsync();

                // 3. 更新副本状态为'AVAILABLE'
                var cmdUpdateCopy = new OracleCommand(
                    "UPDATE COPY SET STATUS = 'AVAILABLE' WHERE COPY_ID = :copyId", conn);
                cmdUpdateCopy.Parameters.Add("copyId", copyId);
                await cmdUpdateCopy.ExecuteNonQueryAsync();

                /*// 4. 更新图书的可用副本数 现在由trigger自动处理
                var cmdUpdateAvailableCopy = new OracleCommand(
                    "UPDATE BOOK SET AVAILABLE_COPIES = AVAILABLE_COPIES + 1 WHERE BOOK_ID = (SELECT BOOK_ID FROM COPY WHERE COPY_ID = :copyId)", conn);
                cmdUpdateAvailableCopy.Parameters.Add("copyId", copyId);
                await cmdUpdateAvailableCopy.ExecuteNonQueryAsync();*/

                TempData["Message"] = "还书成功！";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"还书失败：{ex.Message}";
            }
            return RedirectToPage();
        }

        public IActionResult OnPostPayFine(int copyId, int fine)
        {
            try
            {
                var userId = User.FindFirst("UserId")?.Value;
                if (userId == null)
                {
                    TempData["ErrorMessage"] = "用户未登录。";
                    return RedirectToPage();
                }
                if (CalculateFine(copyId) <= 0)
                {
                    TempData["ErrorMessage"] = "没有罚款需要支付。";
                    return RedirectToPage();
                }
                using var conn = new Oracle.ManagedDataAccess.Client.OracleConnection(_c.GetConnectionString("OracleDb"));
                conn.Open();

                var cmd_update_old_record = new Oracle.ManagedDataAccess.Client.OracleCommand(
                    "UPDATE BORROWRECORD SET LAST_FINED_DATE = :nowDate WHERE COPY_ID = :copyId AND STATUS = 'lending'", conn);
                cmd_update_old_record.Parameters.Add("nowDate", DateTime.Now);
                cmd_update_old_record.Parameters.Add("copyId", copyId);
                cmd_update_old_record.ExecuteNonQuery();

                conn.Close();

                TempData["Message"] = "支付罚款成功！请尽快归还图书";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"支付罚款失败：{ex.Message}";
            }
            return RedirectToPage();
        }
        private int CalculateFine(int copy_id)
        {
            using var conn = new Oracle.ManagedDataAccess.Client.OracleConnection(_c.GetConnectionString("OracleDb"));
            conn.Open();

            using var cmd_get_last_fined_date = new Oracle.ManagedDataAccess.Client.OracleCommand(
                "SELECT LAST_FINED_DATE, DUE_DATE FROM BORROWRECORD WHERE COPY_ID = :copy_id AND STATUS = 'lending'", conn);
            cmd_get_last_fined_date.Parameters.Add("copy_id", copy_id);

            using var reader = cmd_get_last_fined_date.ExecuteReader();
            DateTime lastFinedDate = DateTime.MinValue;
            DateTime dueDate = DateTime.MinValue;
            if (reader.Read())
            {
                lastFinedDate = reader.GetDateTime(0);
                dueDate = reader.GetDateTime(1);
            }
            else
            {
                conn.Close();
                return 0;
            }
            if (lastFinedDate == DateTime.MinValue || lastFinedDate <= dueDate)
            {
                lastFinedDate = dueDate; // 如果没有罚款记录，使用到期日作为最后罚款日期
            }
            var delayedDate = DateTime.Now - lastFinedDate - TimeSpan.FromDays(1);
            conn.Close();
            if (delayedDate.TotalDays <= 0) return 0; // 没有逾期
            int fine = (int)Math.Ceiling(delayedDate.TotalDays) * 1; // 每天1元
            return fine;
        }

        public class BorrowingBook
        {
            public string BookTitle { get; set; }
            public DateTime DueDate { get; set; }
            public TimeSpan Delay { get; set; }
            public string Status { get; set; }
            public int RecordId { get; set; }
            public int CopyId { get; set; }
            public int Fine { get; set; } = 0;
        }
    }
}
