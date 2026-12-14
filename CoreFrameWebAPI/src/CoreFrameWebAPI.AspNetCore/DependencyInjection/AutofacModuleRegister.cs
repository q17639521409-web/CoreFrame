using System.Reflection;
using Autofac;
using Autofac.Extensions.DependencyInjection;

namespace CoreFrameWebAPI.AspNetCore;

/// <summary>
/// Autofac 注册模块：框架自身类型显式注册，业务程序集由宿主传入扫描。
/// 不再依赖配置文件中的 dll 文件名（原 Assembly.LoadFrom 方式在 NuGet 引用场景下会因文件名变化而失效）。
/// </summary>
public class AutofacModuleRegister : Autofac.Module
{
    private readonly Assembly[] _assemblies;

    /// <param name="assemblies">需要按接口自动注册的业务程序集，如 typeof(XxxService).Assembly</param>
    public AutofacModuleRegister(params Assembly[] assemblies)
    {
        _assemblies = assemblies ?? Array.Empty<Assembly>();
    }

    protected override void Load(ContainerBuilder builder)
    {
        // 框架数据访问：泛型仓储 + 工作单元
        builder.RegisterGeneric(typeof(DbContext<>))
               .As(typeof(IDbContext<>))
               .InstancePerLifetimeScope();

        builder.RegisterType<UnitOfWork>()
               .As<IUnitOfWork>()
               .InstancePerLifetimeScope();

        // 进程内事件总线：必须包「当前 ILifetimeScope」的 provider，
        // 保证处理器注入的 DbContext/UnitOfWork 与业务同 scope、同 SqlSugarClient、同事务。
        // 未调用 AddFrameEventBus 时按默认 FailFast 选项兜底，不影响 v1.0 老项目直接升级。
        builder.Register(c => new LocalEventBus(
                   new AutofacServiceProvider(c.Resolve<ILifetimeScope>()),
                   c.ResolveOptional<EventBusOptions>()))
               .As<ILocalEventBus>()
               .InstancePerLifetimeScope();

        // 跨服务发布：HTTP 实现（消费方只依赖 IIntegrationEventPublisher）
        builder.RegisterType<HttpIntegrationEventPublisher>()
               .As<IIntegrationEventPublisher>()
               .InstancePerLifetimeScope();

        // 业务程序集：实现类按其实现的接口注册（事件处理器 IEventHandler<> 也由这里完成，
        // 不要在其他地方重复注册，否则会被解析出两份、事件执行两次）
        foreach (var assembly in _assemblies)
        {
            builder.RegisterAssemblyTypes(assembly)
                   .AsImplementedInterfaces()
                   .InstancePerDependency();
        }
    }
}