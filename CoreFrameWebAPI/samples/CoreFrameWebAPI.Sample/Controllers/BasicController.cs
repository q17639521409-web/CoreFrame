﻿using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace CoreFrameWebAPI.Sample
{
    [ApiController]
    [Route("api/[controller]/[action]")]
    [Authorize("Permission")]
    public class BasicController : ControllerBase
    {
    } 
}
    