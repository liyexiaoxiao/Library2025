using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebLibrary.Pages
{
    public class IndexModel : PageModel
    {
        public List<BookViewModel> RecommendedBooks { get; set; }

        public void OnGet()
        {
            // 模拟推荐书籍列表，实际应从数据库获取
            RecommendedBooks = new List<BookViewModel>
            {
                new BookViewModel { Id = 1, Title = "C# 入门经典", CoverUrl = "/images/csharp.jpg", BorrowCount = 1234, Rating = 4.5 },
                new BookViewModel { Id = 2, Title = "ASP.NET Core 实战", CoverUrl = "/images/aspnet.jpg", BorrowCount = 867, Rating = 4.2 },
                new BookViewModel { Id = 3, Title = "算法图解", CoverUrl = "/images/algorithm.jpg", BorrowCount = 1423, Rating = 4.8 },
                // 添加更多数据
            };
        }

        public class BookViewModel
        {
            public int Id { get; set; }
            public string Title { get; set; }
            public string CoverUrl { get; set; }
            public int BorrowCount { get; set; }
            public double Rating { get; set; }
        }
    }
}
