using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using WebLibrary.Pages.Shared.Utils;   // NotificationService
using System.Collections.Generic;

namespace WebLibrary.Pages.Admin
{
    public class NotificationManagementModel : PageModel
    {
        public List<string> Roles { get; } = new() { "Student", "Librarian", "Staff" };

        [BindProperty] public string TargetType { get; set; } = "All"; // All/Role/User
        [BindProperty] public string? Role { get; set; }               // 角色
        [BindProperty] public string? UserId { get; set; }             // 指定用户ID
        [BindProperty] public string Content { get; set; } = "";       // 通知内容

        private readonly NotificationService _notificationService;
        public NotificationManagementModel(NotificationService notificationService)
        {
            _notificationService = notificationService;
        }

        public void OnGet()
        {
            // nothing
        }

        public IActionResult OnPost()
        {
            if (string.IsNullOrWhiteSpace(Content))
            {
                TempData["Message"] = "请填写通知内容";
                return Page();
            }

            switch (TargetType)
            {
                case "All":
                    _notificationService.SendToAll(Content);
                    TempData["Message"] = "已发送给所有用户。";
                    break;

                case "Role":
                    if (string.IsNullOrEmpty(Role))
                    {
                        TempData["Message"] = "请选择一个角色。";
                    }
                    else
                    {
                        _notificationService.SendToRole(Role, Content);
                        TempData["Message"] = $"已发送给角色「{Role}」。";
                    }
                    break;

                case "User":
                    // Role 需要通过表单绑定，否则为 null，确保它有值
                    if (!string.IsNullOrEmpty(Role) && !string.IsNullOrEmpty(UserId))
                    {
                        _notificationService.SendToUser(role: Role, userId: UserId, content: Content);
                    }
                    else
                    {
                        TempData["Message"] = "请填写角色和用户ID。";
                    }
                    break;

                default:
                    TempData["Message"] = "未知的接收类型。";
                    break;
            }

            return RedirectToPage();
        }
    }
}
