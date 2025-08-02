using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using WebLibrary.Pages.Shared.Models;
using System.IO; // Added for StreamReader
using System.Text.Json; // Added for JsonDocument

namespace WebLibrary.Pages.Books
{
    public class SearchModel : PageModel
    {
        private readonly IConfiguration _cfg;

        public SearchModel(IConfiguration cfg) => _cfg = cfg;

        [BindProperty]
        public string? SearchKeyword { get; set; }

        [BindProperty]
        public string? SearchTitle { get; set; }

        [BindProperty]
        public string? SearchAuthor { get; set; }

        [BindProperty]
        public string? SearchCategory { get; set; }

        [BindProperty]
        public string? SearchISBN { get; set; }

        [BindProperty]
        public string? SearchPublisher { get; set; }

        [BindProperty]
        public DateTime? SearchPublicationDate { get; set; }
        public List<Book> SearchResults { get; set; } = new List<Book>();

        public async Task OnGetAsync(string? keyword = null, string? title = null, string? author = null, 
            string? category = null, string? isbn = null, string? publisher = null, string? publicationDate = null)
        {
            // 如果有搜索参数，执行搜索
            if (!string.IsNullOrWhiteSpace(keyword))
            {
                SearchKeyword = keyword;
                SearchResults = await SearchBooksAsync(keyword);
            }
            else if (!string.IsNullOrWhiteSpace(title) || !string.IsNullOrWhiteSpace(author) || 
                     !string.IsNullOrWhiteSpace(category) || !string.IsNullOrWhiteSpace(isbn) || 
                     !string.IsNullOrWhiteSpace(publisher) || !string.IsNullOrWhiteSpace(publicationDate))
            {
                // 设置高级搜索参数
                SearchTitle = title;
                SearchAuthor = author;
                SearchCategory = category;
                SearchISBN = isbn;
                SearchPublisher = publisher;
                if (DateTime.TryParse(publicationDate, out var pubDate))
                {
                    SearchPublicationDate = pubDate;
                }
                
                SearchResults = await AdvancedSearchBooksAsync(title, author, category, isbn, publisher, 
                    DateTime.TryParse(publicationDate, out var date) ? date : null);
            }
            else
            {
                // 页面初始加载时不显示任何结果
                SearchResults = new List<Book>();
            }
        }

        public IActionResult OnPostBasicSearch()
        {
            // 使用PRG模式：POST后重定向到GET
            if (!string.IsNullOrWhiteSpace(SearchKeyword))
            {
                return RedirectToPage("Search", new { keyword = SearchKeyword });
            }
            else
            {
                return RedirectToPage("Search");
            }
        }

        public IActionResult OnPostAdvancedSearch()
        {
            // 使用PRG模式：POST后重定向到GET
            var parameters = new Dictionary<string, string?>();
            
            if (!string.IsNullOrWhiteSpace(SearchTitle))
                parameters.Add("title", SearchTitle);
            if (!string.IsNullOrWhiteSpace(SearchAuthor))
                parameters.Add("author", SearchAuthor);
            if (!string.IsNullOrWhiteSpace(SearchCategory))
                parameters.Add("category", SearchCategory);
            if (!string.IsNullOrWhiteSpace(SearchISBN))
                parameters.Add("isbn", SearchISBN);
            if (!string.IsNullOrWhiteSpace(SearchPublisher))
                parameters.Add("publisher", SearchPublisher);
            if (SearchPublicationDate.HasValue)
                parameters.Add("publicationDate", SearchPublicationDate.Value.ToString("yyyy-MM-dd"));
            
            return RedirectToPage("Search", parameters);
        }

