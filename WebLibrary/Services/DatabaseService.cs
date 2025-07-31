using System.Collections.Generic;
using System.Data;
using System.Linq;
using Scroll.Infrastructure.Database;
//using Scroll.Models.Entities;

namespace Scroll.Services
{
    public interface IDatabaseService
    {
        //List<BookRecord> GetBookRecords();
        DataTable GetTableInformation(string tableName);
        void DisplayDatabaseSchema();
        void DisplayForeignKeyRelationships();
    }

    public class DatabaseService : IDatabaseService
    {
        private readonly IDatabaseRepository _repository;

        public DatabaseService(IDatabaseRepository repository)
        {
            _repository = repository;
        }

        //public List<BookRecord> GetBookRecords()
        //{
        //    var dataTable = _repository.GetMergedBookRecords();
        //    var records = new List<BookRecord>();

        //    foreach (DataRow row in dataTable.Rows)
        //    {
        //        records.Add(new BookRecord
        //        {
        //            UserId = Convert.ToInt32(row["USER_ID"]),
        //            BorrowDate = Convert.ToDateTime(row["BORROW_DATE"]),
        //            BookId = Convert.ToInt32(row["BOOK_ID"]),
        //            Title = row["TITLE"].ToString(),
        //            CategoryId = Convert.ToInt32(row["CATEGORY_ID"]),
        //            BookRating = Convert.ToDecimal(row["BOOK_RATING"])
        //        });
        //    }

        //    return records;
        //}

        public DataTable GetTableInformation(string tableName)
        {
            return _repository.GetTableData(tableName);
        }

        public void DisplayDatabaseSchema()
        {
            _repository.ShowAllTables();
        }

        public void DisplayForeignKeyRelationships()
        {
            _repository.ShowAllForeignKeys();
        }
    }
}
