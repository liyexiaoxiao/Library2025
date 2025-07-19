using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace WebLibrary.Pages
{
    public class _LayoutModel : PageModel
    {
        public string? UserName { get; set; }
        public bool IsAdmin { get; set; }

        public void OnGet()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                // 使用FindFirstValue简化代码，避免空引用错误
                UserName = User.FindFirstValue(ClaimTypes.Name);
                IsAdmin = User.FindFirstValue(ClaimTypes.Role) == "图书馆管理员";
            }
        }
    }
}