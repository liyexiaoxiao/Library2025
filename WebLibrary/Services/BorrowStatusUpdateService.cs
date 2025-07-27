using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;

public class BorrowStatusUpdateService : BackgroundService
{
    private readonly ILogger<BorrowStatusUpdateService> _logger;
    private readonly string _connectionString;
    private readonly TimeSpan _checkInterval = TimeSpan.FromHours(24); // 每天检查一次

    public BorrowStatusUpdateService(IConfiguration config, ILogger<BorrowStatusUpdateService> logger)
    {
        _connectionString = config.GetConnectionString("OracleDb");
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("借阅状态更新服务已启动");

        await Task.Delay(TimeSpan.FromSeconds(30), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                UpdateOverdueRecords();
                _logger.LogInformation("借阅状态更新完成");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "借阅状态更新失败");
            }
            try
            {
                await Task.Delay(_checkInterval, stoppingToken);
            }
            catch(TaskCanceledException)
            {
                break;
            }
        }
    }

    private async Task UpdateOverdueRecords()
    {
        using var conn = new OracleConnection(_connectionString);
        await conn.OpenAsync();
        using var transaction = conn.BeginTransaction();
        try
        {
            // 更新逾期状态
            using var updateCmd = new OracleCommand(
                @"UPDATE BorrowRecord 
                SET status = 'overdue'
                WHERE status = 'lending' 
                    AND due_date < SYSDATE", conn);
            updateCmd.Transaction = transaction;
            int updatedCount = updateCmd.ExecuteNonQuery();

            if (updatedCount > 0)
            {
                _logger.LogInformation($"已更新 {updatedCount} 条记录为逾期状态");
            }

            // 更新逾期归还状态（如果实际归还日期在逾期后）
            using var updateReturnedCmd = new OracleCommand(
                @"UPDATE BorrowRecord 
                SET status = 'overdue_returned'
                WHERE status = 'overdue' 
                    AND return_date IS NOT NULL", conn);
            updateReturnedCmd.Transaction = transaction;

            int returnedUpdated = updateReturnedCmd.ExecuteNonQuery();
            _logger.LogInformation($"更新了 {returnedUpdated} 条逾期记录为逾期归还状态");
            
            using var updateNormalCmd = new OracleCommand(
                @"UPDATE BorrowRecord
                   SET status = 'returned'
                   WHERE status = 'lending'
                     AND return_date IS NOT NULL", conn);
            updateNormalCmd.Transaction = transaction;
            int normalUpdated = updateNormalCmd.ExecuteNonQuery();
            _logger.LogInformation($"更新了{normalUpdated}条记录为正常归还状态");

            transaction.Commit();
        }
        catch
        {
            transaction.Rollback();
            throw;
        }
    }
}