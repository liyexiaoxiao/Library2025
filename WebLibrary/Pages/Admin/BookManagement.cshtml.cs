using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.Extensions.Configuration;
using Oracle.ManagedDataAccess.Client;
using WebLibrary.Pages.Shared.Models;

namespace WebLibrary.Pages.Admin
{
    public class BookManagementModel : PageModel
    {
        private readonly IConfiguration _cfg;
        public BookManagementModel(IConfiguration cfg) => _cfg = cfg;

        // 列表 & 下拉
        public List<Book> Books { get; set; } = new();
        public List<SelectListItem> CategoryOptions { get; set; } = new();

        // 绑定表单模型（支持 GET 以便回填）
        [BindProperty(SupportsGet = true)]
        public NewBookInputModel NewBook { get; set; } = new();

        // 错误信息 & 要重新打开的 Modal 名称（"create" / "edit"）
        public string? ErrorMessage { get; set; }
        public string? ErrorModal { get; set; }

        // DTO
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

        // GET
        public void OnGet()
        {
            LoadBooks();
            LoadCategories();
        }

        // POST: Create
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

            const string sql = @"
INSERT INTO ADMINISTRATOR.BOOK
 (BOOK_ID, TITLE, AUTHOR, ISBN, PUBLISHER,
  PUBLICATION_DATE, CATEGORY_ID, DESCRIPTION,
  TOTAL_COPIES, AVAILABLE_COPIES)
VALUES
 (BOOK_SEQ.NEXTVAL,
  :title, :author, :isbn, :publisher,
  :pubDate, :catId, :descr,
  :total, :avail)";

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
                cmd.ExecuteNonQuery();
            }

            return RedirectToPage();
        }

        // POST: Edit
        public IActionResult OnPostEdit()
        {
            if (!ModelState.IsValid || NewBook.BookId <= 0)
            {
                ReloadWithError("请检查输入后再试。", "edit");
                return Page();
            }

            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();

            // 是否存在该 Book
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

            // ISBN 是否被其它书占用
            using (var dup = conn.CreateCommand())
            {
                dup.BindByName = true;
                dup.CommandText = @"
                    SELECT 1
                      FROM ADMINISTRATOR.BOOK
                     WHERE ISBN = :isbn
                       AND BOOK_ID <> :id";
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
 WHERE BOOK_ID         = :id";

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

        // POST: Delete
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

        // 将错误信息带回并重新加载列表/下拉
        private void ReloadWithError(string msg, string modal)
        {
            ErrorMessage = msg;
            ErrorModal = modal;
            LoadBooks();
            LoadCategories();
        }

        // 加载图书列表
        private void LoadBooks()
        {
            Books.Clear();
            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();

            const string sql = @"
SELECT b.BOOK_ID,
       b.TITLE,
       b.AUTHOR,
       b.ISBN,
       b.PUBLISHER,
       b.PUBLICATION_DATE,
       b.CATEGORY_ID,
       b.DESCRIPTION,
       b.TOTAL_COPIES,
       b.AVAILABLE_COPIES,
       c.CATEGORY_NAME
  FROM ADMINISTRATOR.BOOK b
  LEFT JOIN ADMINISTRATOR.CATEGORY c
    ON b.CATEGORY_ID = c.CATEGORY_ID";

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

        // 加载分类下拉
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
