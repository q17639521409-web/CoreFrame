using Autofac;
using CoreFrameWebAPI.Abstractions;
using CoreFrameWebAPI.AspNetCore;
using SqlSugar;
using Xunit;

namespace CoreFrameWebAPI.Tests;

public class UnitOfWorkTests : IDisposable
{
    private readonly string _dbFile;
    private readonly SqlSugarClient _client;
    private readonly IContainer _container;
    private readonly Probe _probe;

    public UnitOfWorkTests()
    {
        _dbFile = Path.Combine(Path.GetTempPath(), "coreframe_" + Guid.NewGuid().ToString("N") + ".db");
        _client = new SqlSugarClient(new ConnectionConfig
        {
            ConnectionString = $"DataSource={_dbFile}",
            DbType = DbType.Sqlite,
            IsAutoCloseConnection = true,
            InitKeyType = InitKeyType.Attribute
        });
        _client.DbMaintenance.CreateDatabase();
        _client.CodeFirst.InitTables<TxOrder, TestAudit, TestOrder, GuardOrder>();

        _probe = new Probe();

        var builder = new ContainerBuilder();
        builder.RegisterInstance(_client).As<ISqlSugarClient>().SingleInstance();
        builder.RegisterInstance(_probe).As<Probe>().SingleInstance();
        builder.RegisterModule(new AutofacModuleRegister(typeof(TxWriteHandler).Assembly));
        _container = builder.Build();
    }

    [Fact(DisplayName = "A06 处理器异常：整体回滚，业务与处理器写入都不落库")]
    public async Task A06_HandlerThrows_RollsBackEverything()
    {
        _probe.FailOnFirst = true;

        using var scope = _container.BeginLifetimeScope();
        var uow = scope.Resolve<IUnitOfWork>();
        var orderDal = scope.Resolve<IDbContext<TxOrder>>();

        var order = TxOrder.Create();
        uow.BeginTran();
        Assert.True(await orderDal.Insert(order));
        uow.Stage(order);

        await Assert.ThrowsAsync<InvalidOperationException>(() => uow.CommitTranAsync());

        Assert.Equal(0, _client.Queryable<TxOrder>().Count());
        Assert.Equal(0, _client.Queryable<TestAudit>().Count());
        Assert.Equal(new[] { "write", "throw" }, _probe.Calls);
    }

    [Fact(DisplayName = "A07 正常提交：处理器写入同事务落库，事件被清空且不重复派发")]
    public async Task A07_Success_CommitsAndClearsEvents()
    {
        using var scope = _container.BeginLifetimeScope();
        var uow = scope.Resolve<IUnitOfWork>();
        var orderDal = scope.Resolve<IDbContext<TxOrder>>();

        var order = TxOrder.Create();
        uow.BeginTran();
        Assert.True(await orderDal.Insert(order));
        uow.Stage(order);
        await uow.CommitTranAsync();

        Assert.Equal(1, _client.Queryable<TxOrder>().Count());
        Assert.Equal(1, _client.Queryable<TestAudit>().Count());
        Assert.Empty(order.DomainEvents);

        // 再次提交不应重复派发
        uow.BeginTran();
        await uow.CommitTranAsync();
        Assert.Equal(1, _client.Queryable<TestAudit>().Count());
    }

    [Fact(DisplayName = "A08 派发过程中 Stage 抛 InvalidOperationException")]
    public async Task A08_StageDuringDispatch_Throws()
    {
        using var scope = _container.BeginLifetimeScope();
        var uow = scope.Resolve<IUnitOfWork>();
        var guardDal = scope.Resolve<IDbContext<GuardOrder>>();

        var guard = GuardOrder.Create();
        uow.BeginTran();
        Assert.True(await guardDal.Insert(guard));
        uow.Stage(guard);
        await uow.CommitTranAsync();

        var exception = Assert.Single(_probe.Exceptions);
        Assert.IsType<InvalidOperationException>(exception);
    }

    [Fact(DisplayName = "手工构造（无事件总线）时 Stage 后提交会明确报错，而不是静默丢事件")]
    public async Task ManualConstruction_WithStagedEvents_Throws()
    {
        var uow = new UnitOfWork(_client);
        uow.Stage(TxOrder.Create());

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => uow.CommitTranAsync());
        Assert.Contains("ILocalEventBus", ex.Message);
    }

    public void Dispose()
    {
        _container.Dispose();
        _client.Dispose();
        try
        {
            if (File.Exists(_dbFile))
            {
                File.Delete(_dbFile);
            }
        }
        catch
        {
            // 忽略临时文件清理失败
        }
    }
}