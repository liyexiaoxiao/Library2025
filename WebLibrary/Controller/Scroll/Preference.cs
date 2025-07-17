using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using TEST0712;

namespace Scroll
{
    public class Preference
    {
        public static Dictionary<string, List<BorrowRecord>>
        GetUserBorrowHistories(List<BorrowRecord> records)
        {
            return records
                .GroupBy(r => r.UserId)
                .ToDictionary(g => g.Key, g => g.ToList());
        }
        public static Dictionary<string, Dictionary<string, int>> GetUserTagBorrowCounts(List<BorrowRecord> records)
        {
            // 用户ID -> 标签 -> 借阅次数
            var result = new Dictionary<string, Dictionary<string, int>>();

            foreach (var record in records)
            {
                if (!result.ContainsKey(record.UserId))
                    result[record.UserId] = new Dictionary<string, int>();

                foreach (var tag in record.Tags)
                {
                    if (!result[record.UserId].ContainsKey(tag))
                        result[record.UserId][tag] = 0;

                    result[record.UserId][tag]++;
                }
            }

            return result;
        }
    }
}