        public async Task<IActionResult> OnPostBorrowAsync(string bookId)
        {
            if (string.IsNullOrEmpty(bookId))
            {
                TempData["ErrorMessage"] = "无效的图书ID。";
                return RedirectWithCurrentSearchParameters();
            }

            try
            {
                using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
                await conn.OpenAsync();

                // 1. 查找可用副本
                var cmdFindCopy = new OracleCommand(
                    "SELECT COPY_ID FROM COPY WHERE BOOK_ID = :bookId AND STATUS = 'AVAILABLE' AND ROWNUM = 1", conn);
                cmdFindCopy.Parameters.Add("bookId", bookId);
                var copyIdObj = await cmdFindCopy.ExecuteScalarAsync();
                if (copyIdObj == null)
                {
                    TempData["ErrorMessage"] = "没有可用副本，请尝试预约。";
                    return RedirectWithCurrentSearchParameters();
                }
                var copyId = copyIdObj.ToString()!;

                // 2. 生成新借阅记录ID
                var cmdMaxRecordId = new OracleCommand("SELECT NVL(MAX(RECORD_ID),0) FROM BORROWRECORD", conn);
                var maxRecordId = Convert.ToInt32(await cmdMaxRecordId.ExecuteScalarAsync());
                var newRecordId = maxRecordId + 1;

                // 3. 获取当前用户ID
                var userId = User.FindFirst("UserId")?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    TempData["ErrorMessage"] = "用户未登录。";
                    return RedirectWithCurrentSearchParameters();
                }

                // 4. 插入借阅记录
                var borrowDate = DateTime.Now;
                var dueDate = borrowDate.AddDays(30);
                var status = "lending";
                var renewTimes = 0;
                var cmdInsert = new OracleCommand(
                    "INSERT INTO BORROWRECORD (RECORD_ID, USER_ID, COPY_ID, BORROW_DATE, DUE_DATE, STATUS, RENEW_TIMES) " +
                    "VALUES (:recordId, :userId, :copyId, :borrowDate, :dueDate, :status, :renewTimes)", conn);
                cmdInsert.Parameters.Add("recordId", newRecordId);
                cmdInsert.Parameters.Add("userId", int.Parse(userId));
                cmdInsert.Parameters.Add("copyId", int.Parse(copyId));
                cmdInsert.Parameters.Add("borrowDate", borrowDate);
                cmdInsert.Parameters.Add("dueDate", dueDate);
                cmdInsert.Parameters.Add("status", status);
                cmdInsert.Parameters.Add("renewTimes", renewTimes);
                await cmdInsert.ExecuteNonQueryAsync();

                // 5. 更新副本状态
                var cmdUpdateCopy = new OracleCommand(
                    "UPDATE COPY SET STATUS = 'BORROWED' WHERE COPY_ID = :copyId", conn);
                cmdUpdateCopy.Parameters.Add("copyId", int.Parse(copyId));
                await cmdUpdateCopy.ExecuteNonQueryAsync();

                TempData["Message"] = "借阅成功！请在30天内归还。";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"借阅失败: {ex.Message}";
            }

            return RedirectWithCurrentSearchParameters();
        }

        // 预约功能
        public async Task<IActionResult> OnPostReserveAsync(string bookId)
        {
            if (string.IsNullOrEmpty(bookId))
            {
                TempData["ErrorMessage"] = "无效的图书ID。";
                return RedirectWithCurrentSearchParameters();
            }

            try
            {
                using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
                await conn.OpenAsync();

                // 获取当前用户ID
                var userId = User.FindFirst("UserId")?.Value;
                if (string.IsNullOrEmpty(userId))
                {
                    TempData["ErrorMessage"] = "用户未登录。";
                    return RedirectWithCurrentSearchParameters();
                }

                // 获取下一个reservation_id
                var cmdMaxReservationId = new OracleCommand("SELECT NVL(MAX(reservation_id),0) FROM Reservation", conn);
                var maxReservationId = Convert.ToInt32(await cmdMaxReservationId.ExecuteScalarAsync());
                var newReservationId = maxReservationId + 1;

                // 获取当前该书的最大排队位次
                var cmdMaxQueue = new OracleCommand("SELECT NVL(MAX(queue_position),0) FROM Reservation WHERE book_id = :bookId AND status IN ('pending','notified')", conn);
                cmdMaxQueue.Parameters.Add("bookId", bookId);
                var maxQueue = Convert.ToInt32(await cmdMaxQueue.ExecuteScalarAsync());
                var newQueuePosition = maxQueue + 1;

                // 插入预约记录
                var now = DateTime.Now.Date;
                var expiry = now.AddDays(30); // 预约有效期30天
                var cmdInsert = new OracleCommand(
                    "INSERT INTO Reservation (reservation_id, user_id, book_id, reservation_date, status, expiry_date, queue_position) " +
                    "VALUES (:reservation_id, :user_id, :book_id, :reservation_date, :status, :expiry_date, :queue_position)", conn);
                cmdInsert.Parameters.Add("reservation_id", newReservationId);
                cmdInsert.Parameters.Add("user_id", int.Parse(userId));
                cmdInsert.Parameters.Add("book_id", int.Parse(bookId));
                cmdInsert.Parameters.Add("reservation_date", now);
                cmdInsert.Parameters.Add("status", "pending");
                cmdInsert.Parameters.Add("expiry_date", expiry);
                cmdInsert.Parameters.Add("queue_position", newQueuePosition);
                await cmdInsert.ExecuteNonQueryAsync();

                TempData["Message"] = "预约成功！您已加入预约队列。";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"预约失败: {ex.Message}";
            }

            return RedirectWithCurrentSearchParameters();
        }

