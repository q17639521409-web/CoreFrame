﻿using System;
using System.IO;
using System.Text;
using System.Threading;

namespace CoreFrameWebAPI.Core
{
    public class LogHelper
    {
        private const string LogDir = "log";

        public static void WriteLog(string name, string methodName, params string[] dataParas)
        {
            WriteInternal(name, methodName, dataParas);
        }

        public static void WriteErrorLog(string name, string methodName, Exception ex)
        {
            // 记录完整异常（含堆栈），而非仅 ex.Message
            WriteInternal(name, methodName, ex?.ToString());
        }

        private static void WriteInternal(string name, string methodName, params string[] dataParas)
        {
            // 使用局部 StringBuilder，避免静态字段在并发写日志时被互相覆盖
            var sb = new StringBuilder();
            string filename = name + "_" + DateTime.Now.ToString("yyyyMMdd") + ".txt";
            string fileDic = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, LogDir, DateTime.Now.ToString("yyyy-MM-dd"));
            if (!Directory.Exists(fileDic))
            {
                Directory.CreateDirectory(fileDic);
            }

            string filePath = Path.Combine(fileDic, filename);

            sb.Append(DateTime.Now.ToString() + "--");
            sb.Append(name + " -- ");
            sb.Append(methodName + " : ");
            for (int i = 0; i < dataParas.Length; i++)
            {
                sb.Append("\r\n" + dataParas[i] + "\r\n");
            }
            sb.Append("Current ThreadID:" + Thread.CurrentThread.ManagedThreadId.ToString() + "\r\n");

            // FileShare.ReadWrite 允许其他进程（如日志查看器）同时读取；统一 UTF-8 编码
            using (FileStream fs = new FileStream(filePath, FileMode.Append, FileAccess.Write, FileShare.ReadWrite))
            using (StreamWriter sw = new StreamWriter(fs, Encoding.UTF8))
            {
                sw.WriteLine(sb.ToString());
            }
        }
    }
}
