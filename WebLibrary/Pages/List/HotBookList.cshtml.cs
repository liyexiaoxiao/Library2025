using Microsoft.AspNetCore.Mvc.RazorPages;
using Oracle.ManagedDataAccess.Client;
using System.ComponentModel.DataAnnotations;
using System.Data;

namespace WebLibrary.Pages.List
{
    public class HotBookListModel : PageModel
    {
        private readonly IConfiguration _config;
        private readonly ILogger<HotBookListModel> _logger;

        public HotBookListModel(IConfiguration config, ILogger<HotBookListModel> logger)
        {
            _config = config;
            _logger = logger;
        }

        public List<BookInfo> HotBooks { get; set; } = new List<BookInfo>();

        public class BookInfo
        {
            public int BookId { get; set; }
            public string Title { get; set; } = string.Empty;
            public string? Author { get; set; }
            public string? ISBN { get; set; }
            public string? Publisher { get; set; }
            public DateTime? PublicationDate { get; set; }
            public string? Description { get; set; }
            
            [DisplayFormat(DataFormatString = "{0:0.0}")]
            public decimal BookRating { get; set; }
            
            [Display(Name = "借阅次数")]
            public int BorrowCount { get; set; }
        }

        public void OnGet()
        {
            try
            {
                using (var conn = new OracleConnection(_config.GetConnectionString("OracleDb")))
                {
                    conn.Open();
                    
                    using (var cmd = new OracleCommand())
                    {
                        cmd.Connection = conn;
                        cmd.BindByName = true;
                        cmd.CommandText = @"
                            SELECT book_id, title, author, ISBN, publisher, 
                                   publication_date, description, book_rating, borrow_count
                            FROM book
                            WHERE book_rating >= 3
                            ORDER BY borrow_count DESC";

                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                var book = new BookInfo
                                {
                                    BookId = Convert.ToInt32(reader["book_id"]),
                                    Title = reader["title"].ToString() ?? string.Empty,
                                    Author = reader["author"] as string,
                                    ISBN = reader["ISBN"] as string,
                                    Publisher = reader["publisher"] as string,
                                    PublicationDate = reader["publication_date"] as DateTime?,
                                    Description = reader["description"] as string,
                                    BookRating = Convert.ToDecimal(reader["book_rating"]),
                                    BorrowCount = Convert.ToInt32(reader["borrow_count"])
                                };
                                HotBooks.Add(book);
                            }
                        }
                    }
                }
                
                _logger.LogInformation("成功获取热门图书列表，共 {Count} 本", HotBooks.Count);
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Oracle数据库错误，错误代码: {ErrorCode}", ex.Number);
                ModelState.AddModelError("", $"数据库错误(ORA-{ex.Number}): {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "获取热门图书列表时发生错误");
                ModelState.AddModelError("", "获取热门图书列表时出错: " + ex.Message);
            }
        }
    }
}