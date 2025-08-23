using Oracle.ManagedDataAccess.Client;
using Microsoft.Extensions.Configuration;
using System;

namespace Scroll.Database
{
    public class DatabaseContext : IDisposable
    {
        private readonly string _connectionString;

        public DatabaseContext(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("OracleDb");
            if (string.IsNullOrEmpty(_connectionString))
            {
                throw new InvalidOperationException("Oracle数据库连接字符串未配置");
            }
        }

        public DatabaseContext(string connectionString)
        {
            _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
        }

        public OracleConnection GetConnection()
        {
            try
            {
                var connection = new OracleConnection(_connectionString);
                connection.Open();
                return connection;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"无法连接到Oracle数据库: {ex.Message}", ex);
            }
        }

        public async Task<OracleConnection> GetConnectionAsync()
        {
            try
            {
                var connection = new OracleConnection(_connectionString);
                await connection.OpenAsync();
                return connection;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"无法连接到Oracle数据库: {ex.Message}", ex);
            }
        }

        public void Dispose()
        {
            // 不再需要管理连接，因为每次调用都创建新连接
        }
    }
}
