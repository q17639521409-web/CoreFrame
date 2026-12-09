﻿using CoreFrameWebAPI.Core;

namespace CoreFrameWebAPI.AspNetCore
{
    public class BaseDBConfig
    {
        public static (List<MutiDBOperate> allDbs, List<MutiDBOperate> slaveDbs) MutiConnectionString => MutiInitConn();

        private static string DifDBConnOfSecurity(string connFile, string conn)
        {
            if (File.Exists(connFile))
            {
                return File.ReadAllText(connFile).Trim();
            }
            return conn;
        }

        public static (List<MutiDBOperate>, List<MutiDBOperate>) MutiInitConn()
        {
            List<MutiDBOperate> item = (from db in AppSetting.App<MutiDBOperate>(new string[1] { "DBS" })
                                        where db.Enabled && db.MainConnId.GetIsEmptyOrNull()
                                        select db).ToList();
            List<MutiDBOperate> item2 = (from db in AppSetting.App<MutiDBOperate>(new string[1] { "DBS" })
                                         where db.Enabled && db.MainConnId.GetIsNotEmptyOrNull()
                                         select db).ToList();
            return (item, item2);
        }

    }
}
