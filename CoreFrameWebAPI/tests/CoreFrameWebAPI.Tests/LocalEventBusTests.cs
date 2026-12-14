using CoreFrameWebAPI.Abstractions;
using CoreFrameWebAPI.Core;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CoreFrameWebAPI.Tests;

public class LocalEventBusTests
{
    private static (LocalEventBus Bus, Probe Probe, ServiceProvider Provider) Build(
        EventExceptionPolicy policy = EventExceptionPolicy.FailFast,
        bool failOnFirst = false)
    {
        var probe = new Probe { FailOnFirst = failOnFirst };
        var services = new ServiceCollection();
        services.AddSingleton(probe);
        services.AddScoped<IEventHandler<TestOrderCreatedEvent>, FirstHandler>();
        services.AddScoped<IEventHandler<TestOrderCreatedEvent>, SecondHandler>();
        var provider = services.BuildServiceProvider();

        var bus = new LocalEventBus(provider, new EventBusOptions { ExceptionPolicy = policy });
        return (bus, probe, provider);
    }

    [Fact(DisplayName = "A03 处理器按 Order 升序串行执行")]
    public async Task A03_Handlers_ExecuteInOrder()
    {
        var (bus, probe, provider) = Build();
        using (provider)
        {
            await bus.PublishAsync(new TestOrderCreatedEvent("1"));
        }

        Assert.Equal(new[] { "first", "second" }, probe.Calls);
    }

    [Fact(DisplayName = "A04 FailFast：首个处理器异常上抛，后续处理器不执行")]
    public async Task A04_FailFast_StopsAndThrows()
    {
        var (bus, probe, provider) = Build(EventExceptionPolicy.FailFast, failOnFirst: true);
        using (provider)
        {
            var ex = await Assert.ThrowsAsync<InvalidOperationException>(
                () => bus.PublishAsync(new TestOrderCreatedEvent("1")));

            Assert.Equal("handler-boom", ex.Message);
        }

        Assert.Equal(new[] { "first" }, probe.Calls);
    }

    [Fact(DisplayName = "A05 ContinueAndLog：异常被记录，后续处理器继续执行")]
    public async Task A05_ContinueAndLog_KeepsGoing()
    {
        var (bus, probe, provider) = Build(EventExceptionPolicy.ContinueAndLog, failOnFirst: true);
        using (provider)
        {
            await bus.PublishAsync(new TestOrderCreatedEvent("1"));
        }

        Assert.Equal(new[] { "first", "second" }, probe.Calls);
    }

    [Fact(DisplayName = "非泛型重载（工作单元链路）不受 ContinueAndLog 影响，始终 FailFast")]
    public async Task NonGenericOverload_IsAlwaysFailFast()
    {
        var (bus, probe, provider) = Build(EventExceptionPolicy.ContinueAndLog, failOnFirst: true);
        using (provider)
        {
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => bus.PublishAsync((IEvent)new TestOrderCreatedEvent("1")));
        }

        Assert.Equal(new[] { "first" }, probe.Calls);
    }

    [Fact(DisplayName = "空事件参数立即抛 ArgumentNullException")]
    public async Task NullEvent_Throws()
    {
        var (bus, _, provider) = Build();
        using (provider)
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => bus.PublishAsync((IEvent)null));
        }
    }
}