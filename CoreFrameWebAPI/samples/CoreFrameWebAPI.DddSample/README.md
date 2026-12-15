# CoreFrameWebAPI.DddSample

一个可运行的 DDD 最小闭环案例：**聚合根 + 值对象 + 领域事件 + 工作单元 + 同事务回滚 + 跨服务事件**。
SQLite 单文件库，`dotnet run` 即可跑，不需要外部数据库。

## 跑起来

```bash
dotnet run --project samples/CoreFrameWebAPI.DddSample
```

- 端口 `19091`，启动时自动建 `dddsample.db` 和两张表（`demo_order` / `demo_order_audit`）
- Swagger：`http://localhost:19091/index.html`

```bash
# 1. 下单（PENDING + 审计 PLACED）
curl -X POST http://localhost:19091/api/Order/Place -H "Content-Type: application/json" \
     -d '{"orderNo":"SO-0001","amount":1280.5,"currency":"cny"}'
# 记下返回的 data.id，下面用 {id} 代替

# 2. 支付（PAID + 审计 PAID）
curl -X POST "http://localhost:19091/api/Order/Pay?orderId={id}"

# 3. 重复支付 → 业务规则拦截：订单 SO-0001 已支付，不能重复支付
curl -X POST "http://localhost:19091/api/Order/Pay?orderId={id}"

# 4. 看事件处理器写了什么：PLACED、PAID 各一条
curl -X POST "http://localhost:19091/api/Order/GetAudit?orderId={id}"

# 5. 打开失败开关，复现「处理器炸了 → 整笔回滚」
curl -X POST "http://localhost:19091/api/Order/SetFailureDemo?enabled=true"
#    重新下单得到新 id，然后支付 → 返回 10001，事务回滚
curl -X POST "http://localhost:19091/api/Order/Pay?orderId={新id}"
#    再查：订单仍是 PENDING，审计里只有 PLACED，PAID 那条随事务消失了
curl -X POST "http://localhost:19091/api/Order/Get"
curl -X POST "http://localhost:19091/api/Order/GetAudit?orderId={新id}"

# 6. 关掉开关
curl -X POST "http://localhost:19091/api/Order/SetFailureDemo?enabled=false"
```

## 代码怎么对应到流程

| 文件 | 在流程里的位置 |
|---|---|
| `Domain/Order.cs` | 聚合根。状态私有 setter，`Place()` / `Pay()` 内部做规则校验并 `AddDomainEvent` |
| `Domain/Money.cs` | 值对象。不可变、构造校验、按原子值比较；持久化时拆成 `amount` + `currency` 两列 |
| `Domain/OrderEvents.cs` | 领域事件（进程内）+ 跨服务事件 |
| `Application/OrderAppService.cs` | 编排：`BeginTran` → 落库 → `Stage(aggregate)` → `CommitTranAsync` |
| `Application/OrderEventHandlers.cs` | 三个处理器：下单审计（Order=1）、支付审计（Order=1）、失败演示（Order=2） |
| `Infrastructure/DatabaseInitializer.cs` | 启动建表，示例用，真实项目换成迁移/脚本 |
| `WebApi/OrderController.cs` | 接口层，只调应用服务 |

写链路的完整顺序：**落库 → `Stage` → `CommitTranAsync`（先按 `Order` 升序派发事件 → 全部成功才提交 → 清空事件）**。
任一处抛异常 → `RollbackTran` → 业务写库和处理器写库一起消失。

## 这个案例刻意示范的四个点

1. **业务规则在聚合根里**：`Pay()` 判断"已支付/已取消"，应用服务不写 `if (order.Status == ...)`。
2. **处理器写库与业务同事务**：`OrderPaidAuditHandler` 注入的 `IDbContext` 与业务是同一个 `SqlSugarClient`，失败演示处理器抛异常后，它写的审计一起回滚。
3. **计算属性必须 `IsIgnore`**：`Order.Total` 是 `Money`，不打 `[SugarColumn(IsIgnore = true)]` 会被 SqlSugar 当表字段（和 `AggregateRoot.DomainEvents` 同一个坑）。
4. **跨服务事件在提交成功之后发**：`OrderAppService` 里 `CommitTranAsync()` 之后才调 `IIntegrationEventPublisher`，发布失败只记日志不回滚业务；要"要么都成"就换 Outbox/CAP。

## 两个容易踩的细节

- `IsOnlyIgnoreInsert` 的列**必须同时 `IsNullable = true`**，否则 CodeFirst 建出 NOT NULL 列，插入直接报 `NOT NULL constraint failed`（本案例 `mod_datetime` 就是这么写的）。
- SQLite 表名不能带 schema，所以这里是 `demo_order` 而不是 `plat.demo_order`。PG/SQLServer 才用 `schema.table`。

## 真实项目怎么落地

案例把三层放在一个项目里只为好读。真实项目按 `WebApi → Application → Domain` 拆程序集（GenerateCore 的 `gcore-api` 模板就是拆好的），
Domain 只引 `CoreFrameWebAPI.Abstractions`，宿主引 `CoreFrameWebAPI.AspNetCore`。