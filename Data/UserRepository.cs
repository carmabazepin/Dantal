using Microsoft.Data.SqlClient;
using System.Data;
using Dantal.Models;

namespace Dantal.Data
{
    public class UserRepository
    {
        private Database db;

        public UserRepository(Database database)
        {
            db = database;
        }

        public User? GetByLogin(string login)
        {
            using (SqlConnection connection = db.GetConnection())
            {
                connection.Open();

                string query = "SELECT Id, Login, PasswordHash, FullName, Role FROM dbo.Users WHERE Login = @login";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@login", SqlDbType.NVarChar, 50).Value = login;

                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            User user = new User();

                            user.Id = reader.GetInt32(0);
                            user.Login = reader.GetString(1);
                            user.PasswordHash = reader.GetString(2);
                            user.FullName = reader.GetString(3);
                            user.Role = reader.GetString(4);

                            return user;
                        }
                    }
                }
            }

            return null;
        }

        public void AddUser(User user)
        {
            using (SqlConnection connection = db.GetConnection())
            {
                connection.Open();

                string query = "INSERT INTO dbo.Users (Login, PasswordHash, FullName, Role) VALUES (@login, @password, @name, @role)";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@login", SqlDbType.NVarChar, 50).Value = user.Login;
                    command.Parameters.Add("@password", SqlDbType.NVarChar, 512).Value = user.PasswordHash;
                    command.Parameters.Add("@name", SqlDbType.NVarChar, 100).Value = user.FullName;
                    command.Parameters.Add("@role", SqlDbType.NVarChar, 20).Value = user.Role;

                    command.ExecuteNonQuery();
                }
            }
        }
        public bool RegisterStudent(User user)
        {
            using (SqlConnection connection = db.GetConnection())
            {
                connection.Open();

                string query = @"INSERT INTO dbo.Users
            (Login, PasswordHash, FullName, Role)
            VALUES (@login, @passwordHash, @fullName, 'student')";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@login", SqlDbType.NVarChar, 50).Value = user.Login;
                    command.Parameters.Add("@passwordHash", SqlDbType.NVarChar, 512).Value = user.PasswordHash;
                    command.Parameters.Add("@fullName", SqlDbType.NVarChar, 100).Value = user.FullName;

                    try
                    {
                        return command.ExecuteNonQuery() > 0;
                    }
                    catch (SqlException ex) when (ex.Number == 2601 || ex.Number == 2627)
                    {
                        return false;
                    }
                }
            }
        }
    }
}