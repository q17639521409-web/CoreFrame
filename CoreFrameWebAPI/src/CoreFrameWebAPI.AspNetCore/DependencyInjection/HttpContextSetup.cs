﻿using System.Collections.Generic;

namespace CoreFrameWebAPI.AspNetCore
{
    ///
    public static class HttpContextSetup
    {
        public static void AddFrameHttpContext(this IServiceCollection services)
        {
            if (services == null)
            {
                throw new ArgumentNullException("services");
            }
            services.AddSingleton<IHttpContextAccessor, HttpContextAccessor>();
            //services.AddScoped<IHttpContextCore, HttpContextCore>();
            //services.AddScoped<IUser, AspNetUser>();
        }
    }
}
