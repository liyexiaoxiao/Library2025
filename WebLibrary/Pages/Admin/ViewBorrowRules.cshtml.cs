using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebLibrary.Pages.Shared.Models;

namespace WebLibrary.Pages.Admin
{
    public class ViewBorrowRulesModel : PageModel
    {
        // 公开规则模型供前端访问
        public RoleBorrowRule StudentRule { get; set; } = new();
        public RoleBorrowRule AdminRule { get; set; } = new();
        public RoleBorrowRule StaffRule { get; set; } = new();

        // 页面加载时从静态变量读取当前规则
        public void OnGet()
        {
            // 直接从静态管理器获取最新规则（会随设置页面的修改自动更新）
            StudentRule = BorrowRuleManager.StudentRule;
            AdminRule = BorrowRuleManager.AdminRule;
            StaffRule = BorrowRuleManager.StaffRule;
        }
    }
}
