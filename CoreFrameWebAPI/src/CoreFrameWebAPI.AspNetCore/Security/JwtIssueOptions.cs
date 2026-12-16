using System.Collections.Generic;

namespace CoreFrameWebAPI.AspNetCore;

/// <summary>
/// 可配置的 JWT 签发参数。区别于旧 <c>TokenModelJwt</c>：
/// 支持唯一 jti、用户名/uid/角色 claim 名定制、自定义 claim 与显式有效期。
/// </summary>
public class JwtIssueOptions
{
    /// <summary>用户 id（写入 <see cref="UidClaimType"/>），必填。</summary>
    public string Uid { get; set; }

    /// <summary>用户名（写入 <see cref="UserNameClaimType"/>）。</summary>
    public string UserName { get; set; }

    /// <summary>角色编码集合，每个角色写一条同名 <see cref="RoleClaimType"/> claim。</summary>
    public IEnumerable<string> Roles { get; set; } = System.Array.Empty<string>();

    /// <summary>有效期；为 null 时使用签名设置中的默认有效期，再缺省 120 分钟。</summary>
    public TimeSpan? Lifetime { get; set; }

    /// <summary>jti；为 null/空白时自动生成 32 位无连字符 Guid。</summary>
    public string Jti { get; set; }

    /// <summary>uid claim 名，默认短名 uid。</summary>
    public string UidClaimType { get; set; } = "uid";

    /// <summary>用户名 claim 名，默认 unique_name。</summary>
    public string UserNameClaimType { get; set; } = "unique_name";

    /// <summary>角色 claim 名，默认短名 role（多角色为同名多条）。</summary>
    public string RoleClaimType { get; set; } = "role";

    /// <summary>额外 claim（值统一按字符串写入）。</summary>
    public IDictionary<string, string> ExtraClaims { get; set; }
}
