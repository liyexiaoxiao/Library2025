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
            try
            {
                // 输出模型状态验证前的基本信息
                Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] 开始处理规则保存请求");

                if (!ModelState.IsValid)
                {
                    // 收集所有模型验证错误
                    var validationErrors = ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToList();

                    // 输出错误日志
                    Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] 模型验证失败: {string.Join("; ", validationErrors)}");

                    // 向用户显示详细错误
                    ModelState.AddModelError("", "表单输入有误，请检查：" + string.Join("; ", validationErrors));
                    return Page();
                }

                // 验证学生基础天数
                if (StudentRule.BaseBorrowDays < StudentRule.MinDays || StudentRule.BaseBorrowDays > StudentRule.MaxDays)
                {
                    string errorMsg = $"学生基础借阅天数超出范围（允许{StudentRule.MinDays}-{StudentRule.MaxDays}天）";
                    Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] 验证失败: {errorMsg}");
                    ModelState.AddModelError("", errorMsg);
                    return Page();
                }

                // 验证管理员基础天数
                if (AdminRule.BaseBorrowDays < AdminRule.MinDays || AdminRule.BaseBorrowDays > AdminRule.MaxDays)
                {
                    string errorMsg = $"管理员基础借阅天数超出范围（允许{AdminRule.MinDays}-{AdminRule.MaxDays}天）";
                    Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] 验证失败: {errorMsg}");
                    ModelState.AddModelError("", errorMsg);
                    return Page();
                }

                // 验证教职工基础天数
                if (StaffRule.BaseBorrowDays < StaffRule.MinDays || StaffRule.BaseBorrowDays > StaffRule.MaxDays)
                {
                    string errorMsg = $"教职工基础借阅天数超出范围（允许{StaffRule.MinDays}-{StaffRule.MaxDays}天）";
                    Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] 验证失败: {errorMsg}");
                    ModelState.AddModelError("", errorMsg);
                    return Page();
                }

                // 输出待保存的规则信息（调试用）
                Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] 准备保存规则 - 学生: {StudentRule.BaseBorrowDays}天, 管理员: {AdminRule.BaseBorrowDays}天, 教职工: {StaffRule.BaseBorrowDays}天");

                // 更新静态规则
                StudentRule.MaxBooks = 3;
                StudentRule.ExtraDays = 14;
                BorrowRuleManager.UpdateRule(StudentRule);

                AdminRule.MaxBooks = 7;
                AdminRule.ExtraDays = 14;
                BorrowRuleManager.UpdateRule(AdminRule);

                StaffRule.MaxBooks = 5;
                StaffRule.ExtraDays = 14;
                BorrowRuleManager.UpdateRule(StaffRule);

                // 保存成功日志
                Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] 规则保存成功");
                TempData["Message"] = "规则保存成功";
                return RedirectToPage();
            }
            catch (Exception ex)
            {
                // 捕获并输出异常信息
                string errorMsg = $"保存规则时发生错误: {ex.Message}";
                Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] 错误: {errorMsg}");
                Console.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] 堆栈跟踪: {ex.StackTrace}");

                ModelState.AddModelError("", "系统错误，请稍后重试");
                return Page();
            }
        }

    }
}


