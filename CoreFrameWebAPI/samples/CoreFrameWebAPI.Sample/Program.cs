using System.Text;
using Autofac;
using Autofac.Extensions.DependencyInjection;
using CoreFrameWebAPI.Sample;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

// 配置读取（后续计划改为 IOptions 注入）
builder.Services.AddSingleton(new AppSetting(builder.Configuration));

// ── 框架能力装配：来自 CoreFrameWebAPI.AspNetCore ──
builder.AddFrameJwt();                          // JWT 认证
builder.Services.AddFrameAuthorization();       // 权限策略
builder.Services.AddFrameSwagger();             // 接口文档
builder.Services.AddFrameSqlSugar();            // SqlSugar 多库
builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();

// Autofac 容器：业务程序集由宿主显式传入，不再读配置 dll 名
builder.Host.UseServiceProviderFactory(new AutofacServiceProviderFactory());
builder.Host.ConfigureContainer<ContainerBuilder>(containerBuilder =>
{
    containerBuilder.RegisterModule(new AutofacModuleRegister(typeof(CodeMstrService).Assembly));
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("CorsPolicy", opt => opt.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod().WithExposedHeaders("X-Pagination"));
});

var app = builder.Build();

app.UseRouting();
app.UseStaticHttpContexts();                    // SQL 审计日志可取到 IP/API/User
app.UseCors(AppSetting.App(new[] { "Startup", "Cors", "PolicyName" }));

if (app.Environment.IsDevelopment())
{
    app.UseFrameSwagger();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();