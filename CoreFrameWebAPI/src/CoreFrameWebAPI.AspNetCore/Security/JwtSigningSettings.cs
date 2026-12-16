using System;
using CoreFrameWebAPI.Core;

namespace CoreFrameWebAPI.AspNetCore;

/// <summary>
/// JWT 签发参数（issuer/audience/密钥/默认有效期）。
/// 可显式构造以便单元测试或多密钥场景，也可用 <see cref="FromAppSetting"/> 从配置读取。
/// </summary>
public class JwtSigningSettings
{
    /// <summary>签发者 Issuer。</summary>
    public string Issuer { get; set; } = "";

    /// <summary>受众 Audience。</summary>
    public string Audience { get; set; } = "";

    /// <summary>签名密钥（HS256，长度需满足密钥强度要求）。</summary>
    public string Secret { get; set; } = "";

    /// <summary>默认有效期；为 null 时由签发方法兜底 120 分钟。</summary>
    public TimeSpan? DefaultLifetime { get; set; }

    /// <summary>
    /// 从 AppSetting 的 Audience 节读取；Expiration 按“分钟”解析（与业务侧既有约定一致），
    /// 缺失或非法时回退 120 分钟。
    /// </summary>
    public static JwtSigningSettings FromAppSetting()
    {
        var minutes = int.TryParse(AppSetting.App("Audience", "Expiration"), out var m) && m > 0
            ? m
            : 120;

        return new JwtSigningSettings
        {
            Issuer = AppSetting.App("Audience", "Issuer"),
            Audience = AppSetting.App("Audience", "Audience"),
            Secret = AppSetting.App("Audience", "Secret"),
            DefaultLifetime = TimeSpan.FromMinutes(minutes)
        };
    }
}
