using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Oracle.ManagedDataAccess.Client;
using System.Data;

namespace WebLibrary.Pages.Review
{
    [Authorize]
    public class MyReviewsModel : PageModel
    {
        private readonly IConfiguration _config;
        private readonly ILogger<MyReviewsModel> _logger;

        public MyReviewsModel(IConfiguration config, ILogger<MyReviewsModel> logger)
        {
            _config = config;
            _logger = logger;
        }

        public List<Comment> Comments { get; set; } = new List<Comment>();

        public async Task OnGetAsync()
        {
            var userId = User.FindFirst("UserId")?.Value;
            if (userId == null)
            {
                return;
            }

            try
            {
                using (var conn = new OracleConnection(_config.GetConnectionString("OracleDb")))
                {
                    await conn.OpenAsync();

                    using var cmd = new OracleCommand(
                        @"SELECT c.comment_id, c.content, c.rating, c.comment_date, 
                                 b.book_id, b.title, 
                                 u.user_id, u.user_name
                          FROM comments c
                          JOIN book b ON c.book_id = b.book_id
                          JOIN users u ON c.user_id = u.user_id
                          WHERE c.user_id = :user_id
                          ORDER BY c.comment_date DESC", conn);

                    cmd.Parameters.Add("user_id", OracleDbType.Int32).Value = int.Parse(userId);

                    using (var reader = await cmd.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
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
                _logger.LogError(ex, "获取用户评论时出错");
                Comments = new List<Comment>();
            }
        }

        public async Task<IActionResult> OnPostDeleteAsync(int id)
        {
            var userIdClaim = User.FindFirst("UserId");
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out int userId))
            {
                return RedirectToPage("/Account/Login");
            }

            try
            {
                using (var conn = new OracleConnection(_config.GetConnectionString("OracleDb")))
                {
                    await conn.OpenAsync();

                    using (var transaction = await conn.BeginTransactionAsync())
                    {
                        try
                        {
                            // 1. 获取评论关联的图书ID
                            int bookId;
                            using (var getBookCmd = new OracleCommand(
                                "SELECT book_id FROM comments WHERE comment_id = :comment_id AND user_id = :user_id",
                                conn))
                            {
                                getBookCmd.Parameters.Add("comment_id", OracleDbType.Int32).Value = id;
                                getBookCmd.Parameters.Add("user_id", OracleDbType.Int32).Value = userId;
                                bookId = Convert.ToInt32(await getBookCmd.ExecuteScalarAsync());
                            }

                            // 2. 删除评论
                            using (var deleteCmd = new OracleCommand(
                                "DELETE FROM comments WHERE comment_id = :comment_id AND user_id = :user_id",
                                conn))
                            {
                                deleteCmd.Parameters.Add("comment_id", OracleDbType.Int32).Value = id;
                                deleteCmd.Parameters.Add("user_id", OracleDbType.Int32).Value = userId;
                                await deleteCmd.ExecuteNonQueryAsync();
                            }

                            // 3. 安全更新图书评分
                            using (var updateCmd = new OracleCommand(
                       @"UPDATE book SET book_rating = 
                            CASE 
                                WHEN (SELECT COUNT(*) FROM comments WHERE book_id = :book_id) = 0 THEN NULL
                                ELSE GREATEST(1, LEAST(5, 
                                    (SELECT AVG(rating) FROM comments WHERE book_id = :book_id)
                                ))
                            END
                        WHERE book_id = :book_id",
                       conn))
                            {
                                updateCmd.BindByName = true;
                                updateCmd.Parameters.Add("book_id", OracleDbType.Int32).Value = bookId;
                                await updateCmd.ExecuteNonQueryAsync();
                            }

                            await transaction.CommitAsync();
                            return RedirectToPage();
                        }
                        catch (Exception ex)
                        {
                            await transaction.RollbackAsync();
                            _logger.LogError(ex, "删除评论时出错");
                            ModelState.AddModelError("", "删除评论时出错: " + ex.Message);
                            return Page();
                        }
                    }
                }
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Oracle数据库错误，错误代码: {ErrorCode}", ex.Number);
                ModelState.AddModelError("", $"数据库错误(ORA-{ex.Number}): {ex.Message}");
                return Page();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "删除评论时发生未知错误");
                ModelState.AddModelError("", "删除评论时出错: " + ex.Message);
                return Page();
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