using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Text;
using System.Text.Json;
using CoreFrameWebAPI.AspNetCore;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace CoreFrameWebAPI.Tests;

/// <summary>
/// JwtHelper.IssueToken 可配置签发重载测试。
/// 直接解码 payload 断言原始短名 claim（不经过入站 claim 映射），并用验签保证令牌可被校验侧接受。
/// </summary>
public class JwtTokenFactoryTests
{
    private const string Secret = "unit-test-secret-key-0123456789-abcdef"; // >= 32 字符

    private static JwtSigningSettings Settings(TimeSpan? defaultLifetime = null) => new()
    {
        Issuer = "test-issuer",
        Audience = "test-audience",
        Secret = Secret,
        DefaultLifetime = defaultLifetime
    };

    private static JsonElement Payload(string token)
    {
        var part = token.Split('.')[1].Replace('-', '+').Replace('_', '/');
        switch (part.Length % 4)
        {
            case 2: part += "=="; break;
            case 3: part += "="; break;
        }

        var bytes = Convert.FromBase64String(part);
        return JsonDocument.Parse(bytes).RootElement;
    }

    [Fact]
    public void IssueToken_固定claims与多角色_写入原始短名()
    {
        var token = JwtHelper.IssueToken(Settings(), new JwtIssueOptions
        {
            Uid = "7",
            UserName = "alice",
            Jti = "fixed-jti",
            Roles = new[] { "admin", "common" }
        });

        var p = Payload(token);

        Assert.Equal("7", p.GetProperty("uid").GetString());
        Assert.Equal("alice", p.GetProperty("unique_name").GetString());
        Assert.Equal("fixed-jti", p.GetProperty("jti").GetString());
        Assert.Equal("test-issuer", p.GetProperty("iss").GetString());
        Assert.Equal("test-audience", p.GetProperty("aud").GetString());

        var roles = p.GetProperty("role").EnumerateArray().Select(x => x.GetString()).ToList();
        Assert.Contains("admin", roles);
        Assert.Contains("common", roles);
    }

    [Fact]
    public void IssueToken_未指定Jti_自动生成32位且每次不同()
    {
        var t1 = JwtHelper.IssueToken(Settings(), new JwtIssueOptions { Uid = "1" });
        var t2 = JwtHelper.IssueToken(Settings(), new JwtIssueOptions { Uid = "1" });

        var j1 = Payload(t1).GetProperty("jti").GetString();
        var j2 = Payload(t2).GetProperty("jti").GetString();

        Assert.Equal(32, j1.Length);
        Assert.DoesNotContain("-", j1);
        Assert.NotEqual(j1, j2);
    }

    [Fact]
    public void IssueToken_显式有效期30分钟_exp与nbf相差约1800秒()
    {
        var token = JwtHelper.IssueToken(Settings(), new JwtIssueOptions
        {
            Uid = "1",
            Lifetime = TimeSpan.FromMinutes(30)
        });

        var p = Payload(token);
        var exp = p.GetProperty("exp").GetInt64();
        var nbf = p.GetProperty("nbf").GetInt64();

        Assert.InRange(exp - nbf, 1790, 1810);
    }

    [Fact]
    public void IssueToken_无角色_不写role声明()
    {
        var token = JwtHelper.IssueToken(Settings(), new JwtIssueOptions { Uid = "1" });

        Assert.False(Payload(token).TryGetProperty("role", out _));
    }

    [Fact]
    public void IssueToken_额外claims_原样写入()
    {
        var token = JwtHelper.IssueToken(Settings(), new JwtIssueOptions
        {
            Uid = "1",
            ExtraClaims = new Dictionary<string, string> { ["tenant"] = "t-001" }
        });

        Assert.Equal("t-001", Payload(token).GetProperty("tenant").GetString());
    }

    [Fact]
    public void IssueToken_签发令牌可通过标准验签()
    {
        var token = JwtHelper.IssueToken(Settings(TimeSpan.FromMinutes(5)), new JwtIssueOptions
        {
            Uid = "1",
            Roles = new[] { "admin" }
        });

        var handler = new JwtSecurityTokenHandler();
        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = "test-issuer",
            ValidateAudience = true,
            ValidAudience = "test-audience",
            ValidateLifetime = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Secret))
        };

        handler.ValidateToken(token, validationParameters, out _); // 不抛异常即通过
    }

    [Fact]
    public void IssueToken_缺少Uid_抛ArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            JwtHelper.IssueToken(Settings(), new JwtIssueOptions()));
    }

    [Fact]
    public void IssueToken_缺少Secret_抛InvalidOperationException()
    {
        var settings = new JwtSigningSettings
        {
            Issuer = "i",
            Audience = "a",
            Secret = "",
            DefaultLifetime = null
        };

        Assert.Throws<InvalidOperationException>(() =>
            JwtHelper.IssueToken(settings, new JwtIssueOptions { Uid = "1" }));
    }
}
