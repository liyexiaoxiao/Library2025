using Microsoft.AspNetCore.Mvc;
using System.Data;
using Scroll;
using Oracle.ManagedDataAccess.Client;
using WebLibrary.Pages.Shared.Models;

namespace WebLibrary.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ScrollController : ControllerBase
    {

        // TODO 每次 Http 请求都会建立与数据库的
        // 连接很浪费资源，后续会用 context 改进

        [HttpGet("scroll")]
        public IActionResult GetRecommendedBooks()
        {
            var builder = new OracleConnectionStringBuilder
            {
                UserID = "Administrator",
                Password = "10.tongji.edu.cn",
                DataSource = "47.99.137.10:1521/ORCLPDB1"
            };

            using (OracleConnection conn = new OracleConnection(builder.ToString()))
            {
                conn.Open();
                Console.WriteLine("Scroll 已连接到数据库。\n");

                var borrowTable = DBCall.GetMergedRecord(conn);

                DateTime start = new DateTime(2008, 1, 1);
                DateTime end = new DateTime(2025, 12, 31);
                Decimal userId = 63;

                var table = Curated.RecommendBooksForUser(borrowTable, userId, start, end);
                return Ok(table); // 可用 JSON 返回 DataTable 或转成对象再返回
            }
        }

        [HttpGet("cover")]
        public IActionResult GetBookCovers()
        {

            var builder = new OracleConnectionStringBuilder
            {
                UserID = "Administrator",
                Password = "10.tongji.edu.cn",
                DataSource = "47.99.137.10:1521/ORCLPDB1"
            };

            using (OracleConnection conn = new OracleConnection(builder.ToString()))
            {

                var table = new BookRecommendationController().GetBookCover();
                return Ok(table);
            }
        }
    }
}
