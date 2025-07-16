using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Collections.Generic;
using System.Linq;

namespace WebLibrary.Pages.Books
{
    public class SearchModel : PageModel
    {
        [BindProperty]
        public string SearchKeyword { get; set; }

        [BindProperty]
        public string SearchTitle { get; set; }

        [BindProperty]
        public string SearchAuthor { get; set; }

        [BindProperty]
        public string SearchCategory { get; set; }

        public List<IndexModel.BookItem> SearchResults { get; set; } = new List<IndexModel.BookItem>();

        public void OnGet()
        {
            // 页面初始加载时不显示任何结果
        }

        public void OnPost()
        {
            // 目前先不实现实际搜索功能，只是搭建界面
            // 后续会实现从IndexModel.BookList中搜索的逻辑
            SearchResults = new List<IndexModel.BookItem>();
        }

        public void OnPostAdvancedSearch()
        {
            // 目前先不实现实际搜索功能，只是搭建界面
            // 后续会实现高级搜索的逻辑
            SearchResults = new List<IndexModel.BookItem>();
        }
    }
}