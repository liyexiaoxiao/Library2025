using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Oracle.ManagedDataAccess.Client;
using System.ComponentModel.DataAnnotations;

namespace WebLibrary.Pages.Review
{
    [Authorize]
    public class CreateReviewModel : PageModel
    {
        private readonly IConfiguration _config;
        private readonly ILogger<CreateReviewModel> _logger;

        public CreateReviewModel(IConfiguration config, ILogger<CreateReviewModel> logger)
        {
            _config = config;
            _logger = logger;
        }

        [BindProperty]
        public ReviewInput Input { get; set; } = new ReviewInput();

        public class ReviewInput
        {
            [Required(ErrorMessage = "请选择图书")]
            public int BookId { get; set; }

            [Required(ErrorMessage = "请选择评分")]
            [Range(1, 5, ErrorMessage = "评分必须在1-5之间")]
            public int Rating { get; set; } = 3;

            [Required(ErrorMessage = "评论内容不能为空")]
            [StringLength(500, ErrorMessage = "评论内容不能超过500个字符")]
            public string Content { get; set; } = "";
        }

        public void OnGet()
        {
        }

        public IActionResult OnPost()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var userId = User.FindFirst("UserId")?.Value;
            if (userId == null)
            {
                return RedirectToPage("/Account/Login");
            }

            try
            {
                using (var conn = new OracleConnection(_config.GetConnectionString("OracleDb")))
                {
                    conn.Open();
                    
                    // 添加事务处理确保数据一致性
                    using (var transaction = conn.BeginTransaction())
                    {
                        try
                        {
                            var cmd = new OracleCommand(
                                "INSERT INTO Comments (comment_id, user_id, book_id, content, comment_date, rating) " +
                                "VALUES (COMMENTS_SEQ.NEXTVAL, :user_id, :book_id, :content, SYSDATE, :rating)", conn);
                            
                            cmd.BindByName = true; // 明确指定按名称绑定参数
                            
                            cmd.Parameters.Add("user_id", OracleDbType.Int32).Value = int.Parse(userId);
                            cmd.Parameters.Add("book_id", OracleDbType.Int32).Value = Input.BookId;
                            cmd.Parameters.Add("content", OracleDbType.NClob).Value = Input.Content;
                            cmd.Parameters.Add("rating", OracleDbType.Int32).Value = Input.Rating;
                            
                            int rowsAffected = cmd.ExecuteNonQuery();
                            
                            if (rowsAffected == 1)
                            {
                                transaction.Commit();
                                _logger.LogInformation("评论添加成功，图书ID: {BookId}, 用户ID: {UserId}", Input.BookId, userId);
                                return RedirectToPage("/Review/Index");
                            }
                            else
                            {
                                transaction.Rollback();
                                _logger.LogError("评论添加失败，影响行数: {RowsAffected}", rowsAffected);
                                ModelState.AddModelError("", "提交评论失败，请重试");
                            }
                        }
                        catch (Exception ex)
                        {
                            transaction.Rollback();
                            _logger.LogError(ex, "提交评论时发生数据库错误");
                            ModelState.AddModelError("", "提交评论时出错: " + ex.Message);
                        }
                    }
                }
            }
            catch (OracleException ex)
            {
                _logger.LogError(ex, "Oracle数据库错误，错误代码: {ErrorCode}", ex.Number);
                ModelState.AddModelError("", $"数据库错误(ORA-{ex.Number}): {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "提交评论时发生未知错误");
                ModelState.AddModelError("", "提交评论时出错: " + ex.Message);
            }
            
            return Page();
        }
    }
}