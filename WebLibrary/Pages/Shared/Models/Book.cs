namespace WebLibrary.Pages.Shared.Models
{
    public class Book
    {
        // 对应 BOOK.BOOK_ID
        public int BookId { get; set; }

        // 对应 BOOK.TITLE
        public string Title { get; set; } = string.Empty;

        // 对应 BOOK.AUTHOR
        public string Author { get; set; } = string.Empty;

        // 对应 BOOK.ISBN
        public string ISBN { get; set; } = string.Empty;

        // 对应 BOOK.PUBLISHER
        public string Publisher { get; set; } = string.Empty;

        // 对应 BOOK.PUBLICATION_DATE
        public DateTime? PublicationDate { get; set; }

        // 对应 BOOK.CATEGORY_ID
        public int CategoryId { get; set; }

        // 对应 BOOK.DESCRIPTION
        public string Description { get; set; } = string.Empty;

        // 对应 BOOK.TOTAL_COPIES
        public int TotalCopies { get; set; }

        // 对应 BOOK.AVAILABLE_COPIES
        public int AvailableCopies { get; set; }

        // 对应 BOOK.BOOK_RATING
        public double BookRating { get; set; } = 0;

        public string CategoryName { get; set; } = "";
    }
}
