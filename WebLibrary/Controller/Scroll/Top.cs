using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

using TEST0712;

namespace Scroll
{
    public class Top
    {
        public static double Hotness(int borrowCount, double rating)
        {
            return borrowCount * 0.7 + rating * 10 * 0.3;  // 举例：70% 借阅量 + 30% 评分
        }

        public static List<(string ISBN, double Hotness)>
        GetTopHotBooks(
            List<BorrowRecord> records,
            DateTime startTime,
            DateTime endTime,
            int topN)
        {
            // 筛选时间范围内的记录
            var filtered = records
                .Where(r => r.BorrowTime >= startTime && r.BorrowTime <= endTime)
                .ToList();

            // 统计每本书的借阅次数和平均评分
            var grouped = filtered
                .GroupBy(r => r.ISBN)
                .Select(g =>
                {
                    int borrowCount = g.Count();
                    double avgRating = g.Average(r => r.Rating);
                    double hotness = Hotness(borrowCount, avgRating);
                    return (ISBN: g.Key, Hotness: hotness);
                })
                .OrderByDescending(x => x.Hotness)
                .Take(topN)
                .ToList();

            return grouped;
        }

        public static Dictionary<string, List<(string ISBN, double Hotness)>> 
        GetTopHotBooksByTag(
            List<BorrowRecord> records,
            DateTime startTime,
            DateTime endTime,
            int topNPerTag)
        {
            // 筛选时间范围内的记录
            var filtered = records
                .Where(r => r.BorrowTime >= startTime && r.BorrowTime <= endTime)
                .ToList();

            // 中间结构：ISBN -> 借阅次数和平均评分
            var bookStats = filtered
                .GroupBy(r => r.ISBN)
                .Select(g =>
                {
                    int borrowCount = g.Count();
                    double avgRating = g.Average(r => r.Rating);
                    double hotness = Hotness(borrowCount, avgRating);
                    var allTags = g.SelectMany(r => r.Tags).Distinct();  // 所有标签
                    return new { ISBN = g.Key, Hotness = hotness, Tags = allTags };
                });

            // 构建标签->热门书籍表
            var tagMap = new Dictionary<string, List<(string ISBN, double Hotness)>>();

            foreach (var book in bookStats)
            {
                foreach (var tag in book.Tags)
                {
                    if (!tagMap.ContainsKey(tag))
                        tagMap[tag] = new List<(string, double)>();

                    tagMap[tag].Add((book.ISBN, book.Hotness));
                }
            }

            // 排序并截断
            var result = new Dictionary<string, List<(string, double)>>();

            foreach (var kvp in tagMap)
            {
                var top = kvp.Value
                    .OrderByDescending(x => x.Item2)
                    .Take(topNPerTag)
                    .ToList();
                result[kvp.Key] = top;
            }

            return result;
        }

    }
}
