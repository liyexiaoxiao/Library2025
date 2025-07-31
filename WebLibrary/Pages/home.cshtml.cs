using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Data;
using System.Text;

namespace WebLibrary.Pages
{
    public class IndexModel : PageModel
    {
        public List<BookViewModel> RecommendedBooks { get; set; }

        public void OnGet()
        {
            var controller = new YourController(); // 这里换成你实际的 Controller 实例获取方式
            DataTable booksTable = controller.RecommendBooksForUser();

            // 获取封面图映射（bookId => base64String）
            Dictionary<object, string> coverImages = LoadBookCovers(controller);

            RecommendedBooks = new List<BookViewModel>();

            foreach (DataRow row in booksTable.Rows)
            {
                var bookId = row["BOOK_ID"];
                RecommendedBooks.Add(new BookViewModel
                {
                    Id = Convert.ToInt32(bookId),
                    Title = row["TITLE"]?.ToString(),
                    BorrowCount = Convert.ToInt64(row["BORROW_COUNT"]),
                    Rating = Convert.ToDouble(row["BOOK_RATING"]),
                    CoverUrl = coverImages.ContainsKey(bookId)
                        ? coverImages[bookId]
                        : "/images/placeholder.jpg" // 如果没有封面图，使用占位图
                });
            }
        }

        private Dictionary<object, string> LoadBookCovers(YourController controller)
        {
            var coverTable = controller.GetBookCover();
            var result = new Dictionary<object, string>();

            foreach (DataRow row in coverTable.Rows)
            {
                var bookId = row["BOOK_ID"];
                if (row["COVER"] is byte[] blob)
                {
                    string base64Image = "data:image/jpeg;base64," + Convert.ToBase64String(blob);
                    result[bookId] = base64Image;
                }
            }

            return result;
        }

        public class BookViewModel
        {
            public int Id { get; set; }
            public string Title { get; set; }
            public long BorrowCount { get; set; }
            public double Rating { get; set; }
            public string CoverUrl { get; set; }
        }
    }
}
