using System.Data;
// using Scroll.Models.Entities;

namespace Scroll.Infrastructure.Database
{
    public interface IDatabaseRepository
    {
        DataTable GetMergedBookRecords();
        DataTable GetTableData(string tableName);
        void ShowAllTables();
        void ShowAllForeignKeys();
    }
}