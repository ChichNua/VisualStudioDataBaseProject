using FirebirdSql.Data.FirebirdClient;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CursedWork
{
    class SQLConnect
    {

        public static FbConnection Connections;
        
        private static string LoadCurrentPath()
        {
            return  @"C:\Windows\system32\music_school_db.fdb";
        }

        public static void Connect()
        {
            Connections = new FbConnection();
            FbConnectionStringBuilder Base = new FbConnectionStringBuilder();
            Base.DataSource = "localhost";
            Base.UserID = "SYSDBA";
            Base.Password = "masterkey";
            Base.Database = LoadCurrentPath();
            Base.Port = 3050;
            Base.Charset = "utf8";
            //Base.Charset = "win1251";

            string _connect = Base.ToString();

            Connections.ConnectionString = _connect;
        }
    }
}
