using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using WebLibrary.Pages.Shared.Models;

namespace WebLibrary.Pages.Books
{
    public class SearchModel : PageModel
    {
        private readonly IConfiguration _cfg;
        public SearchModel(IConfiguration cfg) => _cfg = cfg;

        /* ---- 简单搜索关键字 ---- */
        [BindProperty] public string? SearchKeyword { get; set; }

        /* ---- 高级搜索字段 ---- */
        [BindProperty] public string? SearchTitle { get; set; }
        [BindProperty] public string? SearchAuthor { get; set; }
        [BindProperty] public string? SearchCategory { get; set; }   // 分类名称（字符串）
        [BindProperty] public string? SearchISBN { get; set; }
        [BindProperty] public string? SearchPublisher { get; set; }
        [BindProperty] public DateTime? SearchPublicationDate { get; set; }

        public List<Book> SearchResults { get; set; } = new();

        public void OnGet() { /* 初次加载不搜索 */ }

        public async Task OnPostAsync()
        {
            if (!string.IsNullOrWhiteSpace(SearchKeyword))
                SearchResults = await SearchBooksAsync(SearchKeyword);
            else
                SearchResults = new List<Book>();
        }

        public async Task OnPostAdvancedSearchAsync()
        {
            SearchResults = await AdvancedSearchBooksAsync(
                SearchTitle, SearchAuthor, SearchCategory, SearchISBN, SearchPublisher, SearchPublicationDate);
        }

