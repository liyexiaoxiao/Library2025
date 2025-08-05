using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Data;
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
            LoadBooks();
            LoadCategories();
        }

        // ✅ 新增图书
        public IActionResult OnPostCreate()
        {
            if (!ModelState.IsValid)
            {
                ReloadWithError("请填写所有必填项并保证数值合法。", "create");
                return Page();
            }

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
                    ReloadWithError("ISBN 已存在，无法重复添加。", "create");
                    return Page();
                }
            }

            // 插入图书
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

            // 插入副本
            for (int i = 0; i < NewBook.TotalCopies!.Value; i++)
            {
                using var cmd = conn.CreateCommand();
                cmd.CommandText = @"
INSERT INTO ADMINISTRATOR.COPY (COPY_ID, BOOK_ID, STATUS, SHELF_LOCATION, CREATED_BY, CREATED_AT)
VALUES (COPY_SEQ.NEXTVAL, :bookId, 'Y', :shelfLocation, :createdBy, SYSDATE)";
                cmd.Parameters.Add("bookId", bookId);
                cmd.Parameters.Add("shelfLocation", "");
                cmd.Parameters.Add("createdBy", User.Identity.Name ?? "SYSTEM");
                cmd.ExecuteNonQuery();
            }

            return RedirectToPage("/Admin/BookCopies", new { bookId });
        }

        // ✅ 编辑图书
        public IActionResult OnPostEdit()
        {
            if (!ModelState.IsValid || NewBook.BookId <= 0)
            {
                ReloadWithError("请检查输入后再试。", "edit");
                return Page();
            }

            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();

            // 是否存在
            using (var chk = conn.CreateCommand())
            {
                chk.BindByName = true;
                chk.CommandText = "SELECT 1 FROM ADMINISTRATOR.BOOK WHERE BOOK_ID = :id";
                chk.Parameters.Add("id", NewBook.BookId);
                if (chk.ExecuteScalar() == null)
                {
                    ReloadWithError("未找到要编辑的图书。", "edit");
                    return Page();
                }
            }

            // ISBN 唯一性检查（排除自身）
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
                    ReloadWithError("ISBN 已存在，无法重复使用。", "edit");
                    return Page();
                }
            }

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
       AVAILABLE_COPIES = :total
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
                cmd.Parameters.Add("id", NewBook.BookId);
                cmd.ExecuteNonQuery();
            }

            return RedirectToPage();
        }

        // ✅ 删除图书
        public IActionResult OnPostDelete(int id)
        {
            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.BindByName = true;
            cmd.CommandText = "DELETE FROM ADMINISTRATOR.BOOK WHERE BOOK_ID = :id";
            cmd.Parameters.Add("id", id);
            cmd.ExecuteNonQuery();

            return RedirectToPage();
        }

        // ✅ 新增分类
        public IActionResult OnPostCreateCategory(string categoryName)
        {
            if (string.IsNullOrWhiteSpace(categoryName))
            {
                ReloadWithError("分类名称不能为空", null);
                return Page();
            }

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
                ReloadWithError("该分类已存在", null);
                return Page();
            }

            return RedirectToPage();
        }

        private void ReloadWithError(string msg, string? modal)
        {
            ErrorMessage = msg;
            ErrorModal = modal;
            LoadBooks();
            LoadCategories();
        }

        private void LoadBooks()
        {
            Books.Clear();
            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();

            const string sql = @"
SELECT b.BOOK_ID, b.TITLE, b.AUTHOR, b.ISBN, b.PUBLISHER,
       b.PUBLICATION_DATE, b.CATEGORY_ID, b.DESCRIPTION,
       b.TOTAL_COPIES, b.AVAILABLE_COPIES, c.CATEGORY_NAME
  FROM ADMINISTRATOR.BOOK b
  LEFT JOIN ADMINISTRATOR.CATEGORY c
    ON b.CATEGORY_ID = c.CATEGORY_ID
 ORDER BY b.TITLE";

            using var cmd = new OracleCommand(sql, conn);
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
    }
}