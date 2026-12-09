﻿using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CoreFrameWebAPI.AspNetCore
{
    public interface IHttpContextCore
    {
        string IP { get; }

        string API { get; }

        string User { get; }
    }

}
