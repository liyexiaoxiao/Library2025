using System.Data;
// using Scroll.Models.Entities;

namespace Scroll.Database
{
    public interface IScrollDB
    {
        DataTable GetMergedBookRecords();
        DataTable GetTableData(string tableName);
        void ShowAllTables();
        void ShowAllForeignKeys();
    }
}