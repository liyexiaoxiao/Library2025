using System.Data;
// using Scroll.Models.Entities;

namespace Scroll.Database
{
    using BookType = Int64;
    public interface IScrollDB
    {
        DataTable GetMergedBookRecords();
        byte[] GetCover(BookType bookID);

        //DataTable GetTableData(string tableName);
        //void ShowAllTables();
        //void ShowAllForeignKeys();
    }
}