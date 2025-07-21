using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace WebLibrary.Pages.Borrow
{
    public class DashboardModel : PageModel
    {
        private readonly IConfiguration _configuration;
        public List<BorrowingBook> BorrowingBooks { get; set; } = new();

        public DashboardModel(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public void OnGet()
        {
            var userId = User.FindFirst("UserId")?.Value;
            if (userId == null) return;

            using var conn = new OracleConnection(_configuration.GetConnectionString("OracleDb"));
            conn.Open();
            using var cmd = new OracleCommand(
                @"SELECT b.title, br.due_date, br.record_id, br.copy_id
                  FROM BorrowRecord br
                  JOIN Copy c ON br.copy_id = c.copy_id
                  JOIN Book b ON c.book_id = b.book_id
                  WHERE br.user_id = :userId AND br.status = 'lending'
                  ORDER BY br.due_date ASC", conn);
            cmd.Parameters.Add("userId", int.Parse(userId));
            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                var dueDate = Convert.ToDateTime(reader["due_date"]);
                var daysLeft = (dueDate - DateTime.Now).Days;
                string status = daysLeft <= 3 ? $"{daysLeft} 天后到期" : "正常";
                BorrowingBooks.Add(new BorrowingBook
                {
                    BookTitle = reader["title"].ToString(),
                    DueDate = dueDate,
                    Status = status,
                    RecordId = Convert.ToInt32(reader["record_id"]),
                    CopyId = Convert.ToInt32(reader["copy_id"])
                });
            }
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

                using var conn = new OracleConnection(_configuration.GetConnectionString("OracleDb"));
                await conn.OpenAsync();

                // 1. 验证借阅记录存在且属于当前用户
                var cmdVerify = new OracleCommand(
                    "SELECT 1 FROM BORROWRECORD WHERE RECORD_ID = :recordId AND USER_ID = :userId AND STATUS = 'lending'", conn);
                cmdVerify.Parameters.Add("recordId", recordId);
                cmdVerify.Parameters.Add("userId", int.Parse(userId));
                var exists = await cmdVerify.ExecuteScalarAsync();
                
                if (exists == null)
                {
                    TempData["ErrorMessage"] = "未找到对应的借阅记录或该记录不属于当前用户。";
                    return RedirectToPage();
                }

                // 2. 更新借阅记录状态为'returned'并设置归还日期
                var cmdUpdateRecord = new OracleCommand(
                    "UPDATE BORROWRECORD SET STATUS = 'returned', RETURN_DATE = :returnDate WHERE RECORD_ID = :recordId", conn);
                cmdUpdateRecord.Parameters.Add("returnDate", DateTime.Now);
                cmdUpdateRecord.Parameters.Add("recordId", recordId);
                await cmdUpdateRecord.ExecuteNonQueryAsync();

                // 3. 更新副本状态为'AVAILABLE'
                var cmdUpdateCopy = new OracleCommand(
                    "UPDATE COPY SET STATUS = 'AVAILABLE' WHERE COPY_ID = :copyId", conn);
                cmdUpdateCopy.Parameters.Add("copyId", copyId);
                await cmdUpdateCopy.ExecuteNonQueryAsync();

                TempData["Message"] = "还书成功！";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"还书失败: {ex.Message}";
            }

            return RedirectToPage();
        }

        public class BorrowingBook
        {
            public string BookTitle { get; set; }
            public DateTime DueDate { get; set; }
            public string Status { get; set; }
            public int RecordId { get; set; }
            public int CopyId { get; set; }
        }
    }
}
