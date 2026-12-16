﻿using CoreFrameWebAPI.Core;
using Microsoft.IdentityModel.Tokens;
using System;
using System.Collections.Generic;
using System.IdentityModel.Tokens.Jwt;
using System.Linq;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;

namespace CoreFrameWebAPI.AspNetCore
{
    /// <summary>
    /// JWT颁发通行证
    /// </summary>
    public class JwtHelper
    {
        #region  颁发

        public static readonly string Issuer = AppSetting.App("Audience", "Issuer");
        public static readonly string Audience = AppSetting.App("Audience", "Audience");
        public static readonly string Audience_Secret_File = AppSetting.App("Audience", "Secret");

        public static string IssueJwt(TokenModelJwt tokenModel)
        {
            string text = AppSetting.App("Audience", "Issuer");
            string value = AppSetting.App("Audience", "Audience");
            string audience_Secret_String = Audience_Secret_File;
            List<Claim> list = new List<Claim>
        {
            new Claim("jti", tokenModel.Uid.ToString()),
            new Claim("iat", $"{new DateTimeOffset(DateTime.Now).ToUnixTimeSeconds()}"),
            new Claim("nbf", $"{new DateTimeOffset(DateTime.Now).ToUnixTimeSeconds()}"),
            new Claim("exp", $"{new DateTimeOffset(tokenModel.IsPermanent.GetCBool() ? DateTime.MaxValue.ToUniversalTime() : DateTime.Now.AddSeconds(3600.0)).ToUnixTimeSeconds()}"),
            new Claim("http://schemas.microsoft.com/ws/2008/06/identity/claims/expiration", tokenModel.IsPermanent.GetCBool() ? DateTime.MaxValue.ToString() : DateTime.Now.AddSeconds(3600.0).ToString()),
            new Claim("iss", text),
            new Claim("aud", value)
        };
            list.AddRange(from s in tokenModel.Role.Split(',')
                          select new Claim("http://schemas.microsoft.com/ws/2008/06/identity/claims/role", s));
            SigningCredentials signingCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(audience_Secret_String)), "HS256");
            SigningCredentials signingCredentials2 = signingCredentials;
            JwtSecurityToken token = new JwtSecurityToken(text, null, list, null, null, signingCredentials2);
            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        public static TokenModelJwt SerializeJwt(string jwtStr)
        {
            JwtSecurityTokenHandler jwtSecurityTokenHandler = new JwtSecurityTokenHandler();
            TokenModelJwt result = new TokenModelJwt();
            if (jwtStr.GetIsNotEmptyOrNull() && jwtSecurityTokenHandler.CanReadToken(jwtStr))
            {
                JwtSecurityToken jwtSecurityToken = jwtSecurityTokenHandler.ReadJwtToken(jwtStr);
                jwtSecurityToken.Payload.TryGetValue("http://schemas.microsoft.com/ws/2008/06/identity/claims/role", out var value);
                jwtSecurityToken.Payload.TryGetValue("http://schemas.microsoft.com/ws/2008/06/identity/claims/expiration", out var value2);
                result = new TokenModelJwt
                {
                    Uid = jwtSecurityToken.Id.GetCString(),
                    Role = ((value != null) ? value.GetCString() : ""),
                    Expiration = value2.GetCDate(),
                    IsPermanent = (value2.GetCDate().Date == DateTime.MaxValue.GetCDate().Date)
                };
            }
            return result;
        }
        #endregion

        #region 可配置签发（1.2.0 新增，旧 IssueJwt 行为保持不变）

        /// <summary>
        /// 可配置签发 JWT：签名参数与默认有效期取自 AppSetting（Audience 节）。
        /// 过期优先级：<see cref="JwtIssueOptions.Lifetime"/>
        /// &gt; Audience:Expiration（分钟）&gt; 120 分钟。
        /// </summary>
        public static string IssueToken(JwtIssueOptions options)
            => IssueToken(JwtSigningSettings.FromAppSetting(), options);

        /// <summary>
        /// 可配置签发 JWT：显式传入签名参数（便于单元测试、多密钥/多租户场景）。
        /// claim 一律使用短名原样写入（jti/uid/unique_name/role），不做 URI 长名转换。
        /// </summary>
        public static string IssueToken(JwtSigningSettings settings, JwtIssueOptions options)
        {
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            if (options == null) throw new ArgumentNullException(nameof(options));
            if (string.IsNullOrWhiteSpace(settings.Secret))
            {
                throw new InvalidOperationException("JWT Secret 未配置（Audience:Secret）");
            }
            if (string.IsNullOrWhiteSpace(options.Uid))
            {
                throw new ArgumentException("Uid 不能为空", nameof(options));
            }

            var lifetime = options.Lifetime
                ?? settings.DefaultLifetime
                ?? TimeSpan.FromMinutes(120);

            var claims = new List<Claim>
            {
                new Claim("jti", string.IsNullOrWhiteSpace(options.Jti)
                    ? Guid.NewGuid().ToString("N")
                    : options.Jti),
                new Claim(options.UidClaimType, options.Uid),
                new Claim(options.UserNameClaimType, options.UserName ?? "")
            };

            foreach (var role in (options.Roles ?? Enumerable.Empty<string>())
                         .Where(x => !string.IsNullOrWhiteSpace(x)))
            {
                claims.Add(new Claim(options.RoleClaimType, role));
            }

            if (options.ExtraClaims != null)
            {
                foreach (var kv in options.ExtraClaims)
                {
                    claims.Add(new Claim(kv.Key, kv.Value ?? ""));
                }
            }

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(settings.Secret));
            var signingCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var now = DateTime.UtcNow;

            var token = new JwtSecurityToken(
                issuer: settings.Issuer,
                audience: settings.Audience,
                claims: claims,
                notBefore: now,
                expires: now.Add(lifetime),
                signingCredentials: signingCredentials);

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        #endregion
    }

    public class TokenModelJwt
    {
        public string Uid { get; set; }

        public string Role { get; set; }

        public DateTime Expiration { get; set; }

        public bool IsPermanent { get; set; }
        /// <summary>
        /// 过期时间 (分钟)
        /// </summary>
        public int PastDueTime { get; set; }
    }
}
