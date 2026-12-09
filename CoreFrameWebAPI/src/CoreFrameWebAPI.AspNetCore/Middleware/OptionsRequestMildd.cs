﻿using CoreFrameWebAPI.Core;

namespace CoreFrameWebAPI.AspNetCore
{
    /// <summary>
    /// 请求头
    /// </summary>
    public class OptionsRequestMildd
    {
        private readonly RequestDelegate _next;

        private readonly ILogger<OptionsRequestMildd> _logger;

        public OptionsRequestMildd(RequestDelegate next, ILogger<OptionsRequestMildd> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task Invoke(HttpContext context)
        {
            if (context.Request.Method.ToUpper() == "OPTIONS")
            {
                if (!AppSetting.App("Startup", "Cors", "EnableAllIPs").GetCBool()
                    && Array.IndexOf(AppSetting.App("Startup", "Cors", "IPs").GetCString().Split(',')
                    , context.Request.Headers["Origin"].GetCString()) == -1)
                {
                    context.Response.StatusCode = 403;
                    return;
                }
                context.Response.StatusCode = 200;
                // 使用索引器赋值，避免 Headers.Add 在重复键时抛出 ArgumentException（ASP0019）
                context.Response.Headers["Access-Control-Allow-Credentials"] = "true";
                context.Response.Headers["Access-Control-Allow-Origin"] = context.Request.Headers["Origin"];
                context.Response.Headers["Access-Control-Allow-Methods"] = "POST,OPTIONS,GET,PUT,DELETE";
                context.Response.Headers["Access-Control-Allow-Headers"] = context.Request.Headers["Access-Control-Request-Headers"];
            }
            else
            {
                await _next(context);
            }
        }
    }
}
