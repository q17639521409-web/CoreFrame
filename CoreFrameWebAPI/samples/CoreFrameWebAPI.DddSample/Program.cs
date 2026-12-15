using Autofac;
using Autofac.Extensions.DependencyInjection;
using CoreFrameWebAPI.AspNetCore;
using CoreFrameWebAPI.Core;
using CoreFrameWebAPI.DddSample.Application;
using CoreFrameWebAPI.DddSample.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// ① AppSetting 必须最先注入：框架内 AppSetting.App 读的是静态 Configuration
builder.Services.AddSingleton(new AppSetting(builder.Configuration));

builder.Services.AddEndpointsApiExplorer();
builder.AddFrameJwt();                    // 接收者是 builder
builder.Services.AddFrameAuthorization();
builder.Services.AddFrameSwagger();
builder.Services.AddFrameSqlSugar();
builder.Services.AddHttpContextAccessor();
builder.Services.AddControllers();
builder.Services.AddHttpClient();          // HttpIntegrationEventPublisher 依赖 IHttpClientFactory
builder.Services.AddFrameEventBus(builder.Configuration);   // 绑定 EventBus / IntegrationEvents 配置

// ② 业务程序集显式传给 Autofac：应用服务、事件处理器都靠这里扫描注册
builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());
builder.Host.ConfigureContainer<ContainerBuilder>(container =>
    container.RegisterModule(new AutofacModuleRegister(typeof(OrderAppService).Assembly)));

var app = builder.Build();

// 示例用 SQLite，启动时建表；真实项目交给 DBA 脚本或迁移工具
DatabaseInitializer.Initialize(app.Services);

app.UseRouting();
app.UseStaticHttpContexts();
if (app.Environment.IsDevelopment())
{
    app.UseFrameSwagger();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();