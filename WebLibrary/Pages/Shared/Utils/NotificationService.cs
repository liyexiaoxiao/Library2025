using System;
using Oracle.ManagedDataAccess.Client;
using Microsoft.Extensions.Configuration;

namespace WebLibrary.Pages.Shared.Utils
{
    public class NotificationService
    {
        private readonly string _connStr;

        public NotificationService(IConfiguration config)
        {
            _connStr = config.GetConnectionString("OracleDb");
        }

        /// <summary>
        /// 发送给指定用户（需要提供角色和用户ID）
        /// </summary>
        public void SendToUser(string role, string userId, string content)
        {
            string table = role.ToUpper() switch
            {
                "STUDENT" => "STUDENT_NOTIFICATIONS",
                "LIBRARIAN" => "LIBRARIAN_NOTIFICATIONS",
                "STAFF" => "STAFF_NOTIFICATIONS",
                _ => throw new ArgumentException("未知角色", nameof(role))
            };

            string idColumn = role.ToUpper() switch
            {
                "STUDENT" => "STUDENT_ID",
                "LIBRARIAN" => "LIBRARIAN_ID",
                "STAFF" => "STAFF_ID",
                _ => "USER_ID"
            };

            using var conn = new OracleConnection(_connStr);
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = $@"
INSERT INTO {table} ({idColumn}, CONTENT, IS_READ, CREATE_TIME)
VALUES (:uid, :content, 0, SYSDATE)";
            cmd.Parameters.Add("uid", userId);
            cmd.Parameters.Add("content", content);
            cmd.ExecuteNonQuery();
        }

        /// <summary>
        /// 发送给某个角色的所有人
        /// </summary>
        public void SendToRole(string role, string content)
        {
            string table = role.ToUpper() switch
            {
                "STUDENT" => "STUDENT_NOTIFICATIONS",
                "LIBRARIAN" => "LIBRARIAN_NOTIFICATIONS",
                "STAFF" => "STAFF_NOTIFICATIONS",
                _ => throw new ArgumentException("未知角色", nameof(role))
            };

            string idColumn = role.ToUpper() switch
            {
                "STUDENT" => "STUDENT_ID",
                "LIBRARIAN" => "LIBRARIAN_ID",
                "STAFF" => "STAFF_ID",
                _ => "USER_ID"
            };

            using var conn = new OracleConnection(_connStr);
            conn.Open();

            // 假设 USERS 表中记录了所有用户及其 ROLE 字段
            using var fetchCmd = conn.CreateCommand();
            fetchCmd.CommandText = "SELECT USER_ID FROM USERS WHERE ROLE = :role";
            fetchCmd.Parameters.Add("role", role);
            using var reader = fetchCmd.ExecuteReader();

            while (reader.Read())
            {
                string uid = reader.GetString(0);
                using var insertCmd = conn.CreateCommand();
                insertCmd.CommandText = $@"
INSERT INTO {table} ({idColumn}, CONTENT, IS_READ, CREATE_TIME)
VALUES (:uid, :content, 0, SYSDATE)";
                insertCmd.Parameters.Add("uid", uid);
                insertCmd.Parameters.Add("content", content);
                insertCmd.ExecuteNonQuery();
            }
        }

        /// <summary>
        /// 发送通知给所有人（三类用户各发送一遍）
        /// </summary>
        public void SendToAll(string content)
        {
            SendToRole("Student", content);
            SendToRole("Librarian", content);
            SendToRole("Staff", content);
        }
    }
}
