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
    public class Preference
    {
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

    }
}
