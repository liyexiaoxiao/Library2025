using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Oracle.ManagedDataAccess.Client;

namespace Scroll
{
    class DBDebug
    {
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

        public static void PrintDataTable(DataTable dt)
        {
            // 计算每列的最大宽度（考虑列名+类型名）
            var columnWidths = dt.Columns.Cast<DataColumn>()
                .Select(c => new {
                    Column = c,
                    Width = Math.Max(
                        dt.Rows.Cast<DataRow>()
                            .Select(r => FormatValue(r[c]).Length)
                            .DefaultIfEmpty(0).Max(),
                        c.ColumnName.Length + GetTypeName(c.DataType).Length + 3) // +3 for parentheses and space
                })
                .ToDictionary(x => x.Column, x => x.Width + 2);

            // 打印列名和类型
            foreach (DataColumn column in dt.Columns)
            {
                string header = $"{column.ColumnName} ({GetTypeName(column.DataType)})";
                Console.Write(header.PadRight(columnWidths[column]));
            }
            Console.WriteLine();

            // 打印分隔线
            foreach (DataColumn column in dt.Columns)
            {
                Console.Write(new string('-', columnWidths[column]));
            }
            Console.WriteLine();

            // 打印数据行
            foreach (DataRow row in dt.Rows)
            {
                foreach (DataColumn column in dt.Columns)
                {
                    Console.Write(FormatValue(row[column]).PadRight(columnWidths[column]));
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

    }
}
