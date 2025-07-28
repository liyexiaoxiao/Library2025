using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Scroll
{
    using UserType = Decimal;
    using CategoryType = Int64;
    using BookType = Int64;
    using RatingType = Single;
    using HotnessType = Single;
    
    internal class Curated
    {
        public static DataTable RecommendBooksForUser(
            DataTable borrowTable,
            UserType userId,
            DateTime startDate,
            DateTime endDate)
        {
            // 1. 获取全站热门书籍（含热度值）
            DataTable hotBooksTable = Top.GetTopHotBooks(borrowTable, startDate, endDate);

            // 2. 获取所有用户的阅读偏好向量
            DataTable userVectorTable = Preference.GetUserCategoryVector(borrowTable);

            // 3. 查找当前用户向量
            DataRow userRow = userVectorTable.AsEnumerable()
                .FirstOrDefault(r => r.Field<UserType>("USER_ID") == userId);

            if (userRow == null)
                return new DataTable(); // 用户不存在或没借过书

            CategoryType[] userVector = (CategoryType[])userRow["CATEGORY_VECTOR"];

            // 4. 为每本书计算推荐值 = 用户兴趣值 * 热度
            var scoredBooks = hotBooksTable.AsEnumerable()
                .Select(row =>
                {
                    BookType bookId = row.Field<BookType>("BOOK_ID");
                    CategoryType categoryId = row.Field<CategoryType>("CATEGORY_ID");

                    HotnessType hotness = row.Field<HotnessType>("Hotness");
                    Int64 userInterest = (categoryId < userVector.Length) ? userVector[categoryId] : 0;

                    HotnessType recommendScore = userInterest * hotness;

                    Int64 borrowCount = row.Field<Int64>("BORROW_COUNT");
                    RatingType bookRating = row.Field<RatingType>("BOOK_RATING");

                    return new
                    {
                        BOOK_ID = bookId,
                        CATEGORY_ID = categoryId,
                        BORROW_COUNT = borrowCount,
                        BOOK_RATING = bookRating,
                        //Hotness = hotness,
                        //UserInterest = userInterest,
                        RecommendScore = recommendScore
                    };
                })
                .OrderByDescending(x => x.RecommendScore)
                .Where(x => x.RecommendScore > 0); // 排除对用户毫无兴趣的书籍

            // 5. 构造结果 DataTable
            DataTable result = new DataTable();
            result.Columns.Add("BOOK_ID", typeof(BookType));
            result.Columns.Add("CATEGORY_ID", typeof(CategoryType));
            //result.Columns.Add("Hotness", typeof(HotnessType));
            //result.Columns.Add("UserInterest", typeof(Int64));
            result.Columns.Add("BORROW_COUNT", typeof(Int64));
            result.Columns.Add("BOOK_RATING", typeof(RatingType));
            result.Columns.Add("RecommendScore", typeof(HotnessType));

            foreach (var item in scoredBooks)
            {
                //result.Rows.Add(item.BOOK_ID, item.CATEGORY_ID, item.Hotness, item.UserInterest, item.RecommendScore);
                result.Rows.Add(item.BOOK_ID, item.CATEGORY_ID, item.BORROW_COUNT, item.BOOK_RATING, item.RecommendScore);

            }

            return result;
        }

    }
}
