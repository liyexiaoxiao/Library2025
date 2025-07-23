using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Oracle.ManagedDataAccess.Client;
using Microsoft.Extensions.Configuration;
using WebLibrary.Pages.Shared.Models;

namespace WebLibrary.Pages.Admin
{
    public class BookManagementModel : PageModel
    {
        private readonly IConfiguration _cfg;
        public BookManagementModel(IConfiguration cfg) => _cfg = cfg;

        // 列表数据
        public List<Book> Books { get; set; } = new();

        // 分类下拉
        public List<SelectListItem> CategoryOptions { get; set; } = new();

        // Modal 的绑定模型
        [BindProperty] public NewBookInputModel NewBook { get; set; } = new();

        // 错误提示
        public string? ErrorMessage { get; set; }

        // 表单 DTO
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

        // 页面加载
        public void OnGet()
        {
            LoadBooks();
            LoadCategories();
        }

        // 处理新增
        public IActionResult OnPostCreate()
        {
            OnGet();

            if (!ModelState.IsValid)
            {
                ErrorMessage = "请填写所有必填项并保证数值合法。";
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
                    ErrorMessage = "ISBN 已存在";
                    return Page();
                }
            }

            // 插入新书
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

            using (var cmd = new OracleCommand(sql, conn))
            {
                cmd.BindByName = true;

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

        // 处理编辑（更新）操作
        public IActionResult OnPostEdit()
        {
            OnGet();

            if (!ModelState.IsValid || NewBook.BookId <= 0)
            {
                ErrorMessage = "请检查输入后再试。";
                return Page();
            }

            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();

            // 确认该 BOOK_ID 存在
            using (var chk = conn.CreateCommand())
            {
                chk.BindByName = true;
                chk.CommandText = "SELECT 1 FROM ADMINISTRATOR.BOOK WHERE BOOK_ID = :id";
                chk.Parameters.Add("id", NewBook.BookId);
                if (chk.ExecuteScalar() == null)
                {
                    ErrorMessage = "未找到要编辑的图书";
                    return Page();
                }
            }

            // 执行更新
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

            using var cmd = new OracleCommand(sql, conn);
            cmd.BindByName = true;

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

            return RedirectToPage();
        }

        // 处理删除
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

        // 载入图书列表
        private void LoadBooks()
        {
            Books.Clear();
            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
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

        // 载入分类下拉
        private void LoadCategories()
        {
            CategoryOptions.Clear();
            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT CATEGORY_ID, CATEGORY_NAME FROM ADMINISTRATOR.CATEGORY ORDER BY CATEGORY_NAME";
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
