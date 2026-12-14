using Microsoft.Data.SqlClient;

namespace Dantal.Data
{
    public class Database
    {
        private string connectionString;

        public Database(IConfiguration configuration)
        {
            connectionString = configuration.GetConnectionString("DefaultConnection") ?? throw new Exception("строка подключения не найдена");
        }

        public SqlConnection GetConnection()
        {
            return new SqlConnection(connectionString);
        }
    }
}