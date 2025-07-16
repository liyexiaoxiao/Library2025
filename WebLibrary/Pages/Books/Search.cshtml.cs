using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System;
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
            // 执行基本搜索
            if (!string.IsNullOrWhiteSpace(SearchKeyword))
            {
                SearchResults = IndexModel.BookList
                    .Where(book => book.Title.Contains(SearchKeyword, StringComparison.OrdinalIgnoreCase) ||
                                   book.Author.Contains(SearchKeyword, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }
            else
            {
                SearchResults = new List<IndexModel.BookItem>();
            }
        }

        public void OnPostAdvancedSearch()
        {
            // 执行高级搜索
            var results = IndexModel.BookList.AsEnumerable();

            if (!string.IsNullOrWhiteSpace(SearchTitle))
            {
                results = results.Where(book => book.Title.Contains(SearchTitle, StringComparison.OrdinalIgnoreCase));
            }

            if (!string.IsNullOrWhiteSpace(SearchAuthor))
            {
                results = results.Where(book => book.Author.Contains(SearchAuthor, StringComparison.OrdinalIgnoreCase));
            }

            // 注意：这里需要扩展BookItem类来包含Category属性，或者使用其他方式处理分类筛选
            // 目前暂时忽略SearchCategory的筛选

            SearchResults = results.ToList();
        }
    }
}