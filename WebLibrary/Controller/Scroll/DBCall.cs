using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Threading.Tasks;
using Oracle.ManagedDataAccess.Client;

namespace Scroll
{
    using BookType = Decimal;

    class DBCall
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

        public static void ShowAllTables(OracleConnection conn)
        {
            // 读取所有表
            OracleCommand cmdTables = new OracleCommand("SELECT table_name FROM user_tables ORDER BY table_name", conn);
            using (OracleDataReader reader = cmdTables.ExecuteReader())
            {
                while (reader.Read())
                {
                    string tableName = reader.GetString(0);
                    Console.WriteLine($"表：{tableName}");

                    // 读取表字段
                    string columnSql = $"SELECT column_name, data_type, data_length, nullable FROM user_tab_columns WHERE table_name = '{tableName}'";
                    OracleCommand cmdColumns = new OracleCommand(columnSql, conn);
                    using (OracleDataReader columnReader = cmdColumns.ExecuteReader())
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
                    Console.WriteLine();
                }
            }
        }
        public static void ShowAllFKs(OracleConnection conn)
        {
            // 查询所有外键约束的SQL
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

            // 创建Oracle命令
            using (OracleCommand command = new OracleCommand(sql, conn))
            {
                // 执行查询
                using (OracleDataReader reader = command.ExecuteReader())
                {
                    Console.WriteLine("\n外键约束信息:");
                    Console.WriteLine("--------------------------------------------------------------------------------------------------");
                    Console.WriteLine("| 架构名 | 表名 | 外键名 | 引用架构 | 引用主键 | 引用表 | 列名 | 引用列 | 删除规则 |");
                    Console.WriteLine("--------------------------------------------------------------------------------------------------");

                    // 读取并显示结果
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

        public static void ShowTable(OracleConnection conn, string tableName)
        {
            // 读取所有表
            DataTable dataTable = new DataTable();

            // 使用 OracleDataAdapter 填充 DataTable
            string sql = $"SELECT * FROM {tableName}";
            using (OracleCommand cmd = new OracleCommand(sql, conn))
            using (OracleDataAdapter adapter = new OracleDataAdapter(cmd))
            {
                adapter.Fill(dataTable); // 自动填充列名和数据
            }
            PrintDataTable(dataTable);
        }

        public static void PrintDataTable(DataTable dt)
        {
            // 获取非BLOB列的列表
            var nonBlobColumns = dt.Columns.Cast<DataColumn>()
                .Where(c => c.DataType != typeof(byte[]))
                .ToList();

            // 计算每列的最大宽度（考虑列名+类型名）
            var columnWidths = nonBlobColumns
                .Select(c => new {
                    Column = c,
                    Width = Math.Max(
                        dt.Rows.Cast<DataRow>()
                            .Select(r => FormatValue(r[c]).Length)
                            .DefaultIfEmpty(0).Max(),
                        c.ColumnName.Length + GetTypeName(c.DataType).Length + 3) // +3 for parentheses and space
                })
                .ToDictionary(x => x.Column, x => x.Width + 2);

            // 打印所有列名和类型（包括BLOB列）
            foreach (DataColumn column in dt.Columns)
            {
                string header = $"{column.ColumnName} ({GetTypeName(column.DataType)})";
                // 如果是BLOB列，标记出来但不计算宽度
                if (column.DataType == typeof(byte[]))
                {
                    Console.Write(header);
                }
                else
                {
                    Console.Write(header.PadRight(columnWidths[column]));
                }
            }
            Console.WriteLine();

            // 打印分隔线（仅针对非BLOB列）
            foreach (DataColumn column in dt.Columns)
            {
                if (column.DataType == typeof(byte[]))
                {
                    string header = $"{column.ColumnName} ({GetTypeName(column.DataType)})";
                    Console.Write(new string('-', header.Length));
                }
                else
                {
                    Console.Write(new string('-', columnWidths[column]));
                }
            }
            Console.WriteLine();

            // 打印数据行（跳过BLOB列的值）
            foreach (DataRow row in dt.Rows)
            {
                foreach (DataColumn column in dt.Columns)
                {
                    if (column.DataType == typeof(byte[]))
                    {
                        Console.Write("<BLOB>");
                    }
                    else
                    {
                        Console.Write(FormatValue(row[column]).PadRight(columnWidths[column]));
                    }
                }
                Console.WriteLine();
            }
        }

        // 处理数组类型的值格式化
        private static string FormatValue(object value)
        {
            if (value == null || value == DBNull.Value)
            {
                return "NULL";
            }

            // 处理数组类型
            if (value.GetType().IsArray)
            {
                var array = value as Array;
                return $"[{string.Join(", ", array.Cast<object>())}]";
            }

            // 处理其他类型
            return value.ToString();
        }

        // 获取更友好的类型名称
        private static string GetTypeName(Type type)
        {
            if (type.IsArray)
            {
                return $"{type.GetElementType().Name}[]";
            }
            return type.Name;
        }

        //private static void CreateCoverTable(OracleConnection conn)
        //{

        //    string createTableSql = @"
        //        CREATE TABLE BOOK_COVER (
        //            BOOK_ID NUMBER PRIMARY KEY,
        //            COVER BLOB,
        //            CONSTRAINT FK_BOOK_COVER 
        //                FOREIGN KEY (BOOK_ID) 
        //                REFERENCES BOOK(BOOK_ID)
        //        )";

        //    using (OracleCommand command = new OracleCommand(createTableSql, conn))
        //    {
        //        command.ExecuteNonQuery();
        //        Console.WriteLine("Table created successfully.");
        //    }
        //}

        private static void AddCover(OracleConnection conn, BookType bookID, string imagePath)
        {
            byte[] imageBytes = File.ReadAllBytes(imagePath);
            string sql = @"
                INSERT INTO BOOK_COVER (BOOK_ID, COVER) VALUES (:id, :img)
            ";

            using (var cmd = new OracleCommand(sql, conn))
            {
                cmd.Parameters.Add(":id", OracleDbType.Decimal).Value = bookID;
                cmd.Parameters.Add(":img", OracleDbType.Blob).Value = imageBytes;

                cmd.ExecuteNonQuery();
                Console.WriteLine($"已为 {bookID} 插入封面！");
            }
        }

        // 从数据库获取图片并保存到本地文件
        public static void DownloadBookCover(OracleConnection conn, BookType bookId, string outputFileDir)
        {
            string sql = @"
                SELECT COVER 
                FROM BOOK_COVER 
                WHERE BOOK_ID = :id
            ";
            var outputFilePath = @$"{outputFileDir}\{bookId}.jpg";

            using (var cmd = new OracleCommand(sql, conn))
            {
                cmd.Parameters.Add(":id", OracleDbType.Decimal).Value = bookId;

                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        // 读取BLOB数据
                        byte[] imageBytes = (byte[])reader["COVER"];

                        // 将字节数组写入文件
                        File.WriteAllBytes(outputFilePath, imageBytes);
                        Console.WriteLine($"已成功下载 {bookId} 的封面到 {outputFilePath}");
                    }
                    else
                    {
                        Console.WriteLine($"未找到 {bookId} 的封面");
                    }
                }
            }
        }
    }
}
