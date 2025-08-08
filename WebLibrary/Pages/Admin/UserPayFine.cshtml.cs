using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Oracle.ManagedDataAccess.Client;

namespace WebLibrary.Pages.Admin
{
    public class UserPayFineModel : PageModel
    {
        private readonly IConfiguration _c;
        public UserPayFineModel(IConfiguration c) => _c = c;
        
        [BindProperty]
        public string SearchUserId { get; set; } = "";
        
        [BindProperty]
        public string SearchUserName { get; set; } = "";
        
        [BindProperty]
        public int CurrentUserId { get; set; } = 0;
        
        public List<UserBorrowingBook> UserBorrowingBooks { get; set; } = new();
        public UserInfo? SelectedUser { get; set; }

        public void OnGet()
        {
            // Empty on initial load
        }

        public async Task<IActionResult> OnPostSearchUserAsync()
        {
            try
            {
                if (string.IsNullOrWhiteSpace(SearchUserId) && string.IsNullOrWhiteSpace(SearchUserName))
                {
                    TempData["ErrorMessage"] = "请输入用户ID或用户名进行搜索";
                    return Page();
                }

                using var conn = new OracleConnection(_c.GetConnectionString("OracleDb"));
                await conn.OpenAsync();

                // Search for user
                string userQuery;
                OracleCommand userCmd;
                
                if (!string.IsNullOrWhiteSpace(SearchUserId))
                {
                    userQuery = "SELECT USER_ID, USER_NAME, EMAIL FROM Users WHERE USER_ID = :searchValue";
                    userCmd = new OracleCommand(userQuery, conn);
                    userCmd.Parameters.Add("searchValue", int.Parse(SearchUserId));
                }
                else
                {
                    userQuery = "SELECT USER_ID, USER_NAME, EMAIL FROM Users WHERE UPPER(USER_NAME) = UPPER(:searchValue)";
                    userCmd = new OracleCommand(userQuery, conn);
                    userCmd.Parameters.Add("searchValue", SearchUserName);
                }

                using var userReader = await userCmd.ExecuteReaderAsync();
                if (await userReader.ReadAsync())
                {
                    CurrentUserId = Convert.ToInt32(userReader["USER_ID"]);
                    SelectedUser = new UserInfo
                    {
                        UserId = CurrentUserId,
                        UserName = userReader["USER_NAME"].ToString() ?? "",
                        Email = userReader["EMAIL"].ToString() ?? ""
                    };
                }
                else
                {
                    TempData["ErrorMessage"] = "未找到匹配的用户";
                    return Page();
                }
                userReader.Close();
                userCmd.Dispose();
                await LoadUserBorrowingDataAsync(conn, CurrentUserId);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"搜索失败：{ex.Message}";
            }
            
            return Page();
        }