        private IActionResult RedirectWithCurrentSearchParameters()
        {
            // 保持当前搜索条件，重定向回搜索页面
            if (!string.IsNullOrWhiteSpace(SearchKeyword))
            {
                return RedirectToPage("Search", new { keyword = SearchKeyword });
            }
            else if (!string.IsNullOrWhiteSpace(SearchTitle) || !string.IsNullOrWhiteSpace(SearchAuthor) || 
                     !string.IsNullOrWhiteSpace(SearchCategory) || !string.IsNullOrWhiteSpace(SearchISBN) || 
                     !string.IsNullOrWhiteSpace(SearchPublisher) || SearchPublicationDate != null)
            {
                var parameters = new Dictionary<string, string?>();
                
                if (!string.IsNullOrWhiteSpace(SearchTitle))
                    parameters.Add("title", SearchTitle);
                if (!string.IsNullOrWhiteSpace(SearchAuthor))
                    parameters.Add("author", SearchAuthor);
                if (!string.IsNullOrWhiteSpace(SearchCategory))
                    parameters.Add("category", SearchCategory);
                if (!string.IsNullOrWhiteSpace(SearchISBN))
                    parameters.Add("isbn", SearchISBN);
                if (!string.IsNullOrWhiteSpace(SearchPublisher))
                    parameters.Add("publisher", SearchPublisher);
                if (SearchPublicationDate.HasValue)
                    parameters.Add("publicationDate", SearchPublicationDate.Value.ToString("yyyy-MM-dd"));
                
                return RedirectToPage("Search", parameters);
            }
            else
            {
                return RedirectToPage("Search");
            }
        }

        private async Task<List<Book>> SearchBooksAsync(string keyword)
        {
            var books = new List<Book>();

            try
            {
                using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
                await conn.OpenAsync();

                // 更新SQL查询以匹配您的数据库架构
                var sql = @"
                    SELECT b.BOOK_ID, b.TITLE, b.AUTHOR, b.ISBN, b.CATEGORY_ID, 
                           b.PUBLISHER, b.PUBLICATION_DATE, b.DESCRIPTION, b.BOOK_RATING,
                           b.TOTAL_COPIES, b.AVAILABLE_COPIES,
                           c.CATEGORY_NAME
                    FROM ADMINISTRATOR.BOOK b
                    LEFT JOIN ADMINISTRATOR.CATEGORY c ON b.CATEGORY_ID = c.CATEGORY_ID
                    WHERE (UPPER(b.TITLE) LIKE :keyword 
                           OR UPPER(b.AUTHOR) LIKE :keyword 
                           OR UPPER(b.ISBN) LIKE :keyword
                           OR UPPER(c.CATEGORY_NAME) LIKE :keyword
                           OR UPPER(b.PUBLISHER) LIKE :keyword)
                    ORDER BY b.TITLE";

                using var cmd = new OracleCommand(sql, conn);
                cmd.Parameters.Add("keyword", $"%{keyword.ToUpper()}%");

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    books.Add(MapReaderToBook(reader));
                }
            }
            catch (Exception ex)
            {
                // 记录错误（实际项目中应该使用日志框架）
                Console.WriteLine($"搜索书籍时发生错误: {ex.Message}");
                
                // 如果CATEGORY表不存在，使用简化查询
                if (ex.Message.Contains("invalid identifier") || ex.Message.Contains("table or view does not exist"))
                {
                    books = await SearchBooksSimpleAsync(keyword);
                }
            }

