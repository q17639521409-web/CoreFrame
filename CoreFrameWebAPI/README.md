# CoreFrameWebAPI

基于原 `FrameWebAPI.WebAPI` 重构的框架项目，按「契约 → 基座 → 宿主装配」组织，以 NuGet 包形式发布。原项目未做任何改动。

## 目录结构

```
CoreFrameWebAPI/
├─ Directory.Build.props        公共编译设置 + 包版本/作者（版本只改这一处）
├─ Directory.Packages.props     第三方包版本集中管理
├─ src/
│  ├─ CoreFrameWebAPI.Abstractions/   ① 契约包：IDbContext/IUnitOfWork、ResultModel、
│  │                                    分页基类、DatabaseConfig、MutiDBOperate、枚举
│  ├─ CoreFrameWebAPI.Core/           ② 基座包：AppSetting、JsonHelper、LogHelper、
│  │                                    HttpHelper、Message、UtilConvert（不依赖 ASP.NET）
│  └─ CoreFrameWebAPI.AspNetCore/     ③ 装配包：Data/（DbContext、UnitOfWork、SqlSugar 装配）
│                                       Security/（JWT、权限策略）Swagger/ Middleware/
│                                       HttpContexts/ DependencyInjection/
├─ samples/CoreFrameWebAPI.Sample/    ④ 业务示例（不进包）：CodeMstr 全套 CRUD + Excel
├─ samples/CoreFrameWebAPI.DddSample/ ⑤ DDD 案例（不进包）：聚合根 + 领域事件 + 事务回滚
├─ tests/CoreFrameWebAPI.Tests/       单元测试（不进包，当前仅 net9.0）
├─ docs/REFACTOR_PLAN.md             改造方案与任务/决策状态
└─ artifacts/                         dotnet pack 输出（已 gitignore）
```

依赖方向单向：`Abstractions ← Core ← AspNetCore ← Sample`。Core 依赖 Abstractions 与少量基础 NuGet 包（Newtonsoft.Json、log4net 等），不依赖 ASP.NET Core。契约包因接口暴露 `ISqlSugarClient` 而传递依赖 `SqlSugarCore`（本框架基于 SqlSugar）。

### DDD 案例

`samples/CoreFrameWebAPI.DddSample` 是框架自带的可运行案例（SQLite，`dotnet run` 即可），
覆盖聚合根业务规则、值对象、领域事件派发、处理器与业务同事务回滚、跨服务事件发布时机。
流程说明与 curl 脚本见该目录的 [README](samples/CoreFrameWebAPI.DddSample/README.md)。

## 引用方式

```xml
<!-- 业务/类库项目：只引契约 -->
<PackageReference Include="CoreFrameWebAPI.Abstractions" Version="1.1.0" />

<!-- Web 宿主：引装配包，自动带回 Core 与 Abstractions -->
<PackageReference Include="CoreFrameWebAPI.AspNetCore" Version="1.1.0" />
```

宿主装配（见 Sample/Program.cs）：

```csharp
builder.AddFrameJwt();                       // JWT 认证
builder.Services.AddFrameAuthorization();    // 权限策略
builder.Services.AddFrameSwagger();          // 接口文档
builder.Services.AddFrameSqlSugar();         // SqlSugar 多库
builder.Host.ConfigureContainer<ContainerBuilder>(cb =>
    cb.RegisterModule(new AutofacModuleRegister(typeof(XxxService).Assembly)));
app.UseFrameSwagger();
```

## 相对原项目的关键改动

1. **解除依赖倒挂**：原 Common→Service 反向引用已消除（Message/UtilConvert 归入 Core）。
2. **去掉 Assembly.LoadFrom**：Autofac 注册改为程序集扫描，业务程序集由宿主传入，不再依赖配置里的 dll 文件名。
3. **业务出包**：CodeMstr/UserMstr 实体与服务全部移入 Sample，三个包内零业务代码。
4. **命名空间统一**：按包根命名空间组织，修复 UserMstr 的 `FrameWebAPI.WebAPI.Models.Models` 遗留。
5. **删除无用依赖**：Model 层的 Microsoft.AspNetCore.Http 2.3.0 已移除；AspNetCore 改用 FrameworkReference。
6. **编码统一 UTF-8 无 BOM**；删除 MyContext、WeatherForecast 等空壳。

## 构建与打包

```powershell
dotnet build CoreFrameWebAPI.sln
dotnet pack  CoreFrameWebAPI.sln -c Release   # 输出到 artifacts/
dotnet run --project samples/CoreFrameWebAPI.Sample
```

## 已验证

- 解决方案编译 0 错误
- Sample 启动、Swagger 文档 200、7 个 CodeMstr 接口注册
- Get 接口打通 Controller→Service→DbContext→SqlSugar 全链路
- 空控制台项目仅安装 AspNetCore 单包：依赖自动还原、编译运行通过

## 待办

- [ ] 启动本机 PostgreSQL 后跑 CRUD 数据回归（当前 5432 未监听）
- [ ] AppSetting 静态配置改 IOptions 注入
- [ ] 发布前补 LICENSE、README 进包（PackageReadmeFile）、SourceLink
- [ ] appsettings.json 明文凭据在推送远端仓库前清理
- [ ] CI：tag 触发 pack + push