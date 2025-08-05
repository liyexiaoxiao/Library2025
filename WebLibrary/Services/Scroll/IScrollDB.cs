using System.Data;

namespace Scroll.Database
{
    using BookType = Int64;
    public interface IScrollDB
    {
        DataTable GetMergedBookRecords();
        Task<byte[]?> GetCoverAsync(BookType bookID);

        //DataTable GetTableData(string tableName);
        //void ShowAllTables();
        //void ShowAllForeignKeys();
    }
}