        private async Task LoadUserBorrowingDataAsync(OracleConnection conn, int userId)
        {
            UserBorrowingBooks.Clear();
            
            // Update last fined date for old records
            using var cmdUpdateRecord = new OracleCommand(
                "UPDATE BORROWRECORD SET LAST_FINED_DATE = DUE_DATE WHERE LAST_FINED_DATE is NULL", conn);
            await cmdUpdateRecord.ExecuteNonQueryAsync();

            // Get user info
            using var userCmd = new OracleCommand("SELECT USER_ID, USER_NAME, EMAIL FROM Users WHERE USER_ID = :userId", conn);
            userCmd.Parameters.Add("userId", userId);
            using var userReader = await userCmd.ExecuteReaderAsync();
            if (await userReader.ReadAsync())
            {
                SelectedUser = new UserInfo
                {
                    UserId = Convert.ToInt32(userReader["USER_ID"]),
                    UserName = userReader["USER_NAME"].ToString() ?? "",
                    Email = userReader["EMAIL"].ToString() ?? ""
                };
            }
            userReader.Close();

            // Get user's borrowed books
            using var cmd = new OracleCommand(
                @"SELECT b.title, br.due_date, br.record_id, br.copy_id
                  FROM BorrowRecord br
                  JOIN Copy c ON br.copy_id = c.copy_id
                  JOIN Book b ON c.book_id = b.book_id
                  WHERE br.user_id = :userId AND (br.status = 'lending' OR br.status = 'fined')
                  ORDER BY br.due_date ASC", conn);
            cmd.Parameters.Add("userId", userId);
            
            using var reader = await cmd.ExecuteReaderAsync();
            while (await reader.ReadAsync())
            {
                var dueDate = Convert.ToDateTime(reader["due_date"]);
                var daysLeft = (dueDate - DateTime.Now).Days;
                string status = daysLeft <= 3 ? $"{daysLeft} 天后到期" : "正常";
                if (daysLeft < 0)
                {
                    status = "已逾期";
                }
                else if (daysLeft == 0)
                {
                    status = "今天到期";
                }
                
                UserBorrowingBooks.Add(new UserBorrowingBook
                {
                    BookTitle = reader["title"].ToString() ?? "",
                    DueDate = dueDate,
                    Delay = DateTime.Now - dueDate > TimeSpan.Zero ? DateTime.Now - dueDate : TimeSpan.Zero,
                    Status = status,
                    RecordId = Convert.ToInt32(reader["record_id"]),
                    CopyId = Convert.ToInt32(reader["copy_id"]),
                    Fine = await CalculateFineAsync(Convert.ToInt32(reader["copy_id"]), conn),
                });
            }
        }

        public async Task<IActionResult> OnPostPayFineAsync(int copyId, int userId)
        {
            try
            {
                if (userId <= 0)
                {
                    TempData["ErrorMessage"] = "用户信息无效";
                    return RedirectToPage();
                }

                CurrentUserId = userId;

                using var conn = new OracleConnection(_c.GetConnectionString("OracleDb"));
                await conn.OpenAsync();

                var fine = await CalculateFineAsync(copyId, conn);
                if (fine <= 0)
                {
                    TempData["ErrorMessage"] = "该图书无罚金需要支付。";
                    await LoadUserBorrowingDataAsync(conn, CurrentUserId);
                    return Page();
                }

                // Update the last fined date to mark fine as paid
                using var cmdUpdateRecord = new OracleCommand(
                    "UPDATE BORROWRECORD SET LAST_FINED_DATE = :nowDate WHERE COPY_ID = :copyId AND USER_ID = :userId AND STATUS IN ('lending', 'fined')", conn);
                cmdUpdateRecord.Parameters.Add("nowDate", DateTime.Now);
                cmdUpdateRecord.Parameters.Add("copyId", copyId);
                cmdUpdateRecord.Parameters.Add("userId", userId);
                
                int rowsAffected = await cmdUpdateRecord.ExecuteNonQueryAsync();
                
                if (rowsAffected > 0)
                {
                    TempData["Message"] = $"成功为用户支付罚金 {fine} 元。";
                }
                else
                {
                    TempData["ErrorMessage"] = "未找到对应的借阅记录";
                }

                // Reload user data to refresh the display
                await LoadUserBorrowingDataAsync(conn, CurrentUserId);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"支付罚金失败：{ex.Message}";
            }
            
            return Page();
        }

        public async Task<IActionResult> OnPostReturnBookAsync(int recordId, int copyId, int userId)
        {
            try
            {
                if (userId <= 0)
                {
                    TempData["ErrorMessage"] = "用户信息无效";
                    return RedirectToPage();
                }

                CurrentUserId = userId;

                using var conn = new OracleConnection(_c.GetConnectionString("OracleDb"));
                await conn.OpenAsync();

                // Verify the borrow record belongs to the specified user
                using var cmdVerify = new OracleCommand(
                    "SELECT 1 FROM BORROWRECORD WHERE RECORD_ID = :recordId AND USER_ID = :userId AND (STATUS = 'lending' OR STATUS = 'fined')", conn);
                cmdVerify.Parameters.Add("recordId", recordId);
                cmdVerify.Parameters.Add("userId", userId);
                var exists = await cmdVerify.ExecuteScalarAsync();

                if (exists == null)
                {
                    TempData["ErrorMessage"] = "未找到对应的借阅记录";
                    await LoadUserBorrowingDataAsync(conn, CurrentUserId);
                    return Page();
                }

                // Check if there's outstanding fine
                var fine = await CalculateFineAsync(copyId, conn);
                if (fine > 0)
                {
                    TempData["ErrorMessage"] = $"请先支付罚金 {fine} 元后再归还图书。";
                    await LoadUserBorrowingDataAsync(conn, CurrentUserId);
                    return Page();
                }

                // Update borrow record status to 'returned' and set return date
                using var cmdUpdateRecord = new OracleCommand(
                    "UPDATE BORROWRECORD SET STATUS = 'returned', RETURN_DATE = :returnDate WHERE RECORD_ID = :recordId", conn);
                cmdUpdateRecord.Parameters.Add("returnDate", DateTime.Now);
                cmdUpdateRecord.Parameters.Add("recordId", recordId);
                await cmdUpdateRecord.ExecuteNonQueryAsync();

                // Handle reservation queue logic
                // 1. Get book_id
                using var cmdGetBookId = new OracleCommand("SELECT BOOK_ID FROM COPY WHERE COPY_ID = :copyId", conn);
                cmdGetBookId.Parameters.Add("copyId", copyId);
                var bookIdObj = await cmdGetBookId.ExecuteScalarAsync();
                if (bookIdObj == null)
                {
                    TempData["ErrorMessage"] = "未找到对应的图书信息，无法处理预约队列。";
                    await LoadUserBorrowingDataAsync(conn, CurrentUserId);
                    return Page();
                }
                int bookId = Convert.ToInt32(bookIdObj);

                // 2. Get first reservation in queue
                using var cmdGetReservation = new OracleCommand(
                    "SELECT reservation_id, user_id FROM Reservation WHERE book_id = :bookId AND status = 'pending' ORDER BY queue_position ASC FETCH FIRST 1 ROWS ONLY", conn);
                cmdGetReservation.Parameters.Add("bookId", bookId);
                using var readerReservation = await cmdGetReservation.ExecuteReaderAsync();
                if (await readerReservation.ReadAsync())
                {
                    int reservationId = Convert.ToInt32(readerReservation["reservation_id"]);
                    int reservedUserId = Convert.ToInt32(readerReservation["user_id"]);
                    readerReservation.Close();

                    // 3.1 Set reservation status to fulfilled
                    using var cmdUpdateReservation = new OracleCommand(
                        "UPDATE Reservation SET status = 'fulfilled' WHERE reservation_id = :reservationId", conn);
                    cmdUpdateReservation.Parameters.Add("reservationId", reservationId);
                    await cmdUpdateReservation.ExecuteNonQueryAsync();

                    // 3.2 Insert new borrow record
                    using var cmdGetMaxRecordId = new OracleCommand("SELECT NVL(MAX(RECORD_ID),0) FROM BORROWRECORD", conn);
                    int newRecordId = Convert.ToInt32(await cmdGetMaxRecordId.ExecuteScalarAsync()) + 1;
                    var now = DateTime.Now;
                    var due = now.AddDays(30);
                    using var cmdInsertBorrow = new OracleCommand(
                        "INSERT INTO BORROWRECORD (RECORD_ID, USER_ID, COPY_ID, BORROW_DATE, DUE_DATE, STATUS, RENEW_TIMES, RETURN_DATE, LAST_FINED_DATE) " +
                        "VALUES (:recordId, :userId, :copyId, :borrowDate, :dueDate, :status, :renewTimes, :returnDate, :lastFinedDate)", conn);
                    cmdInsertBorrow.Parameters.Add("recordId", OracleDbType.Int32).Value = newRecordId;
                    cmdInsertBorrow.Parameters.Add("userId", OracleDbType.Int32).Value = reservedUserId;
                    cmdInsertBorrow.Parameters.Add("copyId", OracleDbType.Int32).Value = copyId;
                    cmdInsertBorrow.Parameters.Add("borrowDate", OracleDbType.Date).Value = now;
                    cmdInsertBorrow.Parameters.Add("dueDate", OracleDbType.Date).Value = due;
                    cmdInsertBorrow.Parameters.Add("status", OracleDbType.Varchar2).Value = "lending";
                    cmdInsertBorrow.Parameters.Add("renewTimes", OracleDbType.Int32).Value = 0;
                    cmdInsertBorrow.Parameters.Add("returnDate", OracleDbType.Date).Value = DBNull.Value;
                    cmdInsertBorrow.Parameters.Add("lastFinedDate", OracleDbType.Date).Value = DBNull.Value;
                    await cmdInsertBorrow.ExecuteNonQueryAsync();

                    // Update remaining pending reservations' queue_position
                    using var cmdUpdateQueue = new OracleCommand(
                        "UPDATE Reservation SET queue_position = queue_position - 1 WHERE book_id = :bookId AND status = 'pending' AND queue_position > 1 AND queue_position IS NOT NULL", conn);
                    cmdUpdateQueue.Parameters.Add("bookId", bookId);
                    await cmdUpdateQueue.ExecuteNonQueryAsync();

                    TempData["Message"] = "归还成功，已自动借阅给预约队首用户。";
                }
                else
                {
                    // No reservations, set copy to AVAILABLE
                    using var cmdUpdateCopy = new OracleCommand(
                        "UPDATE COPY SET STATUS = 'AVAILABLE' WHERE COPY_ID = :copyId", conn);
                    cmdUpdateCopy.Parameters.Add("copyId", copyId);
                    await cmdUpdateCopy.ExecuteNonQueryAsync();

                    TempData["Message"] = "归还成功。";
                }

                // Reload user data to refresh the display
                await LoadUserBorrowingDataAsync(conn, CurrentUserId);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"归还失败：{ex.Message}";
            }
            
            return Page();
        }

        private async Task<int> CalculateFineAsync(int copyId, OracleConnection conn)
        {
            using var cmdGetLastFinedDate = new OracleCommand(
                "SELECT LAST_FINED_DATE, DUE_DATE FROM BORROWRECORD WHERE COPY_ID = :copyId AND STATUS IN ('lending', 'fined')", conn);
            cmdGetLastFinedDate.Parameters.Add("copyId", copyId);

            using var reader = await cmdGetLastFinedDate.ExecuteReaderAsync();
            DateTime lastFinedDate = DateTime.MinValue;
            DateTime dueDate = DateTime.MinValue;
            
            if (await reader.ReadAsync())
            {
                if (!reader.IsDBNull(0))
                    lastFinedDate = reader.GetDateTime(0);
                dueDate = reader.GetDateTime(1);
            }
            else
            {
                return 0;
            }

            if (lastFinedDate == DateTime.MinValue || lastFinedDate < dueDate)
            {
                lastFinedDate = dueDate; // If no fine record, use due date as last fined date
            }
            
            var delayedDate = DateTime.Now - lastFinedDate - TimeSpan.FromDays(1);
            if (delayedDate.TotalDays <= 0) return 0; // No overdue
            
            int fine = (int)Math.Ceiling(delayedDate.TotalDays) * 1; // 1 yuan per day
            return fine;
        }

        public class UserBorrowingBook
        {
            public string BookTitle { get; set; } = "";
            public DateTime DueDate { get; set; }
            public TimeSpan Delay { get; set; }
            public string Status { get; set; } = "";
            public int RecordId { get; set; }
            public int CopyId { get; set; }
            public int Fine { get; set; } = 0;
        }

        public class UserInfo
        {
            public int UserId { get; set; }
            public string UserName { get; set; } = "";
            public string Email { get; set; } = "";
        }
    }
}
