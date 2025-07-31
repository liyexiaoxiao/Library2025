using Oracle.ManagedDataAccess.Client;
using System;
using System.Data;
using System.Linq;
//using Scroll.Models.Entities;

namespace Scroll.Infrastructure.Database
{
    public class DatabaseRepository : IDatabaseRepository
    {
        private readonly DatabaseContext _context;

        public DatabaseRepository(DatabaseContext context)
        {
            _context = context;
        }

        public DataTable GetMergedBookRecords()
        {
            string sql = @"
                SELECT 
                    BR.USER_ID, 
                    BR.BORROW_DATE,
                    B.BOOK_ID,
                    B.TITLE,
                    B.CATEGORY_ID,
                    B.BOOK_RATING
                FROM 
                    BORROWRECORD BR
                JOIN 
                    COPY C ON BR.COPY_ID = C.COPY_ID
                JOIN 
                    BOOK B ON C.BOOK_ID = B.BOOK_ID
            ";

            var connection = _context.GetConnection();
            using (var cmd = new OracleCommand(sql, connection))
            using (var adapter = new OracleDataAdapter(cmd))
            {
                var table = new DataTable();
                adapter.Fill(table);
                return table;
            }
        }

        public DataTable GetTableData(string tableName)
        {
            var dataTable = new DataTable();
            string sql = $"SELECT * FROM {tableName}";
            
            var connection = _context.GetConnection();
            using (var cmd = new OracleCommand(sql, connection))
            using (var adapter = new OracleDataAdapter(cmd))
            {
                adapter.Fill(dataTable);
            }
            return dataTable;
        }

        public void ShowAllTables()
        {
            var connection = _context.GetConnection();
            using (var cmdTables = new OracleCommand("SELECT table_name FROM user_tables ORDER BY table_name", connection))
            using (var reader = cmdTables.ExecuteReader())
            {
                while (reader.Read())
                {
                    string tableName = reader.GetString(0);
                    Console.WriteLine($"表：{tableName}");

                    ShowTableColumns(tableName, connection);
                    Console.WriteLine();
                }
            }
        }

        private void ShowTableColumns(string tableName, OracleConnection connection)
        {
            string columnSql = $"SELECT column_name, data_type, data_length, nullable FROM user_tab_columns WHERE table_name = '{tableName}'";
            using (var cmdColumns = new OracleCommand(columnSql, connection))
            using (var columnReader = cmdColumns.ExecuteReader())
            {
                while (columnReader.Read())
                {
                    string col = columnReader.GetString(0);
                    string type = columnReader.GetString(1);
                    int len = columnReader.GetInt32(2);
                    string nullable = columnReader.GetString(3);
                    Console.WriteLine($"\t字段: {col,-20} 类型: {type,-10} 长度: {len,-4} 可空: {nullable}");
                }
            }
        }

        public void ShowAllForeignKeys()
        {
            string sql = @"
                SELECT 
                    a.owner AS schema_name,
                    a.table_name,
                    a.constraint_name,
                    a.r_owner AS referenced_schema,
                    a.r_constraint_name AS referenced_pk,
                    b.table_name AS referenced_table,
                    c.column_name,
                    d.column_name AS referenced_column,
                    a.delete_rule
                FROM 
                    all_constraints a
                JOIN 
                    all_constraints b ON a.r_constraint_name = b.constraint_name AND a.r_owner = b.owner
                JOIN 
                    all_cons_columns c ON a.constraint_name = c.constraint_name AND a.owner = c.owner
                JOIN 
                    all_cons_columns d ON b.constraint_name = d.constraint_name AND b.owner = d.owner
                WHERE 
                    a.constraint_type = 'R' AND a.owner = 'ADMINISTRATOR'
                ORDER BY 
                    a.owner, a.table_name, a.constraint_name
            ";

            var connection = _context.GetConnection();
            using (var command = new OracleCommand(sql, connection))
            using (var reader = command.ExecuteReader())
            {
                Console.WriteLine("\n外键约束信息:");
                Console.WriteLine("--------------------------------------------------------------------------------------------------");
                Console.WriteLine("| 架构名 | 表名 | 外键名 | 引用架构 | 引用主键 | 引用表 | 列名 | 引用列 | 删除规则 |");
                Console.WriteLine("--------------------------------------------------------------------------------------------------");

                while (reader.Read())
                {
                    Console.WriteLine($"| {reader["schema_name"],-6} | {reader["table_name"],-15} | {reader["constraint_name"],-20} | " +
                        $"{reader["referenced_schema"],-8} | {reader["referenced_pk"],-15} | {reader["referenced_table"],-15} | " +
                        $"{reader["column_name"],-10} | {reader["referenced_column"],-10} | {reader["delete_rule"],-10} |");
                }

                Console.WriteLine("--------------------------------------------------------------------------------------------------");
            }
        }
    }
}
