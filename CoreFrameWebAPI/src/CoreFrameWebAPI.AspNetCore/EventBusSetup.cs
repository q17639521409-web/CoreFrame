using System;
using System.Linq;
using CoreFrameWebAPI.Abstractions;

namespace CoreFrameWebAPI.AspNetCore;

/// <summary>
/// 进程内事件总线与跨服务事件的装配入口。
/// 只做配置绑定与校验：处理器、总线、发布器的注册在 <see cref="AutofacModuleRegister"/> 内完成，
/// 重复注册会导致同一事件被处理两次。
/// </summary>
public static class EventBusSetup
{
    /// <summary>
    /// 绑定 <c>EventBus</c> 与 <c>IntegrationEvents</c> 配置节。不传配置时按默认值工作。
    /// </summary>
    public static IServiceCollection AddFrameEventBus(this IServiceCollection services, IConfiguration configuration = null)
    {
        var eventBusOptions = new EventBusOptions();

        if (configuration != null)
        {
            var section = configuration.GetSection("EventBus");
            var policyText = section["ExceptionPolicy"];
            if (!string.IsNullOrWhiteSpace(policyText))
            {
                if (!Enum.TryParse<EventExceptionPolicy>(policyText, ignoreCase: true, out var policy))
                {
                    throw new InvalidOperationException(
                        $"EventBus:ExceptionPolicy 取值非法：{policyText}，只允许 FailFast / ContinueAndLog。");
                }

                eventBusOptions.ExceptionPolicy = policy;
            }
        }

        var integrationOptions = configuration?.GetSection("IntegrationEvents").Get<IntegrationEventOptions>()
                                 ?? new IntegrationEventOptions();

        ValidateIntegrationRoutes(configuration, integrationOptions);

        services.AddSingleton(eventBusOptions);
        services.AddSingleton(integrationOptions);
        return services;
    }

    private static void ValidateIntegrationRoutes(IConfiguration configuration, IntegrationEventOptions options)
    {
        if (options.Routes == null || options.Routes.Count == 0)
        {
            return;
        }

        var endpoints = configuration?.GetSection("ServiceEndpoints").Get<Dictionary<string, string>>()
                        ?? new Dictionary<string, string>();

        foreach (var route in options.Routes)
        {
            if (string.IsNullOrWhiteSpace(route.EventType))
            {
                throw new InvalidOperationException("IntegrationEvents:Routes 存在未配置 EventType 的路由。");
            }

            if (string.IsNullOrWhiteSpace(route.TargetService))
            {
                throw new InvalidOperationException($"集成事件 {route.EventType} 未配置 TargetService。");
            }

            if (!endpoints.ContainsKey(route.TargetService))
            {
                throw new InvalidOperationException(
                    $"集成事件 {route.EventType} 指向的 TargetService「{route.TargetService}」不存在于 ServiceEndpoints。");
            }

            if (string.IsNullOrWhiteSpace(route.Path))
            {
                throw new InvalidOperationException($"集成事件 {route.EventType} 未配置 Path。");
            }

            if (!route.Path.StartsWith("/", StringComparison.Ordinal))
            {
                throw new InvalidOperationException($"集成事件 {route.EventType} 的 Path 必须以 / 开头：{route.Path}");
            }
        }
    }
}