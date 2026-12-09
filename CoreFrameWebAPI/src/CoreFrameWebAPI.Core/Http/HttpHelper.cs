﻿using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Security;
using System.Text;
using System.Threading.Tasks;
using CoreFrameWebAPI.Core;

namespace CoreFrameWebAPI.Core
{
    /// <summary>
    /// 请求类型
    /// </summary>
    public enum HttpType
    {
        PUT = 0,
        GET = 1,
        POST = 2,
        DELETE = 3
    }

    /// <summary>
    /// Body类型
    /// </summary>
    public enum BodyType
    {
        Form,
        Json,
        ListJson,
        XML,
        Multipart
    }

    /// <summary>
    /// 上传文件流用
    /// </summary>
    public class FormItemModel
    {
        /// <summary>
        /// 表单键，request["key"]
        /// </summary>
        public string Key { set; get; }

        /// <summary>
        /// 表单值,上传文件时忽略，request["key"].value
        /// </summary>
        public string Value { set; get; }

        /// <summary>
        /// 是否是文件
        /// </summary>
        public bool IsFile
        {
            get
            {
                if (FileContent == null || FileContent.Length == 0)
                { return false; }
                else { return true; }
            }
        }

        /// <summary>
        /// 上传的文件名
        /// </summary>
        public string FileName { set; get; }

        /// <summary>
        /// 上传的文件内容
        /// </summary>
        public Stream FileContent { set; get; }
    }

    public class HttpRequestHelper
    {
        public string Uri;
        public HttpType Type;
        public BodyType BodyType;
        public Encoding ContentEncoding = Encoding.UTF8;
        public Dictionary<string, string> Query = new Dictionary<string, string>();
        public Dictionary<string, string> Header = new Dictionary<string, string>();
        public Dictionary<string, object> Body = new Dictionary<string, object>();
        public List<Dictionary<string, object>> BodyList = new List<Dictionary<string, object>>();
        public List<FormItemModel> FormModelList = new List<FormItemModel>();
        public string BodyStr;
        public byte[] BodyBytes;
        public int Timeout = 300000;
        public bool UseProxy = false;

        /// <summary>
        /// 校验HTTPS证书
        /// </summary>
        public bool CheckCertValid = false;

        public string ProxyUrl = "";
        public int ProxyPort = 0;
        //拼接Query到url
        public string UriWithQuery
        {
            get
            {
                var query = ParseQueryString(Query);
                return Uri + (query == "" ? "" : "?" + query);
            }
        }

        public string Request()
        {
            string rt = string.Empty;
            HttpClientHandler handler = null;
            HttpClient client = null;
            try
            {
                handler = new HttpClientHandler
                {
                    AutomaticDecompression = DecompressionMethods.All,
                    AllowAutoRedirect = true,
                    MaxAutomaticRedirections = 1
                };

                // 证书校验仅作用于本次请求，不再写入进程级 ServicePointManager（避免全局关闭证书校验）
                if (!CheckCertValid && Uri.ToLower().StartsWith("https"))
                {
                    handler.ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true;
                }

                if (UseProxy && !string.IsNullOrEmpty(ProxyUrl))
                {
                    handler.Proxy = new WebProxy(ProxyUrl, ProxyPort);
                    handler.UseProxy = true;
                }

                client = new HttpClient(handler)
                {
                    Timeout = TimeSpan.FromMilliseconds(Timeout)
                };

                using (var request = new HttpRequestMessage(new HttpMethod(Type.ToString()), UriWithQuery))
                {
                    foreach (var item in Header)
                    {
                        request.Headers.TryAddWithoutValidation(item.Key, item.Value);
                    }

                    HttpContent content = BuildContent();
                    if (content != null)
                    {
                        request.Content = content;
                    }

                    using (var response = client.SendAsync(request).GetAwaiter().GetResult())
                    {
                        rt = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    }
                }
            }
            catch (Exception ex)
            {
                rt = ex.Message;
            }
            finally
            {
                client?.Dispose();
                handler?.Dispose();
            }
            return rt;
        }

        private HttpContent BuildContent()
        {
            switch (BodyType)
            {
                case BodyType.Form:
                    {
                        var bodydata = Body.Select(pair => pair.Key + "=" + pair.Value.GetCString())
                            .DefaultIfEmpty("")
                            .Aggregate((a, b) => a + "&" + b);
                        return new StringContent(bodydata, ContentEncoding, "application/x-www-form-urlencoded");
                    }
                case BodyType.Json:
                    return new StringContent(JsonHelper.ObjectToJson(Body), ContentEncoding, "application/json");
                case BodyType.ListJson:
                    return new StringContent(JsonHelper.ObjectToJson(BodyList), ContentEncoding, "application/json");
                case BodyType.XML:
                    return new StringContent(BodyStr ?? string.Empty, ContentEncoding, "text/xml");
                case BodyType.Multipart:
                    return BuildMultipartContent();
                default:
                    return null;
            }
        }

        private HttpContent BuildMultipartContent()
        {
            string boundary = "----" + DateTime.Now.Ticks.ToString("x");
            var multipart = new MultipartFormDataContent(boundary);
            if (FormModelList != null && FormModelList.Count > 0)
            {
                foreach (var item in FormModelList)
                {
                    if (item.IsFile && item.FileContent != null)
                    {
                        var streamContent = new StreamContent(item.FileContent);
                        multipart.Add(streamContent, item.Key, item.FileName ?? "file");
                    }
                    else
                    {
                        multipart.Add(new StringContent(item.Value ?? string.Empty, ContentEncoding), item.Key);
                    }
                }
            }
            return multipart;
        }

        public static string ParseQueryString(Dictionary<string, string> querys)
        {
            if (querys.Count == 0)
                return "";
            return querys
                .Select(pair => pair.Key + "=" + pair.Value)
                .Aggregate((a, b) => a + "&" + b);
        }

        /// <summary>
        /// https 签名跳过（保留以兼容外部调用；新实现使用请求级回调，不再全局生效）
        /// </summary>
        /// <param name="send"></param>
        /// <param name="certificate"></param>
        /// <param name="chain"></param>
        /// <param name="sslPolicyErrors"></param>
        /// <returns></returns>
        public Boolean RemoteCertificateValidationCallback(object send, System.Security.Cryptography.X509Certificates.X509Certificate certificate, System.Security.Cryptography.X509Certificates.X509Chain chain, System.Net.Security.SslPolicyErrors sslPolicyErrors)
        {
            return true;
        }

        /// <summary>
        /// 通用返回信息类
        /// </summary>
        public class ResultModel
        {
            /// <summary>
            /// 状态码
            /// </summary>
            public string resultCode { get; set; } = "100000";
            /// <summary>
            /// 返回信息
            /// </summary>
            public string resultMsg { get; set; } = "执行成功";
            /// <summary>
            /// 返回数据集合
            /// </summary>
            public object data { get; set; }
            /// <summary>
            /// 方法名
            /// </summary>
            public string methodName { get; set; }
        }
    }
}
