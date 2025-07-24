// Pages/Admin/DueTimeManagement.cshtml.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebLibrary.Pages.Shared.Models;

namespace WebLibrary.Pages.Admin
{
    public class DueTimeManagementModel : PageModel
    {
        // 绑定前端表单数据
        [BindProperty]
        public RoleBorrowRule StudentRule { get; set; } = new();

        [BindProperty]
        public RoleBorrowRule AdminRule { get; set; } = new();

        [BindProperty]
        public RoleBorrowRule StaffRule { get; set; } = new();

        // 页面加载时，从静态变量读取当前规则
        public void OnGet()
        {
            StudentRule = BorrowRuleManager.StudentRule;
            AdminRule = BorrowRuleManager.AdminRule;
            StaffRule = BorrowRuleManager.StaffRule;
        }

        // 提交表单时，更新静态变量中的规则
        public IActionResult OnPost()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            // 验证基础天数是否在角色限制范围内
            if (StudentRule.BaseBorrowDays < StudentRule.MinDays || StudentRule.BaseBorrowDays > StudentRule.MaxDays)
            {
                ModelState.AddModelError("", "学生基础借阅天数超出范围");
                return Page();
            }
            if (AdminRule.BaseBorrowDays < AdminRule.MinDays || AdminRule.BaseBorrowDays > AdminRule.MaxDays)
            {
                ModelState.AddModelError("", "管理员基础借阅天数超出范围");
                return Page();
            }
            if (StaffRule.BaseBorrowDays < StaffRule.MinDays || StaffRule.BaseBorrowDays > StaffRule.MaxDays)
            {
                ModelState.AddModelError("", "教职工基础借阅天数超出范围");
                return Page();
            }

            // 更新静态规则（保留角色固定值，如最大本数、额外天数）
            StudentRule.MaxBooks = 3; // 强制保留学生最大3本
            StudentRule.ExtraDays = 14;
            BorrowRuleManager.UpdateRule(StudentRule);

            AdminRule.MaxBooks = 7; // 强制保留管理员最大7本
            AdminRule.ExtraDays = 14;
            BorrowRuleManager.UpdateRule(AdminRule);

            StaffRule.MaxBooks = 5; // 强制保留教职工最大5本
            StaffRule.ExtraDays = 14;
            BorrowRuleManager.UpdateRule(StaffRule);

            TempData["Message"] = "规则保存成功";
            return RedirectToPage();
        }
    }
}


