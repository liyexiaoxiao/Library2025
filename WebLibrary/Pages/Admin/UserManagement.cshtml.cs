using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Oracle.ManagedDataAccess.Client;
using WebLibrary.Pages.Shared.Models;

namespace WebLibrary.Pages.Admin
{
    [Authorize(Roles = "图书馆管理员")] // 仅管理员可访问
    public class UserManagementModel : PageModel
    {
        private readonly IConfiguration _config;

        // 绑定前端的用户列表数据
        public List<User> Users { get; set; } = new();

        // 构造函数注入配置（用于获取数据库连接字符串）
        public UserManagementModel(IConfiguration config)
        {
            _config = config;
        }

        // GET请求：加载用户列表（支持搜索筛选）
        public void OnGet(string? search)
        {
            // 1. 连接数据库
            using var conn = new OracleConnection(_config.GetConnectionString("OracleDb"));
            conn.Open();

            // 2. 构建查询SQL（支持按用户名搜索）
            var sql = @"
                SELECT user_id, user_name, user_type, status, credit_score 
                FROM users 
                WHERE 1=1";

            // 若有搜索关键词，添加筛选条件
            if (!string.IsNullOrEmpty(search))
            {
                sql += " AND user_name LIKE :search";
            }

            // 3. 执行查询
            using var cmd = new OracleCommand(sql, conn);
            if (!string.IsNullOrEmpty(search))
            {
                cmd.Parameters.Add("search", $"%{search}%"); // 模糊匹配
            }

            using var reader = cmd.ExecuteReader();

            // 4. 读取数据并绑定到Users列表
            while (reader.Read())
            {
                Users.Add(new User
                {
                    UserId = Convert.ToInt32(reader["user_id"]),
                    UserName = reader["user_name"].ToString()!,
                    UserType = reader["user_type"].ToString()! switch
                    {
                        "student" => "学生",
                        "teacher" => "教职工",
                        "admin" => "图书馆管理员",
                        _ => "其他"
                    },
                    Status = reader["status"].ToString()!,
                    CreditScore = Convert.ToInt32(reader["credit_score"])
                });
            }
        }

        // 处理用户状态变更（启用/禁用）
        public IActionResult OnGetChangeStatus(int userId)
        {
            using var conn = new OracleConnection(_config.GetConnectionString("OracleDb"));
            conn.Open();

            // 1. 查询当前状态
            var getCmd = new OracleCommand(
                "SELECT status FROM users WHERE user_id = :id", conn);
            getCmd.Parameters.Add("id", userId);
            var currentStatus = getCmd.ExecuteScalar()?.ToString() ?? "禁用";

            // 2. 切换状态（启用→禁用，禁用→启用）
            var newStatus = currentStatus == "启用" ? "禁用" : "启用";

            // 3. 更新数据库
            var updateCmd = new OracleCommand(
                "UPDATE users SET status = :status WHERE user_id = :id", conn);
            updateCmd.Parameters.Add("status", newStatus);
            updateCmd.Parameters.Add("id", userId);
            updateCmd.ExecuteNonQuery();

            // 4. 重定向回用户列表页（刷新数据）
            return RedirectToPage();
        }
    }
}