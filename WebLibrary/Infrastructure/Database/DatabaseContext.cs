using Oracle.ManagedDataAccess.Client;
using Microsoft.Extensions.Configuration;
using System;

namespace Scroll.Infrastructure.Database
{
    public class DatabaseContext : IDisposable
    {
        private readonly OracleConnection _connection;
        private readonly string _connectionString;

        public DatabaseContext(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("OracleConnection");
            _connection = new OracleConnection(_connectionString);
        }

        public DatabaseContext(string connectionString)
        {
            _connectionString = connectionString;
            _connection = new OracleConnection(_connectionString);
        }

        public OracleConnection GetConnection()
        {
            if (_connection.State != System.Data.ConnectionState.Open)
            {
                _connection.Open();
            }
            return _connection;
        }

        public void Dispose()
        {
            _connection?.Dispose();
        }
    }
}
