using System.Collections.Generic;
using Scroll.Models;
using System.Data;

namespace Scroll.Utilities
{
    using UserType = Decimal;
    using CategoryType = Int64;
    using BookType = Int64;
    using TitleType = String;
    using RatingType = Single;
    using HotnessType = Single;

    public static class DataTableConverter
    {
        public static List<BorrowList> ConvertToBorrowList(DataTable dataTable)
        {
            List<BorrowList> borrowRecords = new List<BorrowList>();

            foreach (DataRow row in dataTable.Rows)
            {
                BorrowList record = new BorrowList
                {
                    UserID = row["UserID"] is DBNull ? default(UserType) : (UserType)row["UserID"],
                    BorrowDate = row["BorrowDate"] is DBNull ? DateTime.MinValue : (DateTime)row["BorrowDate"],
                    BookID = row["BookID"] is DBNull ? default(BookType) : (BookType)row["BookID"],
                    Title = row["Title"] is DBNull ? default(TitleType) : (TitleType)row["Title"],
                    CategoryID = row["CategoryID"] is DBNull ? default(CategoryType) : (CategoryType)row["CategoryID"],
                    BookRating = row["BookRating"] is DBNull ? default(RatingType) : (RatingType)row["BookRating"]
                };

                borrowRecords.Add(record);
            }

            return borrowRecords;
        }

        public static List<BookList> ConvertToBookList(DataTable dataTable)
        {
            List<BookList> bookLists = new List<BookList>();

            foreach (DataRow row in dataTable.Rows)
            {
                BookList book = new BookList
                {
                    BookID = row["BookID"] is DBNull ? default(BookType) : (BookType)row["BookID"],
                    CategoryID = row["CategoryID"] is DBNull ? DateTime.MinValue : (DateTime)row["CategoryID"],
                    Title = row["Title"] is DBNull ? default(TitleType) : (TitleType)row["Title"],
                    BorrowCount = row["BorrowCount"] is DBNull ? 0 : Convert.ToInt64(row["BorrowCount"]),
                    Rating = row["Rating"] is DBNull ? default(RatingType) : (RatingType)row["Rating"],
                    Score = row["Score"] is DBNull ? default(HotnessType) : (HotnessType)row["Score"]
                };

                bookLists.Add(book);
            }

            return bookLists;
        }
    }
}