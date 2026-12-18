using Microsoft.Data.SqlClient;
using System.Data;
using Dantal.Models;

namespace Dantal.Data
{
    public class TestRepository
    {
        private Database db;

        public TestRepository(Database database)
        {
            db = database;
        }

        public List<Test> GetByTeacher(int teacherId)
        {
            List<Test> tests = new List<Test>();

            using (SqlConnection connection = db.GetConnection())
            {
                connection.Open();

                string query = "SELECT * FROM dbo.Tests WHERE TeacherId = @teacherId ORDER BY CreatedAt DESC";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@teacherId", SqlDbType.Int).Value = teacherId;

                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            Test test = new Test();

                            test.Id = reader.GetInt32(0);
                            test.TeacherId = reader.GetInt32(1);
                            test.Title = reader.GetString(2);
                            test.Description = reader.IsDBNull(3) ? null : reader.GetString(3);
                            test.TimeLimit = reader.GetInt32(4);
                            test.CreatedAt = reader.GetDateTime(5);
                            test.IsPublished = reader.GetBoolean(6);

                            tests.Add(test);
                        }
                    }
                }
            }

            return tests;
        }

        public int AddTest(Test test)
        {
            using (SqlConnection connection = db.GetConnection())
            {
                connection.Open();

                string query = @"INSERT INTO dbo.Tests
                    (TeacherId, Title, Description, TimeLimit)
                    OUTPUT INSERTED.Id
                    VALUES (@teacherId, @title, @description, @timeLimit)";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@teacherId", SqlDbType.Int).Value = test.TeacherId;
                    command.Parameters.Add("@title", SqlDbType.NVarChar, 150).Value = test.Title;
                    command.Parameters.Add("@description", SqlDbType.NVarChar, 500).Value =
                        (object?)test.Description ?? DBNull.Value;
                    command.Parameters.Add("@timeLimit", SqlDbType.Int).Value = test.TimeLimit;

                    return Convert.ToInt32(command.ExecuteScalar());
                }
            }
        }
        public Test? GetById(int id, int teacherId)
        {
            using (SqlConnection connection = db.GetConnection())
            {
                connection.Open();

                string query = "SELECT * FROM dbo.Tests WHERE Id = @id AND TeacherId = @teacherId";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@id", SqlDbType.Int).Value = id;
                    command.Parameters.Add("@teacherId", SqlDbType.Int).Value = teacherId;

                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            Test test = new Test();

                            test.Id = reader.GetInt32(0);
                            test.TeacherId = reader.GetInt32(1);
                            test.Title = reader.GetString(2);
                            test.Description = reader.IsDBNull(3) ? null : reader.GetString(3);
                            test.TimeLimit = reader.GetInt32(4);
                            test.CreatedAt = reader.GetDateTime(5);
                            test.IsPublished = reader.GetBoolean(6);

                            return test;
                        }
                    }
                }
            }

            return null;
        }

        public bool UpdateTest(Test test)
        {
            using (SqlConnection connection = db.GetConnection())
            {
                connection.Open();

                string query = @"UPDATE dbo.Tests
            SET Title = @title,
                Description = @description,
                TimeLimit = @timeLimit
            WHERE Id = @id AND TeacherId = @teacherId
                AND IsPublished = 0";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@id", SqlDbType.Int).Value = test.Id;
                    command.Parameters.Add("@teacherId", SqlDbType.Int).Value = test.TeacherId;
                    command.Parameters.Add("@title", SqlDbType.NVarChar, 150).Value = test.Title;
                    command.Parameters.Add("@description", SqlDbType.NVarChar, 500).Value =
                        (object?)test.Description ?? DBNull.Value;
                    command.Parameters.Add("@timeLimit", SqlDbType.Int).Value = test.TimeLimit;

                    return command.ExecuteNonQuery() > 0;
                }
            }
        }
        public bool DeleteTest(int id, int teacherId)
        {
            using (SqlConnection connection = db.GetConnection())
            {
                connection.Open();

                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    string query = @"
                IF EXISTS (
                    SELECT 1 FROM dbo.Tests WITH (UPDLOCK, HOLDLOCK)
                    WHERE Id = @id AND TeacherId = @teacherId
                    AND IsPublished = 0
                )
                AND NOT EXISTS (
                    SELECT 1 FROM dbo.Attempts WHERE TestId = @id
                )
                BEGIN
                    DELETE FROM dbo.Options
                    WHERE QuestionId IN (
                        SELECT Id FROM dbo.Questions WHERE TestId = @id
                    );

                    DELETE FROM dbo.Questions WHERE TestId = @id;

                    DELETE FROM dbo.Tests WHERE Id = @id;

                    SELECT 1;
                END
                ELSE
                BEGIN
                    SELECT 0;
                END";

                    using (SqlCommand command = new SqlCommand(query, connection, transaction))
                    {
                        command.Parameters.Add("@id", SqlDbType.Int).Value = id;
                        command.Parameters.Add("@teacherId", SqlDbType.Int).Value = teacherId;

                        bool result = Convert.ToInt32(command.ExecuteScalar()) == 1;

                        transaction.Commit();

                        return result;
                    }
                }
            }
        }
        public bool PublishTest(int id, int teacherId)
        {
            using (SqlConnection connection = db.GetConnection())
            {
                connection.Open();

                string query = @"UPDATE dbo.Tests
            SET IsPublished = 1
            WHERE Id = @id
            AND TeacherId = @teacherId
            AND IsPublished = 0
            AND EXISTS (
                SELECT 1 FROM dbo.Questions
                WHERE TestId = @id
            )";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@id", SqlDbType.Int).Value = id;
                    command.Parameters.Add("@teacherId", SqlDbType.Int).Value = teacherId;

                    return command.ExecuteNonQuery() > 0;
                }
            }
        }
        public List<Test> GetPublishedTests()
        {
            List<Test> tests = new List<Test>();

            using (SqlConnection connection = db.GetConnection())
            {
                connection.Open();

                string query = @"SELECT Id, TeacherId, Title, Description,
            TimeLimit, CreatedAt, IsPublished
            FROM dbo.Tests
            WHERE IsPublished = 1
            ORDER BY CreatedAt DESC";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            Test test = new Test();

                            test.Id = reader.GetInt32(0);
                            test.TeacherId = reader.GetInt32(1);
                            test.Title = reader.GetString(2);
                            test.Description = reader.IsDBNull(3)
                                ? null : reader.GetString(3);
                            test.TimeLimit = reader.GetInt32(4);
                            test.CreatedAt = reader.GetDateTime(5);
                            test.IsPublished = reader.GetBoolean(6);

                            tests.Add(test);
                        }
                    }
                }
            }

            return tests;
        }
    }
}