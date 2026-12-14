using System;
using Polly;
using Polly.Extensions.Http;

namespace CoreFrameWebAPI.AspNetCore;

/// <summary>
/// 跨服务 HTTP 客户端装配：按 <c>ServiceEndpoints</c> 注册命名客户端，统一挂 Polly 管道。
/// 业务侧禁止裸 <c>HttpClient</c>，一律通过命名客户端或 Refit 走这套策略。
/// </summary>
public static class HttpClientSetup
{
    /// <summary>重试策略：瞬时错误重试 2 次，退避 2s、4s。</summary>
    public static IAsyncPolicy<HttpResponseMessage> RetryPolicy { get; } =
        HttpPolicyExtensions.HandleTransientHttpError()
                            .WaitAndRetryAsync(2, attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt)));

    /// <summary>单次尝试超时策略：5 秒。</summary>
    public static IAsyncPolicy<HttpResponseMessage> AttemptTimeoutPolicy { get; } =
        Policy.TimeoutAsync<HttpResponseMessage>(5);

    /// <summary>熔断策略：连续失败 5 次后熔断 30 秒。</summary>
    public static IAsyncPolicy<HttpResponseMessage> CircuitBreakerPolicy { get; } =
        HttpPolicyExtensions.HandleTransientHttpError()
                            .CircuitBreakerAsync(5, TimeSpan.FromSeconds(30));

    /// <summary>
    /// 注册 <c>ServiceEndpoints</c> 中的全部命名客户端。
    /// </summary>
    public static IServiceCollection AddFrameHttpClients(this IServiceCollection services, IConfiguration configuration)
    {
        var endpoints = configuration?.GetSection("ServiceEndpoints").Get<Dictionary<string, string>>()
                        ?? new Dictionary<string, string>();

        foreach (var endpoint in endpoints)
        {
            if (!Uri.TryCreate(endpoint.Value, UriKind.Absolute, out var baseUri)
                || (baseUri.Scheme != Uri.UriSchemeHttp && baseUri.Scheme != Uri.UriSchemeHttps))
            {
                throw new InvalidOperationException(
                    $"ServiceEndpoints:{endpoint.Key} 不是合法的 http/https 绝对地址：{endpoint.Value}");
            }

            services.AddHttpClient(endpoint.Key, client =>
                    {
                        client.BaseAddress = new Uri(endpoint.Value.TrimEnd('/') + "/");
                        // 整条管道（含重试）总上限
                        client.Timeout = TimeSpan.FromSeconds(30);
                    })
                    .AddPolicyHandler(RetryPolicy)            // 外层：重试
                    .AddPolicyHandler(AttemptTimeoutPolicy)   // 中层：每次尝试超时
                    .AddPolicyHandler(CircuitBreakerPolicy);  // 内层：熔断统计真实失败
        }

        return services;
    }

    /// <summary>
    /// 按服务名取基地址，供业务侧注册 Refit 客户端时复用同一份配置。
    /// 服务未配置时抛 <see cref="InvalidOperationException"/>，避免运行期拼出空地址。
    /// </summary>
    public static Uri GetServiceBaseAddress(this IConfiguration configuration, string serviceName)
    {
        var address = configuration?.GetSection("ServiceEndpoints")[serviceName];
        if (string.IsNullOrWhiteSpace(address))
        {
            throw new InvalidOperationException($"ServiceEndpoints:{serviceName} 未配置。");
        }

        return new Uri(address.TrimEnd('/') + "/");
    }
}