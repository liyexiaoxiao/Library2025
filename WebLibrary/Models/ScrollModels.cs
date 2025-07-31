using System;

namespace Scroll.Models
{
    using UserType = Decimal;
    using CategoryType = Int64;
    using BookType = Int64;
    using TitleType = String;
    using RatingType = Single;
    using HotnessType = Single;
    using ImageType = byte[];

    public class BorrowList
    {
        public UserType UserID { get; set; }
        public DateTime BorrowDate { get; set; }
        public BookType BookID { get; set; }
        public TitleType Title { get; set; }
        public CategoryType CategoryID { get; set; }
        public RatingType BookRating { get; set; }
        public ImageType CoverImage { get; set; }
    }

    public class BookList
    {
        public BookType BookID { get; set; }
        public DateTime CategoryID { get; set; }
        public TitleType Title { get; set; }
        public Int64 BorrowCount { get; set; }
        public RatingType Rating { get; set; }
        public HotnessType Score { get; set; }
        public ImageType CoverImage { get; set; }
    }

}