            return books;
        }

        private async Task<List<Book>> SearchBooksSimpleAsync(string keyword)
        {
            var books = new List<Book>();

            try
            {
                using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
                await conn.OpenAsync();

                // 简化的SQL查询，不包含分类表连接
                var sql = @"
                    SELECT BOOK_ID, TITLE, AUTHOR, ISBN, CATEGORY_ID, 
                           PUBLISHER, PUBLICATION_DATE, DESCRIPTION, BOOK_RATING,
                           TOTAL_COPIES, AVAILABLE_COPIES
                    FROM ADMINISTRATOR.BOOK
                    WHERE (UPPER(TITLE) LIKE :keyword 
                           OR UPPER(AUTHOR) LIKE :keyword 
                           OR UPPER(ISBN) LIKE :keyword)
                    ORDER BY TITLE";

                using var cmd = new OracleCommand(sql, conn);
                cmd.Parameters.Add("keyword", $"%{keyword.ToUpper()}%");

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    books.Add(MapReaderToBookSimple(reader));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"简化搜索书籍时发生错误: {ex.Message}");
            }

            return books;
        }

        private async Task<List<Book>> AdvancedSearchBooksAsync(string? title, string? author, string? category, string? isbn, string? publisher, DateTime? publicationDate)
        {
            var books = new List<Book>();

            try
            {
                using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
                await conn.OpenAsync();

                var conditions = new List<string>();
                var parameters = new List<OracleParameter>();

                // 构建动态WHERE条件
                if (!string.IsNullOrWhiteSpace(title))
                {
                    conditions.Add("UPPER(b.TITLE) LIKE :title");
                    parameters.Add(new OracleParameter("title", $"%{title.ToUpper()}%"));
                }

                if (!string.IsNullOrWhiteSpace(author))
                {
                    conditions.Add("UPPER(b.AUTHOR) LIKE :author");
                    parameters.Add(new OracleParameter("author", $"%{author.ToUpper()}%"));
                }

                if (!string.IsNullOrWhiteSpace(category))
                {
                    conditions.Add("UPPER(c.CATEGORY_NAME) = :category");
                    parameters.Add(new OracleParameter("category", category.ToUpper()));
                }

                if (!string.IsNullOrWhiteSpace(SearchISBN))
                {
                    conditions.Add("UPPER(ISBN) LIKE :isbn");
                    parameters.Add(new OracleParameter("isbn", $"%{SearchISBN.ToUpper()}%"));
                }

                if (!string.IsNullOrWhiteSpace(SearchPublisher))
                {
                    conditions.Add("UPPER(PUBLISHER) LIKE :publisher");
                    parameters.Add(new OracleParameter("publisher", $"%{SearchPublisher.ToUpper()}%"));
                }

                if (DateTime.TryParse(SearchPublicationDate?.ToString(), out var pubDate))
                {
                    conditions.Add("PUBLICATION_DATE >= :publicationDate");
                    parameters.Add(new OracleParameter("publicationDate", pubDate));
                }

                // 基础查询
                var sql = @"
                    SELECT b.BOOK_ID, b.TITLE, b.AUTHOR, b.ISBN, b.CATEGORY_ID, 
                           b.PUBLISHER, b.PUBLICATION_DATE, b.DESCRIPTION, b.BOOK_RATING,
                           b.TOTAL_COPIES, b.AVAILABLE_COPIES,
                           c.CATEGORY_NAME
                    FROM ADMINISTRATOR.BOOK b
                    LEFT JOIN ADMINISTRATOR.CATEGORY c ON b.CATEGORY_ID = c.CATEGORY_ID";

                // 添加搜索条件
                if (conditions.Count > 0)
                {
                    sql += " WHERE " + string.Join(" AND ", conditions);
                }

                sql += " ORDER BY b.TITLE";

                using var cmd = new OracleCommand(sql, conn);
                foreach (var param in parameters)
                {
                    cmd.Parameters.Add(param);
                }

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    books.Add(MapReaderToBook(reader));
                }
            }
            catch (Exception ex)
            {
                // 记录错误（实际项目中应该使用日志框架）
                Console.WriteLine($"高级搜索书籍时发生错误: {ex.Message}");
                
                // 如果CATEGORY表不存在，使用简化查询
                if (ex.Message.Contains("invalid identifier") || ex.Message.Contains("table or view does not exist"))
                {
                    books = await AdvancedSearchBooksSimpleAsync(title, author, category, isbn, publisher, publicationDate);
                }
            }

            return books;
        }

        private async Task<List<Book>> AdvancedSearchBooksSimpleAsync(string? title, string? author, string? category, string? isbn, string? publisher, DateTime? publicationDate)
        {
            var books = new List<Book>();

            try
            {
                using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
                await conn.OpenAsync();

                var conditions = new List<string>();
                var parameters = new List<OracleParameter>();

                // 构建动态WHERE条件（简化版本）
                if (!string.IsNullOrWhiteSpace(title))
                {
                    conditions.Add("UPPER(TITLE) LIKE :title");
                    parameters.Add(new OracleParameter("title", $"%{title.ToUpper()}%"));
                }

                if (!string.IsNullOrWhiteSpace(author))
                {
                    conditions.Add("UPPER(AUTHOR) LIKE :author");
                    parameters.Add(new OracleParameter("author", $"%{author.ToUpper()}%"));
                }

                if (!string.IsNullOrWhiteSpace(category))
                {
                    conditions.Add("UPPER(CATEGORY_ID) = :category");
                    parameters.Add(new OracleParameter("category", category.ToUpper()));
                }

                if (!string.IsNullOrWhiteSpace(SearchISBN))
                {
                    conditions.Add("UPPER(ISBN) LIKE :isbn");
                    parameters.Add(new OracleParameter("isbn", $"%{SearchISBN.ToUpper()}%"));
                }

                if (!string.IsNullOrWhiteSpace(SearchPublisher))
                {
                    conditions.Add("UPPER(PUBLISHER) LIKE :publisher");
                    parameters.Add(new OracleParameter("publisher", $"%{SearchPublisher.ToUpper()}%"));
                }

                if (DateTime.TryParse(SearchPublicationDate?.ToString(), out var pubDate))
                {
                    conditions.Add("PUBLICATION_DATE >= :publicationDate");
                    parameters.Add(new OracleParameter("publicationDate", pubDate));
                }

                // 基础查询
                var sql = @"
                    SELECT BOOK_ID, TITLE, AUTHOR, ISBN, CATEGORY_ID, 
                           PUBLISHER, PUBLICATION_DATE, DESCRIPTION, BOOK_RATING,
                           TOTAL_COPIES, AVAILABLE_COPIES
                    FROM ADMINISTRATOR.BOOK";

                // 添加搜索条件
                if (conditions.Count > 0)
                {
                    sql += " WHERE " + string.Join(" AND ", conditions);
                }

                sql += " ORDER BY TITLE";

                using var cmd = new OracleCommand(sql, conn);
                foreach (var param in parameters)
                {
                    cmd.Parameters.Add(param);
                }

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    books.Add(MapReaderToBookSimple(reader));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"简化高级搜索书籍时发生错误: {ex.Message}");
            }

            return books;
        }

        private Book MapReaderToBook(OracleDataReader r)
        {
            return new Book
            {
                BookId = Convert.ToInt32(r["BOOK_ID"]),
                Title = r["TITLE"]?.ToString(),
                Author = r["AUTHOR"]?.ToString(),
                ISBN = r["ISBN"]?.ToString(),
                CategoryId = r["CATEGORY_ID"] == DBNull.Value ? 0 : Convert.ToInt32(r["CATEGORY_ID"]),
                CategoryName = r["CATEGORY_NAME"]?.ToString(),
                Publisher = r["PUBLISHER"]?.ToString(),
                PublicationDate = r["PUBLICATION_DATE"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["PUBLICATION_DATE"]),
                Description = r["DESCRIPTION"]?.ToString(),
                BookRating = r["BOOK_RATING"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(r["BOOK_RATING"]),
                TotalCopies = r["TOTAL_COPIES"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["TOTAL_COPIES"]),
                AvailableCopies = r["AVAILABLE_COPIES"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["AVAILABLE_COPIES"])
            };
        }

        private Book MapReaderToBookSimple(OracleDataReader r)
        {
            return new Book
            {
                BookId = Convert.ToInt32(r["BOOK_ID"]),
                Title = r["TITLE"]?.ToString(),
                Author = r["AUTHOR"]?.ToString(),
                ISBN = r["ISBN"]?.ToString(),
                CategoryId = r["CATEGORY_ID"] == DBNull.Value ? 0 : Convert.ToInt32(r["CATEGORY_ID"]),
                CategoryName = r["CATEGORY_ID"]?.ToString(), // 无分类表时临时代替
                Publisher = r["PUBLISHER"]?.ToString(),
                PublicationDate = r["PUBLICATION_DATE"] == DBNull.Value ? (DateTime?)null : Convert.ToDateTime(r["PUBLICATION_DATE"]),
                Description = r["DESCRIPTION"]?.ToString(),
                BookRating = r["BOOK_RATING"] == DBNull.Value ? (decimal?)null : Convert.ToDecimal(r["BOOK_RATING"]),
                TotalCopies = r["TOTAL_COPIES"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["TOTAL_COPIES"]),
                AvailableCopies = r["AVAILABLE_COPIES"] == DBNull.Value ? (int?)null : Convert.ToInt32(r["AVAILABLE_COPIES"])
            };
        }
    }
}