using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Oracle.ManagedDataAccess.Client;
using System.Collections.Generic;
using System.Data;

namespace WebLibrary.Pages.Review
{
    public class IndexModel : PageModel
    {
        private readonly IConfiguration _config;
        
        public List<Comment> Comments { get; set; } = new List<Comment>();

        public IndexModel(IConfiguration config)
        {
            _config = config;
        }

        public void OnGet()
        {
            try
            {
                using (var conn = new OracleConnection(_config.GetConnectionString("OracleDb")))
                {
                    conn.Open();
                    
                    using var cmd = new OracleCommand(
                        @"SELECT c.comment_id, c.content, c.rating, c.comment_date, 
                                 b.book_id, b.title, 
                                 u.user_id, u.user_name
                          FROM comments c
                          JOIN book b ON c.book_id = b.book_id
                          JOIN users u ON c.user_id = u.user_id
                          ORDER BY c.comment_date DESC
                          FETCH FIRST 10 ROWS ONLY", conn);

                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            Comments.Add(new Comment
                            {
                                CommentId = reader.GetInt32("comment_id"),
                                Content = reader.IsDBNull("content") ? "" : reader.GetString("content"),
                                Rating = reader.GetInt32("rating"),
                                CommentDate = reader.GetDateTime("comment_date"),
                                BookId = reader.GetInt32("book_id"),
                                BookTitle = reader.IsDBNull("title") ? "无标题" : reader.GetString("title"),
                                UserId = reader.GetInt32("user_id"),
                                Username = reader.IsDBNull("user_name") ? "匿名用户" : reader.GetString("user_name")
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                // 确保Comments不为null
                Comments = new List<Comment>();
                Console.WriteLine($"数据库查询错误: {ex.Message}");
            }
        }

        public class Comment
        {
            public int CommentId { get; set; }
            public string? Content { get; set; }
            public int Rating { get; set; }
            public DateTime CommentDate { get; set; }
            public int BookId { get; set; }
            public string? BookTitle { get; set; }
            public int UserId { get; set; }
            public string? Username { get; set; }
        }
    }
}