using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Oracle.ManagedDataAccess.Client;
using WebLibrary.Pages.Shared.Models;

namespace WebLibrary.Pages.Admin
{
    public class BorrowManagement : PageModel
    {
        private readonly IConfiguration _cfg;
        public BorrowManagement(IConfiguration cfg) => _cfg = cfg;

        public List<BorrowRecord> BorrowRecords { get; set; } = new();

        public List<SelectListItem> UserOptions { get; set; } = new();
        public List<SelectListItem> BookOptions { get; set; } = new();

        [BindProperty]
        public NewBorrowInputModel NewBorrow { get; set; } = new();

        public class NewBorrowInputModel
        {
            [Required] public int? UserId { get; set; }
            [Required] public int? BookId { get; set; }
            [Required] public int? CopyId { get; set; }
            [Required] public DateTime BorrowDate { get; set; } = DateTime.Today;
            [Required] public DateTime DueDate { get; set; } = DateTime.Today.AddDays(14);
        }

        public void OnGet()
        {
            LoadData();
        }

        public IActionResult OnPostCreate()
        {
            LoadData();

            if (!ModelState.IsValid)
                return Page();

            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
            INSERT INTO ADMINISTRATOR.BORROWRECORD 
            (RECORD_ID, USER_ID, COPY_ID, BORROW_DATE, DUE_DATE, STATUS, RENEW_TIMES, RETURN_DATE, LAST_FINED_DATE)
            VALUES (666, :user_id, :copy_id, :borrow_date, :due_date, 'lending', 0, NULL, NULL)";


            cmd.Parameters.Add("user_id", NewBorrow.UserId);
            cmd.Parameters.Add("copy_id", NewBorrow.CopyId);
            cmd.Parameters.Add("borrow_date", NewBorrow.BorrowDate);
            cmd.Parameters.Add("due_date", NewBorrow.DueDate);

            cmd.ExecuteNonQuery();

            return RedirectToPage();
        }

        public IActionResult OnPostDelete(int id)
        {
            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();

            using var cmd = conn.CreateCommand();
            cmd.CommandText = "DELETE FROM ADMINISTRATOR.BORROWRECORD WHERE RECORD_ID = :id";
            cmd.Parameters.Add("id", id);
            cmd.ExecuteNonQuery();

            return RedirectToPage();
        }

        private void LoadData()
        {
            BorrowRecords.Clear();
            BookOptions.Clear();
            UserOptions.Clear();

            using var conn = new OracleConnection(_cfg.GetConnectionString("OracleDb"));
            conn.Open();

            // 借阅记录
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = @"SELECT RECORD_ID, USER_ID, COPY_ID, BORROW_DATE, DUE_DATE, STATUS, RENEW_TIMES 
                                    FROM ADMINISTRATOR.BORROWRECORD ORDER BY BORROW_DATE DESC";
                using var rdr = cmd.ExecuteReader();
                while (rdr.Read())
                {
                    BorrowRecords.Add(new BorrowRecord
                    {
                        RecordId = rdr.GetInt32(0),
                        UserId = rdr.GetInt32(1),
                        CopyId = rdr.GetInt32(2),
                        BorrowDate = rdr.GetDateTime(3),
                        DueDate = rdr.GetDateTime(4),
                        Status = rdr.GetString(5),
                        RenewTimes = rdr.GetInt32(6)
                    });
                }
            }

            // 用户下拉（简化）
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT USER_ID, USER_NAME FROM ADMINISTRATOR.USERS ORDER BY USER_NAME";
                using var rdr = cmd.ExecuteReader();
                while (rdr.Read())
                {
                    UserOptions.Add(new SelectListItem
                    {
                        Value = rdr.GetInt32(0).ToString(),
                        Text = rdr.GetString(1)
                    });
                }
            }

            // 图书下拉（简化）
            using (var cmd = conn.CreateCommand())
            {
                cmd.CommandText = "SELECT BOOK_ID, TITLE FROM ADMINISTRATOR.BOOK ORDER BY TITLE";
                using var rdr = cmd.ExecuteReader();
                while (rdr.Read())
                {
                    BookOptions.Add(new SelectListItem
                    {
                        Value = rdr.GetInt32(0).ToString(),
                        Text = rdr.GetString(1)
                    });
                }
            }
        }
    }
}
