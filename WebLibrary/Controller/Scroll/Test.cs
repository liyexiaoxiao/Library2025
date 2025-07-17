//#define TEST0712
using TEST0712;
using Scroll;

#if TEST0712
public partial class Program
{
    public static void Main()
    {
        List<BorrowRecord> borrowRecords = new List<BorrowRecord>
        {
            new BorrowRecord
            {
                UserId = "U1001",
                ISBN = "978-3-16-148410-0",
                BorrowTime = new DateTime(2023, 5, 10),
                Tags = new List<string> { "Fiction", "Bestseller" },
                Rating = 4.5
            },
            new BorrowRecord
            {
                UserId = "U1002",
                ISBN = "978-1-23-456789-7",
                BorrowTime = new DateTime(2023, 6, 15),
                Tags = new List<string> { "Physics", "Technology" },
                Rating = 3.8
            },
            new BorrowRecord
            {
                UserId = "U1003",
                ISBN = "978-7-52-250956-3",
                BorrowTime = new DateTime(2023, 7, 20),
                Tags = new List<string> { "Astronomy", "History" },
                Rating = 4.7
            },
            new BorrowRecord
            {
                UserId = "U1001",
                ISBN = "978-1-11-222333-4",
                BorrowTime = new DateTime(2023, 8, 5),
                Tags = new List<string> { "Physics", "History" },
                Rating = 4.2
            },
            new BorrowRecord
            {
                UserId = "U1001",
                ISBN = "978-7-52-250956-3",
                BorrowTime = new DateTime(2023, 8, 5),
                Tags = new List<string> { "Astronomy", "History" },
                Rating = 4.7
            }
        };

        // 打印借阅记录
        foreach (var record in borrowRecords)
        {
            Console.WriteLine($"User: {record.UserId}, ISBN: {record.ISBN}, " +
                $"Borrowed on: {record.BorrowTime.ToShortDateString()}, " +
                $"Tags: {string.Join(", ", record.Tags)}, Rating: {record.Rating}");
        }

        var topBooks = Top.GetTopHotBooks(borrowRecords, DateTime.Parse("2023-01-01"), DateTime.Now, 10);
        var topBooksByTag = Top.GetTopHotBooksByTag(borrowRecords, DateTime.Parse("2023-01-01"), DateTime.Now, 5);
        var userHistories = Preference.GetUserBorrowHistories(borrowRecords);
        var userTagCounts = Preference.GetUserTagBorrowCounts(borrowRecords);

        Console.WriteLine("");
        // 打印 topBooks
        Console.WriteLine("=== 热门书籍 ===");
        foreach (var book in topBooks)
        {
            Console.WriteLine($"ISBN: {book.ISBN}, 热度: {book.Hotness}");
        }

        // 打印 topBooksByTag
        Console.WriteLine("\n=== 按标签分类的热门书籍 ===");
        foreach (var tag in topBooksByTag)
        {
            Console.WriteLine($"\n标签: {tag.Key}");
            foreach (var book in tag.Value)
            {
                Console.WriteLine($"  ISBN: {book.ISBN}, 热度: {book.Hotness}");
            }
        }
        // 查看某个用户的标签偏好
        string userId = "U1001";
        Console.WriteLine("\n=== U1001 喜欢的 ===");
        if (userTagCounts.ContainsKey(userId))
        {
            Console.WriteLine($"标签统计 for {userId}:");
            foreach (var tag in userTagCounts[userId])
            {
                Console.WriteLine($"  {tag.Key}: {tag.Value}");
            }
        }
    }
}

#endif