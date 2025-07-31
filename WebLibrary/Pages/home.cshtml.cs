using Microsoft.AspNetCore.Mvc.RazorPages;
using Scroll.Models;
using Scroll.Services;

namespace WebLibrary.Pages
{
    public class IndexModel : PageModel
    {
        private readonly ICurated _curated;
        private readonly IPreference _preference;
        private readonly ITop _top;

        public List<BookList>? RecommendedBooks { get; set; }

        public IndexModel(ICurated curated, IPreference preference, ITop top)
        {
            _curated = curated; // 就在这里赋值
            _preference = preference;
            _top = top;
        }

        public void OnGet()
        {
            RecommendedBooks = _top.TopList();
            //RecommendedBooks = new List<BookList>
            //{
            //    new BookList { BookID = 1, Title = "C# 入门经典", CoverUrl = "/images/csharp.jpg", BorrowCount = 1234, Rating = 4.5f },
            //    new BookList { BookID = 2, Title = "ASP.NET Core 实战", CoverUrl = "/images/aspnet.jpg", BorrowCount = 867, Rating = 4.2f },
            //    new BookList { BookID = 3, Title = "算法图解", CoverUrl = "/images/algorithm.jpg", BorrowCount = 1423, Rating = 4.8f },
            //    // 添加更多数据
            //};
        }
    }
}
