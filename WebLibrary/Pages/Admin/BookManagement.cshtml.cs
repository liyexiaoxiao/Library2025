using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using Microsoft.Extensions.Configuration;
using WebLibrary.Pages.Shared.Models;
using System.Data;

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
            LoadBooks();
            LoadCategories();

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
                chk.CommandText = "SELECT 1 FROM ADMINISTRATOR.BOOK WHERE ISBN = :isbn";
                chk.Parameters.Add("isbn", NewBook.ISBN);
                if (chk.ExecuteScalar() != null)
                {
                    ErrorMessage = "ISBN 已存在";
                    return Page();
                }
            }

            // 插入新书（不指定 BOOK_RATING）
            const string sql = @"INSERT INTO ADMINISTRATOR.BOOK (BOOK_ID, TITLE, AUTHOR, ISBN, PUBLISHER, PUBLICATION_DATE, CATEGORY_ID, DESCRIPTION, TOTAL_COPIES, AVAILABLE_COPIES)
                                 VALUES (BOOK_SEQ.NEXTVAL, :title, :author, :isbn, :publisher, :pubDate, :catId, :descr, :total, :avail)
                                 RETURNING BOOK_ID INTO :bookId";
            int bookId;
            using (var cmd = new OracleCommand(sql, conn))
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
                using (var cmd = new OracleCommand("INSERT INTO ADMINISTRATOR.COPY (COPY_ID, BOOK_ID, STATUS, SHELF_LOCATION, CREATED_BY, CREATED_AT) VALUES (COPY_SEQ.NEXTVAL, :bookId, 'Y', :shelfLocation, :createdBy, SYSDATE)", conn))
                {
                    cmd.Parameters.Add("bookId", bookId);
                    cmd.Parameters.Add("shelfLocation", ""); // 默认为空，可以根据需要修改
                    cmd.Parameters.Add("createdBy", User.Identity.Name ?? "SYSTEM"); // 默认为当前用户，可以根据需要修改

                    cmd.ExecuteNonQuery();
                }
            }

            // 刷新页面并传递 bookId 到 BookCopies 页面
            return RedirectToPage("/Admin/BookCopies", new { bookId = bookId });
        }

        // 处理删除
        public IActionResult OnPostDelete(int id)
        {
            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();
            using var cmd = conn.CreateCommand();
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
            cmd.CommandText = @"SELECT b.BOOK_ID, b.TITLE, b.AUTHOR, b.ISBN, b.TOTAL_COPIES, b.AVAILABLE_COPIES, c.CATEGORY_NAME
                                FROM ADMINISTRATOR.BOOK b
                                LEFT JOIN ADMINISTRATOR.CATEGORY c ON b.CATEGORY_ID = c.CATEGORY_ID
                                ORDER BY b.TITLE";
            using var rdr = cmd.ExecuteReader();
            while (rdr.Read())
            {
                Books.Add(new Book
                {
                    BookId = rdr.GetString(0),
                    Title = rdr.GetString(1),
                    Author = rdr.GetString(2),
                    ISBN = rdr.GetString(3),
                    TotalCopies = rdr.GetInt32(4),
                    AvailableCopies = rdr.GetInt32(5),
                    CategoryName = rdr.IsDBNull(6) ? "—" : rdr.GetString(6)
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

        public IActionResult OnPostCreateCategory(string categoryName)
        {
            if (string.IsNullOrWhiteSpace(categoryName))
            {
                ModelState.AddModelError("CategoryName", "分类名称不能为空");
                LoadBooks();
                LoadCategories();
                return Page();
            }

            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
        INSERT INTO ADMINISTRATOR.CATEGORY (CATEGORY_ID, CATEGORY_NAME)
        SELECT CATEGORY_SEQ.NEXTVAL, :name
        FROM dual
        WHERE NOT EXISTS (
            SELECT 1 FROM ADMINISTRATOR.CATEGORY WHERE CATEGORY_NAME = :name
        )";
            cmd.Parameters.Add("name", categoryName);
            int rows = cmd.ExecuteNonQuery();

            if (rows == 0)
            {
                ModelState.AddModelError("CategoryName", "该分类已存在");
                LoadBooks();
                LoadCategories();
                return Page();
            }

            return RedirectToPage();
        }
    }
}
