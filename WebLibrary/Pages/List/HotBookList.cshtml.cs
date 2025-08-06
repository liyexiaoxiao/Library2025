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
        public Dictionary<string, List<BookInfo>> CategoryHotBooks { get; set; } = new Dictionary<string, List<BookInfo>>();

        public class BookInfo
        {
            public int BookId { get; set; }
            public string Title { get; set; } = string.Empty;
            public string? Author { get; set; }
            public string? ISBN { get; set; }
            public string? Publisher { get; set; }
            public DateTime? PublicationDate { get; set; }
            public string? Description { get; set; }
            public int CategoryId { get; set; }
            public string? CategoryName { get; set; }
            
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
                    
                    // 获取全站热门图书
                    using (var cmd = new OracleCommand())
                    {
                        cmd.Connection = conn;
                        cmd.BindByName = true;
                        cmd.CommandText = @"
                            SELECT b.book_id, b.title, b.author, b.ISBN, b.publisher, 
                                   b.publication_date, b.description, b.book_rating, 
                                   b.borrow_count, b.category_id, c.category_name
                            FROM book b
                            JOIN category c ON b.category_id = c.category_id
                            WHERE b.book_rating >= 3
                            ORDER BY b.borrow_count DESC";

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
                                    BorrowCount = Convert.ToInt32(reader["borrow_count"]),
                                    CategoryId = Convert.ToInt32(reader["category_id"]),
                                    CategoryName = reader["category_name"].ToString()
                                };
                                HotBooks.Add(book);
                            }
                        }
                    }

                    // 获取每个分类的热门图书
                    using (var cmd = new OracleCommand())
                    {
                        cmd.Connection = conn;
                        cmd.BindByName = true;
                        cmd.CommandText = @"
                            WITH ranked_books AS (
                                SELECT 
                                    b.book_id, b.title, b.author, b.ISBN, b.publisher, 
                                    b.publication_date, b.description, b.book_rating, 
                                    b.borrow_count, b.category_id, c.category_name,
                                    ROW_NUMBER() OVER (PARTITION BY b.category_id ORDER BY b.borrow_count DESC) as rank
                                FROM book b
                                JOIN category c ON b.category_id = c.category_id
                                WHERE b.book_rating >= 3
                            )
                            SELECT * FROM ranked_books WHERE rank <= 3";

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
                                    BorrowCount = Convert.ToInt32(reader["borrow_count"]),
                                    CategoryId = Convert.ToInt32(reader["category_id"]),
                                    CategoryName = reader["category_name"].ToString()
                                };

                                if (!CategoryHotBooks.ContainsKey(book.CategoryName))
                                {
                                    CategoryHotBooks[book.CategoryName] = new List<BookInfo>();
                                }
                                CategoryHotBooks[book.CategoryName].Add(book);
                            }
                        }
                    }
                }
                
                _logger.LogInformation("成功获取热门图书列表，全站热门 {Count} 本，分类热门 {CategoryCount} 类", 
                    HotBooks.Count, CategoryHotBooks.Count);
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