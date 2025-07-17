namespace WebLibrary.Pages.Shared.Models
{
    public class BookCopy
    {
        // 对应 BOOK_COPY.COPY_ID
        public int CopyId { get; set; }
        // 对应 BOOK_COPY.BOOK_ID
        public int BookId { get; set; }
        // 对应 BOOK_COPY.IS_AVAILABLE
        public bool IsAvailable { get; set; }
        // 对应 BOOK_COPY.BORROW_DATE
        public DateTime? BorrowDate { get; set; }
        // 对应 BOOK_COPY.RETURN_DATE
        public DateTime? ReturnDate { get; set; }
    }
}
