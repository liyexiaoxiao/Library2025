using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebLibrary.Pages.Shared.Models;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;
using Microsoft.Extensions.Configuration;

namespace WebLibrary.Pages.Admin
{
    public class BookCopiesModel : PageModel
    {
        private readonly IConfiguration _cfg;

        public BookCopiesModel(IConfiguration cfg) => _cfg = cfg;

        [BindProperty(SupportsGet = true)]
        public int BookId { get; set; }

        public Book Book { get; set; } = new();
        public List<BookCopy> BookCopies { get; set; } = new();

        public void OnGet()
        {
            LoadBook();
            LoadBookCopies();
        }

        // 处理借出
        public IActionResult OnPostBorrow(int copyId)
        {
            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE ADMINISTRATOR.COPY SET STATUS = :status, BORROW_DATE = :borrowDate WHERE COPY_ID = :copyId";
            cmd.Parameters.Add("status", "N"); // 假设 'Y' 表示可借，'N' 表示已借出
            cmd.Parameters.Add("borrowDate", DateTime.Now);
            cmd.Parameters.Add("copyId", copyId);
            cmd.ExecuteNonQuery();
            return RedirectToPage("/Admin/BookCopies", new { bookId = BookId });
        }

        // 处理删除
        public IActionResult OnPostDelete(int copyId)
        {
            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM ADMINISTRATOR.COPY WHERE COPY_ID = :copyId";
            cmd.Parameters.Add("copyId", copyId);
            cmd.ExecuteNonQuery();
            return RedirectToPage("/Admin/BookCopies", new { bookId = BookId });
        }

        // 载入图书信息
        private void LoadBook()
        {
            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"SELECT b.BOOK_ID, b.TITLE, b.AUTHOR, b.ISBN, b.TOTAL_COPIES, b.AVAILABLE_COPIES, c.CATEGORY_NAME
                                FROM ADMINISTRATOR.BOOK b
                                LEFT JOIN ADMINISTRATOR.CATEGORY c ON b.CATEGORY_ID = c.CATEGORY_ID
                                WHERE b.BOOK_ID = :bookId";
            cmd.Parameters.Add("bookId", BookId);
            using var rdr = cmd.ExecuteReader();
            if (rdr.Read())
            {
                Book.BookId = rdr.GetInt32(0);
                Book.Title = rdr.GetString(1);
                Book.Author = rdr.GetString(2);
                Book.ISBN = rdr.GetString(3);
                Book.TotalCopies = rdr.GetInt32(4);
                Book.AvailableCopies = rdr.GetInt32(5);
                Book.CategoryName = rdr.IsDBNull(6) ? "—" : rdr.GetString(6);
            }
        }

        // 载入图书副本列表
        private void LoadBookCopies()
        {
            BookCopies.Clear();
            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
        SELECT COPY_ID, BOOK_ID, STATUS, SHELF_LOCATION, CREATED_BY, CREATED_AT 
        FROM ADMINISTRATOR.COPY 
        WHERE BOOK_ID = :bookId";
            cmd.Parameters.Add("bookId", BookId);

            using var rdr = cmd.ExecuteReader();
            while (rdr.Read())
            {
                BookCopies.Add(new BookCopy
                {
                    CopyId = Convert.ToInt32(rdr.GetDecimal(0)),
                    BookId = Convert.ToInt32(rdr.GetDecimal(1)),
                    Status = rdr.GetString(2),              // 直接取字符串
                    ShelfLocation = rdr.IsDBNull(3) ? null : rdr.GetString(3),
                    CreatedBy = rdr.IsDBNull(4) ? null : rdr.GetString(4),
                    CreatedAt = rdr.IsDBNull(5) ? (DateTime?)null : rdr.GetDateTime(5)
                });
            }
        }

        public IActionResult OnPostSetRepairing(int copyId)
        {
            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE ADMINISTRATOR.BOOKCOPY SET STATUS = 'REPAIRING' WHERE COPY_ID = :copyId";
            cmd.Parameters.Add("copyId", copyId);
            cmd.ExecuteNonQuery();
            return RedirectToPage(new { bookId = BookId });
        }

        public IActionResult OnPostSetAvailable(int copyId)
        {
            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "UPDATE ADMINISTRATOR.BOOKCOPY SET STATUS = 'AVAILABLE' WHERE COPY_ID = :copyId";
            cmd.Parameters.Add("copyId", copyId);
            cmd.ExecuteNonQuery();
            return RedirectToPage(new { bookId = BookId });
        }
    }
}
