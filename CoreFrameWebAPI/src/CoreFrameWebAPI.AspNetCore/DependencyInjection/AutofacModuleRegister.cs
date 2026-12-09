using System.Reflection;
using Autofac;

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

        // 业务程序集：实现类按其实现的接口注册
        foreach (var assembly in _assemblies)
        {
            builder.RegisterAssemblyTypes(assembly)
                   .AsImplementedInterfaces()
                   .InstancePerDependency();
        }
    }
}