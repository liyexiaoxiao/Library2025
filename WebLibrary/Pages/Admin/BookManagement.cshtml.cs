using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Linq;
using System.Transactions;
using WebLibrary.Pages.Shared.Models;

namespace WebLibrary.Pages.Admin
{
    public class BookManagementModel : PageModel
    {
        private readonly IConfiguration _cfg;
        public BookManagementModel(IConfiguration cfg) => _cfg = cfg;

        public List<Book> Books { get; set; } = new();
        public List<SelectListItem> CategoryOptions { get; set; } = new();

        [BindProperty(SupportsGet = true)]
        public NewBookInputModel NewBook { get; set; } = new();

        /* ============ 检索 & 分页参数 ============ */
        [BindProperty(SupportsGet = true)]
        public string? SearchTerm { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? CategoryFilter { get; set; }

        [BindProperty(SupportsGet = true)]
        public string? StatusFilter { get; set; }

        [BindProperty(SupportsGet = true)]
        public int CurrentPage { get; set; } = 1;

        public int TotalPages { get; private set; }
        private const int PageSize = 9;
        /* ========================================= */

        public string? ErrorMessage { get; set; }
        public string? ErrorModal { get; set; }

        public class NewBookInputModel
        {
            public int BookId { get; set; }

            [Required] public string Title { get; set; } = "";
            [Required] public string Author { get; set; } = "";
            [Required] public string ISBN { get; set; } = "";
            public string? Publisher { get; set; }
            [DataType(DataType.Date)] public DateTime? PublicationDate { get; set; }
            [Required] public int? CategoryId { get; set; }
            [Required, Range(0, int.MaxValue)] public int? TotalCopies { get; set; }
            public string? Description { get; set; }
        }

        public void OnGet()
        {
            LoadCategories();
            LoadBooks();
        }

        /* ---------------- 新增 ---------------- */
        public IActionResult OnPostCreate()
        {
            ModelState.Remove("SearchTerm");
            ModelState.Remove("StatusFilter");
            ModelState.Remove("CategoryFilter");

            if (!ModelState.IsValid)
            {
                ReloadWithError("请填写所有必填字段", "create");
                return Page();
            }

            try
            {
                using var scope = new TransactionScope();
                using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
                conn.Open();

                // ISBN 唯一性检查
                using (var chk = conn.CreateCommand())
                {
                    chk.BindByName = true;
                    chk.CommandText = "SELECT 1 FROM ADMINISTRATOR.BOOK WHERE ISBN = :isbn";
                    chk.Parameters.Add("isbn", NewBook.ISBN);
                    if (chk.ExecuteScalar() != null)
                    {
                        throw new Exception("ISBN 已存在，无法重复添加。");
                    }
                }

                const string sql = @"
INSERT INTO ADMINISTRATOR.BOOK
 (BOOK_ID, TITLE, AUTHOR, ISBN, PUBLISHER,
  PUBLICATION_DATE, CATEGORY_ID, DESCRIPTION,
  TOTAL_COPIES, AVAILABLE_COPIES)
VALUES
 (BOOK_SEQ.NEXTVAL,
  :title, :author, :isbn, :publisher,
  :pubDate, :catId, :descr,
  :total, :avail)
RETURNING BOOK_ID INTO :bookId";
                int bookId;
                using (var cmd = new OracleCommand(sql, conn) { BindByName = true })
                {
                    cmd.Parameters.Add("title", NewBook.Title);
                    cmd.Parameters.Add("author", NewBook.Author);
                    cmd.Parameters.Add("isbn", NewBook.ISBN);
                    cmd.Parameters.Add("publisher", (object?)NewBook.Publisher ?? DBNull.Value);
                    cmd.Parameters.Add("pubDate", NewBook.PublicationDate ?? (object)DBNull.Value);
                    cmd.Parameters.Add("catId", NewBook.CategoryId!.Value);
                    cmd.Parameters.Add("descr", (object?)NewBook.Description ?? DBNull.Value);
                    cmd.Parameters.Add("total", NewBook.TotalCopies!.Value);
                    cmd.Parameters.Add("avail", NewBook.TotalCopies!.Value);
                    var bookIdParam = cmd.Parameters.Add("bookId", OracleDbType.Decimal, 0, ParameterDirection.Output);
                    cmd.ExecuteNonQuery();
                    bookId = Convert.ToInt32(bookIdParam.Value);
                }

                for (int i = 0; i < NewBook.TotalCopies!.Value; i++)
                {
                    using var cmd = conn.CreateCommand();
                    cmd.CommandText = @"
INSERT INTO ADMINISTRATOR.COPY (COPY_ID, BOOK_ID, STATUS, SHELF_LOCATION, CREATED_BY, CREATED_AT)
VALUES (COPY_SEQ.NEXTVAL, :bookId, 'Y', :shelfLocation, :createdBy, SYSDATE)";
                    cmd.Parameters.Add("bookId", bookId);
                    cmd.Parameters.Add("shelfLocation", "默认位置");
                    cmd.Parameters.Add("createdBy", User.Identity.Name ?? "SYSTEM");
                    cmd.ExecuteNonQuery();
                }

                scope.Complete();
                return RedirectToPage();
            }
            catch (Exception ex)
            {
                ReloadWithError($"新增失败: {ex.Message}", "create");
                return Page();
            }
        }

        /* ---------------- 编辑 ---------------- */
        public IActionResult OnPostEdit()
        {
            ModelState.Remove("SearchTerm");
            ModelState.Remove("StatusFilter");
            ModelState.Remove("CategoryFilter");

            if (!ModelState.IsValid || NewBook.BookId <= 0)
            {
                ReloadWithError("请填写所有必填字段", "edit");
                return Page();
            }

            try
            {
                using var scope = new TransactionScope();
                using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
                conn.Open();

                // 获取原始数据
                int originalTotalCopies = 0;
                int originalAvailableCopies = 0;
                using (var getTotalCmd = conn.CreateCommand())
                {
                    getTotalCmd.CommandText = "SELECT TOTAL_COPIES, AVAILABLE_COPIES FROM ADMINISTRATOR.BOOK WHERE BOOK_ID = :id";
                    getTotalCmd.Parameters.Add("id", NewBook.BookId);
                    using var rdr = getTotalCmd.ExecuteReader();
                    if (rdr.Read())
                    {
                        originalTotalCopies = rdr.GetInt32(0);
                        originalAvailableCopies = rdr.GetInt32(1);
                    }
                    else
                    {
                        throw new Exception("未找到要编辑的图书。");
                    }
                }

                // ISBN 唯一性检查
                using (var dup = conn.CreateCommand())
                {
                    dup.BindByName = true;
                    dup.CommandText = @"
SELECT 1 FROM ADMINISTRATOR.BOOK
 WHERE ISBN = :isbn AND BOOK_ID <> :id";
                    dup.Parameters.Add("isbn", NewBook.ISBN);
                    dup.Parameters.Add("id", NewBook.BookId);
                    if (dup.ExecuteScalar() != null)
                    {
                        throw new Exception("ISBN 已存在，无法重复使用。");
                    }
                }

                // 计算副本变化量
                int change = NewBook.TotalCopies!.Value - originalTotalCopies;
                int newAvailableCopies = originalAvailableCopies + change;

                // 验证副本数量
                if (change < 0 && Math.Abs(change) > originalAvailableCopies)
                {
                    throw new Exception($"无法删除 {Math.Abs(change)} 本图书，只有 {originalAvailableCopies} 本可用。");
                }

                if (newAvailableCopies < 0)
                {
                    throw new Exception("可用副本数不能为负数。");
                }

                // 更新图书信息
                const string sql = @"
UPDATE ADMINISTRATOR.BOOK
   SET TITLE            = :title,
       AUTHOR           = :author,
       ISBN             = :isbn,
       PUBLISHER        = :publisher,
       PUBLICATION_DATE = :pubDate,
       CATEGORY_ID      = :catId,
       DESCRIPTION      = :descr,
       TOTAL_COPIES     = :total,
       AVAILABLE_COPIES = :available
 WHERE BOOK_ID = :id";

                using (var cmd = new OracleCommand(sql, conn) { BindByName = true })
                {
                    cmd.Parameters.Add("title", NewBook.Title);
                    cmd.Parameters.Add("author", NewBook.Author);
                    cmd.Parameters.Add("isbn", NewBook.ISBN);
                    cmd.Parameters.Add("publisher", (object?)NewBook.Publisher ?? DBNull.Value);
                    cmd.Parameters.Add("pubDate", NewBook.PublicationDate ?? (object)DBNull.Value);
                    cmd.Parameters.Add("catId", NewBook.CategoryId!.Value);
                    cmd.Parameters.Add("descr", (object?)NewBook.Description ?? DBNull.Value);
                    cmd.Parameters.Add("total", NewBook.TotalCopies!.Value);
                    cmd.Parameters.Add("available", newAvailableCopies);
                    cmd.Parameters.Add("id", NewBook.BookId);
                    cmd.ExecuteNonQuery();
                }

                // 调整物理副本数量
                if (change > 0)
                {
                    // 增加副本
                    for (int i = 0; i < change; i++)
                    {
                        using var cmd = conn.CreateCommand();
                        cmd.CommandText = @"
INSERT INTO ADMINISTRATOR.COPY (COPY_ID, BOOK_ID, STATUS, SHELF_LOCATION, CREATED_BY, CREATED_AT)
VALUES (COPY_SEQ.NEXTVAL, :bookId, 'Y', :shelfLocation, :createdBy, SYSDATE)";
                        cmd.Parameters.Add("bookId", NewBook.BookId);
                        cmd.Parameters.Add("shelfLocation", "默认位置");
                        cmd.Parameters.Add("createdBy", User.Identity.Name ?? "SYSTEM");
                        cmd.ExecuteNonQuery();
                    }
                }
                else if (change < 0)
                {
                    // 减少副本 - 仅删除可删除的副本（未被借出的）
                    int copiesToRemove = -change;
                    using var cmd = conn.CreateCommand();
                    cmd.CommandText = @"
DELETE FROM ADMINISTRATOR.COPY 
WHERE COPY_ID IN (
    SELECT COPY_ID 
    FROM ADMINISTRATOR.COPY 
    WHERE BOOK_ID = :bookId 
      AND STATUS = 'Y' 
      AND ROWNUM <= :count
)";
                    cmd.Parameters.Add("bookId", NewBook.BookId);
                    cmd.Parameters.Add("count", copiesToRemove);
                    int deletedRows = cmd.ExecuteNonQuery();

                    if (deletedRows < copiesToRemove)
                    {
                        throw new Exception($"只删除了 {deletedRows} 本，无法删除全部请求的 {copiesToRemove} 本。");
                    }
                }

                scope.Complete();
                return RedirectToPage();
            }
            catch (Exception ex)
            {
                ReloadWithError($"编辑失败: {ex.Message}", "edit");
                return Page();
            }
        }

        /* ---------------- 删除 ---------------- */
        public IActionResult OnPostDelete(int id)
        {
            try
            {
                using var scope = new TransactionScope();
                using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
                conn.Open();

                // 先删除副本
                using (var cmd = conn.CreateCommand())
                {
                    cmd.BindByName = true;
                    cmd.CommandText = "DELETE FROM ADMINISTRATOR.COPY WHERE BOOK_ID = :id";
                    cmd.Parameters.Add("id", id);
                    cmd.ExecuteNonQuery();
                }

                // 再删除图书
                using (var cmd = conn.CreateCommand())
                {
                    cmd.BindByName = true;
                    cmd.CommandText = "DELETE FROM ADMINISTRATOR.BOOK WHERE BOOK_ID = :id";
                    cmd.Parameters.Add("id", id);
                    cmd.ExecuteNonQuery();
                }

                scope.Complete();
                return RedirectToPage();
            }
            catch (Exception ex)
            {
                ErrorMessage = $"删除失败: {ex.Message}";
                LoadCategories();
                LoadBooks();
                return Page();
            }
        }

        /* ---------------- 新增分类 ---------------- */
        public IActionResult OnPostCreateCategory(string categoryName)
        {
            if (string.IsNullOrWhiteSpace(categoryName))
            {
                ReloadWithError("分类名称不能为空", null);
                return Page();
            }

            try
            {
                using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
                conn.Open();

                using var cmd = conn.CreateCommand();
                cmd.BindByName = true;
                cmd.CommandText = @"
INSERT INTO ADMINISTRATOR.CATEGORY (CATEGORY_ID, CATEGORY_NAME)
SELECT CATEGORY_SEQ.NEXTVAL, :name
  FROM dual
 WHERE NOT EXISTS (
       SELECT 1 FROM ADMINISTRATOR.CATEGORY WHERE CATEGORY_NAME = :name
)";
                cmd.Parameters.Add("name", categoryName);
                var rows = cmd.ExecuteNonQuery();

                if (rows == 0)
                {
                    throw new Exception("该分类已存在");
                }

                return RedirectToPage();
            }
            catch (Exception ex)
            {
                ReloadWithError($"新增分类失败: {ex.Message}", null);
                return Page();
            }
        }

        /* ======================================================
         * 私有方法：分页 + 筛选
         * ====================================================== */
        private void LoadBooks()
        {
            Books.Clear();

            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();

            /* ---- 先算总数 ---- */
            string countSql = @"
SELECT COUNT(*)
  FROM ADMINISTRATOR.BOOK b
  LEFT JOIN ADMINISTRATOR.CATEGORY c ON b.CATEGORY_ID = c.CATEGORY_ID
 WHERE 1 = 1";

            var parameters = new List<OracleParameter>();

            if (!string.IsNullOrWhiteSpace(SearchTerm))
            {
                countSql += " AND (LOWER(b.TITLE) LIKE LOWER(:search) OR LOWER(b.AUTHOR) LIKE LOWER(:search) OR LOWER(b.ISBN) LIKE LOWER(:search))";
                parameters.Add(new OracleParameter("search", $"%{SearchTerm.Trim()}%"));
            }

            if (!string.IsNullOrWhiteSpace(CategoryFilter) && int.TryParse(CategoryFilter, out int catId))
            {
                countSql += " AND b.CATEGORY_ID = :catId";
                parameters.Add(new OracleParameter("catId", catId));
            }

            if (!string.IsNullOrWhiteSpace(StatusFilter))
            {
                countSql += StatusFilter == "available"
                    ? " AND b.AVAILABLE_COPIES > 0"
                    : " AND b.AVAILABLE_COPIES = 0";
            }

            int totalRecords;
            using (var cmd = new OracleCommand(countSql, conn))
            {
                cmd.BindByName = true;
                foreach (var param in parameters)
                {
                    cmd.Parameters.Add(param);
                }
                totalRecords = Convert.ToInt32(cmd.ExecuteScalar());
            }

            TotalPages = (int)Math.Ceiling(totalRecords / (double)PageSize);

            /* ---- 取分页数据 ---- */
            string sql = @"
SELECT b.BOOK_ID, b.TITLE, b.AUTHOR, b.ISBN, b.PUBLISHER,
       b.PUBLICATION_DATE, b.CATEGORY_ID, b.DESCRIPTION,
       b.TOTAL_COPIES, b.AVAILABLE_COPIES, c.CATEGORY_NAME
  FROM ADMINISTRATOR.BOOK b
  LEFT JOIN ADMINISTRATOR.CATEGORY c
    ON b.CATEGORY_ID = c.CATEGORY_ID
 WHERE 1 = 1";

            // 重置参数列表
            parameters = new List<OracleParameter>();

            if (!string.IsNullOrWhiteSpace(SearchTerm))
            {
                sql += " AND (LOWER(b.TITLE) LIKE LOWER(:search) OR LOWER(b.AUTHOR) LIKE LOWER(:search) OR LOWER(b.ISBN) LIKE LOWER(:search))";
                parameters.Add(new OracleParameter("search", $"%{SearchTerm.Trim()}%"));
            }

            if (!string.IsNullOrWhiteSpace(CategoryFilter) && int.TryParse(CategoryFilter, out catId))
            {
                sql += " AND b.CATEGORY_ID = :catId";
                parameters.Add(new OracleParameter("catId", catId));
            }

            if (!string.IsNullOrWhiteSpace(StatusFilter))
            {
                sql += StatusFilter == "available"
                    ? " AND b.AVAILABLE_COPIES > 0"
                    : " AND b.AVAILABLE_COPIES = 0";
            }

            sql += " ORDER BY b.TITLE";
            sql += " OFFSET :skip ROWS FETCH NEXT :take ROWS ONLY";

            using (var cmd = new OracleCommand(sql, conn))
            {
                cmd.BindByName = true;

                // 添加筛选参数
                foreach (var param in parameters)
                {
                    cmd.Parameters.Add(param);
                }

                // 添加分页参数
                cmd.Parameters.Add("skip", (CurrentPage - 1) * PageSize);
                cmd.Parameters.Add("take", PageSize);

                using var rdr = cmd.ExecuteReader();
                while (rdr.Read())
                {
                    Books.Add(new Book
                    {
                        BookId = rdr.GetInt32(0),
                        Title = rdr.GetString(1),
                        Author = rdr.GetString(2),
                        ISBN = rdr.GetString(3),
                        Publisher = rdr.IsDBNull(4) ? null : rdr.GetString(4),
                        PublicationDate = rdr.IsDBNull(5) ? null : rdr.GetDateTime(5),
                        CategoryId = rdr.IsDBNull(6) ? 0 : rdr.GetInt32(6),
                        Description = rdr.IsDBNull(7) ? null : rdr.GetString(7),
                        TotalCopies = rdr.GetInt32(8),
                        AvailableCopies = rdr.GetInt32(9),
                        CategoryName = rdr.IsDBNull(10) ? "—" : rdr.GetString(10)
                    });
                }
            }
        }

        private void LoadCategories()
        {
            CategoryOptions.Clear();
            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();
            const string sql = "SELECT CATEGORY_ID, CATEGORY_NAME FROM ADMINISTRATOR.CATEGORY ORDER BY CATEGORY_NAME";
            using var cmd = new OracleCommand(sql, conn);
            using var rdr = cmd.ExecuteReader();
            while (rdr.Read())
            {
                CategoryOptions.Add(new SelectListItem
                {
                    Value = rdr.GetInt32(0).ToString(),
                    Text = rdr.GetString(1)
                });
            }
        }

        private void ReloadWithError(string msg, string? modal)
        {
            ErrorMessage = msg;
            ErrorModal = modal;
            LoadCategories();
            LoadBooks();
        }
    }
}