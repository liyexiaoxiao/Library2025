//#define TESTScroll
using Scroll;
using System;
using System.Data;
using System.Configuration;
using Oracle.ManagedDataAccess.Client;
using System.Text;
using static Scroll.DBDebug;

#if TESTScroll

// 示例使用
class Program
{
    public static DataTable GetMergedRecord(OracleConnection conn)
    {
        string sql = @"
        SELECT 
            BR.USER_ID, 
            BR.BORROW_DATE,
            B.BOOK_ID,
            B.CATEGORY_ID,
            B.BOOK_RATING
        FROM 
            BORROWRECORD BR
        JOIN 
            COPY C ON BR.COPY_ID = C.COPY_ID
        JOIN 
            BOOK B ON C.BOOK_ID = B.BOOK_ID
        ";

        OracleCommand cmd = new OracleCommand(sql, conn);
        DataTable table = new DataTable();
        using (OracleDataAdapter adapter = new OracleDataAdapter(cmd))
        {
            adapter.Fill(table);
        }

        return table;
    }

    static void Main()
    {
        var builder = new OracleConnectionStringBuilder
        {
            UserID = "Administrator",
            Password = "10.tongji.edu.cn",
            DataSource = "47.99.137.10:1521/ORCLPDB1"  // HOST:PORT/SERVICE_NAME
        };
        using (OracleConnection conn = new OracleConnection(builder.ToString()))
        {
            conn.Open();
            Console.WriteLine("已连接到数据库。\n");

            //// 数据库信息测试
            //ShowAllTables(conn);
            //ShowAllFKs(conn);
            //ShowTable(conn, "BOOK_COVER");
            //string outputFilePath = "F:\\同济大学\\第4学期\\35_DB\\testimgs\\download";
            //DownloadBookCover(conn, 10001, outputFilePath);

            //// 获取简略数据
            //Console.WriteLine("====== 所有借阅记录 ======\n");
            //var borrowTable = GetMergedRecord(conn);
            //PrintDataTable(borrowTable);
            //Console.WriteLine("\n");

            //// 热门书籍
            //Console.WriteLine("====== 热门书籍排行榜 ======\n");
            //DateTime start = new DateTime(2008, 1, 1);
            //DateTime end = new DateTime(2025, 12, 31);
            //DataTable hotBooks = Top.GetTopHotBooks(borrowTable, start, end);
            //DataTable topByCategory = Top.GetTopKHotBooksByCategory(hotBooks, 3);
            //PrintDataTable(topByCategory);
            //Console.WriteLine("\n");

            //// 用户偏好
            //Console.WriteLine("====== 用户偏好向量表 ======\n");
            //var UserCategoryVectorTable = Preference.GetUserCategoryVector(borrowTable);
            //PrintDataTable(UserCategoryVectorTable);
            //Console.WriteLine("\n");

            //// 特定用户推荐书单
            //Console.WriteLine("====== 63号用户推荐书单 ======\n");
            //Decimal userId = 63;
            //DataTable recommendedBooks = Curated.RecommendBooksForUser(borrowTable, userId, start, end);
            //PrintDataTable(recommendedBooks);
            //Console.WriteLine("\n");
        }
    }
}

#endif