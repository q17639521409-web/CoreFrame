// 补齐 Sdk.Web 才有的隐式 using（本包是类库，宿主相关命名空间需显式引入）
global using CoreFrameWebAPI.Abstractions;
global using CoreFrameWebAPI.Core;
global using Microsoft.AspNetCore.Builder;
global using Microsoft.AspNetCore.Hosting;
global using Microsoft.AspNetCore.Http;
global using Microsoft.AspNetCore.Routing;
global using Microsoft.Extensions.Configuration;
global using Microsoft.Extensions.DependencyInjection;
global using Microsoft.Extensions.Hosting;
global using Microsoft.Extensions.Logging;