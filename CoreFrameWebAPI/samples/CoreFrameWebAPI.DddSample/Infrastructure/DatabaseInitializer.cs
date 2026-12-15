using CoreFrameWebAPI.Abstractions;
using CoreFrameWebAPI.DddSample.Domain;
using SqlSugar;

namespace CoreFrameWebAPI.DddSample.Infrastructure;

/// <summary>
/// 启动时建库建表。示例用 SQLite，所以表名不能带 schema（<c>plat.xxx</c> 在 SQLite 下不可用）。
/// 生产项目请用 DBA 脚本或 CodeFirst 迁移，不要放在每次启动都跑的位置。
/// </summary>
public static class DatabaseInitializer
{
    /// <summary>创建数据库文件与两张表。</summary>
    public static void Initialize(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ISqlSugarClient>();

        db.DbMaintenance.CreateDatabase();
        db.CodeFirst.InitTables<Order, Application.OrderAuditLog>();
    }
}