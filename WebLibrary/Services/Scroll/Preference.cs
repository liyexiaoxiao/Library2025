using System.Collections.Generic;
using System.Data;
using System.Linq;
using Scroll.Database;
using Scroll.Models;
using Scroll.Utilities;

namespace Scroll.Services
{
    using UserType = Decimal;
    using CategoryType = Int64;

    public interface IPreference
    {

        List<BorrowList> History(UserType userID);

        Int64[] Interest(UserType userID);
    }

    public class Preference : IPreference
    {
        private readonly IScrollDB _repository;

        public Preference(IScrollDB repository)
        {
            _repository = repository;
        }

        public static DataTable GetUserBorrowHistory(DataTable borrowTable, UserType userId)
        {
            var filtered = borrowTable.AsEnumerable()
                .Where(row => row.Field<UserType>("USER_ID") == userId);

            DataTable result = borrowTable.Clone(); // 复制结构

            foreach (var row in filtered)
            {
                result.ImportRow(row);
            }

            return result;
        }

        public static DataTable GetUserCategoryVector(DataTable borrowTable)
        {

            // 获取所有不同的 CATEGORY_ID（整数）
            var categorySet = borrowTable.AsEnumerable()
                .Select(row => row.Field<Int64>("CATEGORY_ID"))
                .Distinct()
                .OrderBy(id => id)
                .ToList();

            int maxCategoryId = (int)categorySet.Max();
            int vectorSize = maxCategoryId + 1;

            // 构建用户向量映射
            Dictionary<UserType, CategoryType[]> userVectors = new Dictionary<UserType, CategoryType[]>();

            foreach (DataRow row in borrowTable.Rows)
            {
                UserType userId = row.Field<UserType>("USER_ID");
                CategoryType categoryId = Convert.ToInt32(row.Field<CategoryType>("CATEGORY_ID")); // ensure index is int

                if (!userVectors.ContainsKey(userId))
                {
                    userVectors[userId] = new CategoryType[vectorSize];
                }

                userVectors[userId][categoryId]++;
            }

            // 构造结果 DataTable
            DataTable result = new DataTable();
            result.Columns.Add("USER_ID", typeof(UserType));
            result.Columns.Add("CATEGORY_VECTOR", typeof(CategoryType[]));

            foreach (var kvp in userVectors)
            {
                DataRow row = result.NewRow();
                row["USER_ID"] = kvp.Key;
                row["CATEGORY_VECTOR"] = kvp.Value;
                result.Rows.Add(row);
            }

            return result;
        }

        public List<BorrowList> History(UserType userID)
        {
            var borrowTable = _repository.GetMergedBookRecords();
            // 只记录一定时期内观看历史，一定无需 Trigger
            var borrowHistoryTable = GetUserBorrowHistory(borrowTable, userID);
            var borrowHistoryList = DataTableConverter.ConvertToBorrowList(borrowHistoryTable);
            foreach (var book in borrowHistoryList)
                book.CoverImage = _repository.GetCover(book.BookID);

            return borrowHistoryList;
        }

        public Int64[] Interest(UserType userID)
        {
            // TODO 后期可以利用 Trigger 更新，进行查询
            // TODO 阅读兴趣随时间变化权重考虑。
            var borrowTable = _repository.GetMergedBookRecords();
            var userCategoryVector = GetUserCategoryVector(borrowTable);
            var rows = userCategoryVector.AsEnumerable()
                        .Where(row => row.Field<UserType>("USER_ID") == userID)
                        .ToList();

            if (rows.Count == 0)
                throw new ArgumentException($"No user found with ID {userID}");
            if (rows.Count > 1)
                throw new InvalidOperationException($"Multiple users found with ID {userID}");

            var categoryVector = rows[0].Field<Int64[]>("CATEGORY_VECTOR");

            if (categoryVector == null)
                throw new InvalidOperationException($"CATEGORY_VECTOR is null for user ID {userID}");

            return categoryVector;
        }
    }
}
