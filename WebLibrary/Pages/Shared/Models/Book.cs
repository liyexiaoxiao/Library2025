namespace WebLibrary.Pages.Shared.Models
{
    public class Book
    {
        public int? BookId { get; set; }
        public string? Title { get; set; } = string.Empty;
        public string? Author { get; set; } = string.Empty;
        public string? ISBN { get; set; } = string.Empty;
        public int? CategoryId { get; set; }
        public string? CategoryName { get; set; } // For displaying category name from join
        public string? Publisher { get; set; } = string.Empty;
        public DateTime? PublicationDate { get; set; }
        public string? Description { get; set; } = string.Empty;
        public decimal? BookRating { get; set; } = 0;
        public int? TotalCopies { get; set; }
        public int? AvailableCopies { get; set; }
        public DateTime? CreateTime { get; set; }
        public DateTime? UpdateTime { get; set; }
    }
}