        public async Task<IActionResult> OnPostBorrowAsync(int bookId)
        {
            if (bookId <= 0)
            {
                TempData["ErrorMessage"] = "无效的图书ID。";
                return Page();
            }

            try
            {
                using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
                await conn.OpenAsync();

                // 1. 找一个可用副本
                var cmdFindCopy = new OracleCommand(
                    "SELECT COPY_ID FROM COPY WHERE BOOK_ID = :bookId AND STATUS = 'AVAILABLE' AND ROWNUM = 1", conn);
                cmdFindCopy.Parameters.Add("bookId", bookId);
                var copyIdObj = await cmdFindCopy.ExecuteScalarAsync();
                if (copyIdObj == null)
                {
                    TempData["ErrorMessage"] = "没有可用副本，请尝试预约。";
                    await RefreshSearchResults();
                    return Page();
                }
                var copyId = Convert.ToInt32(copyIdObj);

                // 2. 生成借阅记录ID
                var cmdMaxRecordId = new OracleCommand("SELECT NVL(MAX(RECORD_ID),0) FROM BORROWRECORD", conn);
                var newRecordId = Convert.ToInt32(await cmdMaxRecordId.ExecuteScalarAsync()) + 1;

                // 3. 当前用户
                var userIdStr = User.FindFirst("UserId")?.Value;
                if (string.IsNullOrEmpty(userIdStr) || !int.TryParse(userIdStr, out var userId))
                {
                    TempData["ErrorMessage"] = "用户未登录。";
                    await RefreshSearchResults();
                    return Page();
                }

                // 4. 插入借阅记录
                var borrowDate = DateTime.Now;
                var dueDate = borrowDate.AddDays(30);

                var cmdInsert = new OracleCommand(
                    @"INSERT INTO BORROWRECORD 
                      (RECORD_ID, USER_ID, COPY_ID, BORROW_DATE, DUE_DATE, STATUS, RENEW_TIMES) 
                      VALUES (:recordId, :userId, :copyId, :borrowDate, :dueDate, :status, :renewTimes)", conn);
                cmdInsert.Parameters.Add("recordId", newRecordId);
                cmdInsert.Parameters.Add("userId", userId);
                cmdInsert.Parameters.Add("copyId", copyId);
                cmdInsert.Parameters.Add("borrowDate", borrowDate);
                cmdInsert.Parameters.Add("dueDate", dueDate);
                cmdInsert.Parameters.Add("status", "lending");
                cmdInsert.Parameters.Add("renewTimes", 0);
                await cmdInsert.ExecuteNonQueryAsync();

                // 5. 更新副本状态
                var cmdUpdateCopy = new OracleCommand(
                    "UPDATE COPY SET STATUS = 'BORROWED' WHERE COPY_ID = :copyId", conn);
                cmdUpdateCopy.Parameters.Add("copyId", copyId);
                await cmdUpdateCopy.ExecuteNonQueryAsync();

                TempData["Message"] = "借阅成功！请在30天内归还。";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = $"借阅失败: {ex.Message}";
            }

            await RefreshSearchResults();
            return Page();
        }

        /* ----------------- 刷新结果（保持原条件） ----------------- */
        private async Task RefreshSearchResults()
        {
            if (!string.IsNullOrWhiteSpace(SearchKeyword))
                SearchResults = await SearchBooksAsync(SearchKeyword);
            else if (!string.IsNullOrWhiteSpace(SearchTitle)
                  || !string.IsNullOrWhiteSpace(SearchAuthor)
                  || !string.IsNullOrWhiteSpace(SearchCategory)
                  || !string.IsNullOrWhiteSpace(SearchISBN)
                  || !string.IsNullOrWhiteSpace(SearchPublisher)
                  || SearchPublicationDate != null)
                SearchResults = await AdvancedSearchBooksAsync(SearchTitle, SearchAuthor, SearchCategory, SearchISBN, SearchPublisher, SearchPublicationDate);
            else
                SearchResults = new List<Book>();
        }

        /* ---------------------- 简单搜索 ---------------------- */
        private async Task<List<Book>> SearchBooksAsync(string keyword)
        {
            var books = new List<Book>();

            try
            {
                using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
                await conn.OpenAsync();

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
                Console.WriteLine($"搜索书籍时发生错误: {ex.Message}");

                if (ex.Message.Contains("invalid identifier") || ex.Message.Contains("table or view does not exist"))
                    books = await SearchBooksSimpleAsync(keyword);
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

        /* ---------------------- 高级搜索 ---------------------- */
        private async Task<List<Book>> AdvancedSearchBooksAsync(string? title, string? author, string? categoryName,
                                                                string? isbn, string? publisher, DateTime? publicationDate)
        {
            var books = new List<Book>();

            try
            {
                using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
                await conn.OpenAsync();

                var conditions = new List<string>();
                var parameters = new List<OracleParameter>();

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

                if (!string.IsNullOrWhiteSpace(categoryName))
                {
                    conditions.Add("UPPER(c.CATEGORY_NAME) = :category");
                    parameters.Add(new OracleParameter("category", categoryName.ToUpper()));
                }

                if (!string.IsNullOrWhiteSpace(isbn))
                {
                    conditions.Add("UPPER(b.ISBN) LIKE :isbn");
                    parameters.Add(new OracleParameter("isbn", $"%{isbn.ToUpper()}%"));
                }

                if (!string.IsNullOrWhiteSpace(publisher))
                {
                    conditions.Add("UPPER(b.PUBLISHER) LIKE :publisher");
                    parameters.Add(new OracleParameter("publisher", $"%{publisher.ToUpper()}%"));
                }

                if (publicationDate.HasValue)
                {
                    conditions.Add("b.PUBLICATION_DATE >= :publicationDate");
                    parameters.Add(new OracleParameter("publicationDate", publicationDate.Value));
                }

                var sql = @"
                    SELECT b.BOOK_ID, b.TITLE, b.AUTHOR, b.ISBN, b.CATEGORY_ID, 
                           b.PUBLISHER, b.PUBLICATION_DATE, b.DESCRIPTION, b.BOOK_RATING,
                           b.TOTAL_COPIES, b.AVAILABLE_COPIES,
                           c.CATEGORY_NAME
                      FROM ADMINISTRATOR.BOOK b
                 LEFT JOIN ADMINISTRATOR.CATEGORY c ON b.CATEGORY_ID = c.CATEGORY_ID";

                if (conditions.Count > 0)
                    sql += " WHERE " + string.Join(" AND ", conditions);

                sql += " ORDER BY b.TITLE";

                using var cmd = new OracleCommand(sql, conn);
                foreach (var param in parameters) cmd.Parameters.Add(param);

                using var reader = await cmd.ExecuteReaderAsync();
                while (await reader.ReadAsync())
                {
                    books.Add(MapReaderToBook(reader));
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"高级搜索书籍时发生错误: {ex.Message}");

                if (ex.Message.Contains("invalid identifier") || ex.Message.Contains("table or view does not exist"))
                    books = await AdvancedSearchBooksSimpleAsync(title, author, categoryName, isbn, publisher, publicationDate);
            }

            return books;
        }

        private async Task<List<Book>> AdvancedSearchBooksSimpleAsync(string? title, string? author, string? categoryIdStr,
                                                                      string? isbn, string? publisher, DateTime? publicationDate)
        {
            var books = new List<Book>();

            try
            {
                using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
                await conn.OpenAsync();

                var conditions = new List<string>();
                var parameters = new List<OracleParameter>();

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

                if (!string.IsNullOrWhiteSpace(categoryIdStr) && int.TryParse(categoryIdStr, out var catId))
                {
                    conditions.Add("CATEGORY_ID = :category");
                    parameters.Add(new OracleParameter("category", catId));
                }

                if (!string.IsNullOrWhiteSpace(isbn))
                {
                    conditions.Add("UPPER(ISBN) LIKE :isbn");
                    parameters.Add(new OracleParameter("isbn", $"%{isbn.ToUpper()}%"));
                }

                if (!string.IsNullOrWhiteSpace(publisher))
                {
                    conditions.Add("UPPER(PUBLISHER) LIKE :publisher");
                    parameters.Add(new OracleParameter("publisher", $"%{publisher.ToUpper()}%"));
                }

                if (publicationDate.HasValue)
                {
                    conditions.Add("PUBLICATION_DATE >= :publicationDate");
                    parameters.Add(new OracleParameter("publicationDate", publicationDate.Value));
                }

                var sql = @"
                    SELECT BOOK_ID, TITLE, AUTHOR, ISBN, CATEGORY_ID, 
                           PUBLISHER, PUBLICATION_DATE, DESCRIPTION, BOOK_RATING,
                           TOTAL_COPIES, AVAILABLE_COPIES
                      FROM ADMINISTRATOR.BOOK";

                if (conditions.Count > 0)
                    sql += " WHERE " + string.Join(" AND ", conditions);

                sql += " ORDER BY TITLE";

                using var cmd = new OracleCommand(sql, conn);
                foreach (var param in parameters) cmd.Parameters.Add(param);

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

        /* ---------------------- 映射函数 ---------------------- */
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
