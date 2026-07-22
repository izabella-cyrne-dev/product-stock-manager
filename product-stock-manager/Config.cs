
using Npgsql;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Sistema_de_Estoque_de_Produtos
{
    internal class Config
    {
        public string serverName = "localhost";
        public string port = "5432";
        public string userName = "postgres";
        public string password = "1234";
        public string dtBaseName = "dbEstoque";

        public string ConnString()
        {
            var builder = new NpgsqlConnectionStringBuilder
            {
                Host = serverName,
                Port = int.Parse(port),
                Username = userName,
                Password = password,
                Database = dtBaseName
            };

            return builder.ConnectionString;
            // return $"Server = {serverName}; Port = {port}; User = {userName}; Password = {password}; Data base = {dtBaseName};";
        }

    }
}
