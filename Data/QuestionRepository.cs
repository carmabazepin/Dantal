using Microsoft.Data.SqlClient;
using System.Data;
using Dantal.Models;

namespace Dantal.Data
{
    public class QuestionRepository
    {
        private Database db;

        public QuestionRepository(Database database)
        {
            db = database;
        }

        public List<Question> GetByTest(int testId, int teacherId)
        {
            List<Question> questions = new List<Question>();

            using (SqlConnection connection = db.GetConnection())
            {
                connection.Open();

                string query = @"SELECT q.Id, q.TestId, q.QuestionText,
                    q.QuestionType, q.Points, q.CorrectAnswer
                    FROM dbo.Questions q
                    JOIN dbo.Tests t ON q.TestId = t.Id
                    WHERE q.TestId = @testId
                    AND t.TeacherId = @teacherId
                    ORDER BY q.Id";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@testId", SqlDbType.Int).Value = testId;
                    command.Parameters.Add("@teacherId", SqlDbType.Int).Value = teacherId;

                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            Question question = new Question();

                            question.Id = reader.GetInt32(0);
                            question.TestId = reader.GetInt32(1);
                            question.QuestionText = reader.GetString(2);
                            question.QuestionType = reader.GetString(3);
                            question.Points = reader.GetInt32(4);
                            question.CorrectAnswer = reader.IsDBNull(5)
                                ? null : reader.GetString(5);

                            questions.Add(question);
                        }
                    }
                }
            }


            return questions;
        }
        public bool AddQuestion(Question question, int teacherId,
    List<QuestionOption> options)
        {
            using (SqlConnection connection = db.GetConnection())
            {
                connection.Open();

                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    string query = @"INSERT INTO dbo.Questions
                (TestId, QuestionText, QuestionType, Points, CorrectAnswer)
                OUTPUT INSERTED.Id
                SELECT Id, @text, @type, @points, @answer
                FROM dbo.Tests WITH (UPDLOCK, HOLDLOCK)
                WHERE Id = @testId AND TeacherId = @teacherId
                AND IsPublished = 0";

                    int questionId;

                    using (SqlCommand command = new SqlCommand(query, connection, transaction))
                    {
                        command.Parameters.Add("@testId", SqlDbType.Int).Value = question.TestId;
                        command.Parameters.Add("@teacherId", SqlDbType.Int).Value = teacherId;
                        command.Parameters.Add("@text", SqlDbType.NVarChar, 1000).Value = question.QuestionText;
                        command.Parameters.Add("@type", SqlDbType.NVarChar, 20).Value = question.QuestionType;
                        command.Parameters.Add("@points", SqlDbType.Int).Value = question.Points;
                        command.Parameters.Add("@answer", SqlDbType.NVarChar, 500).Value =
                            (object?)question.CorrectAnswer ?? DBNull.Value;

                        object? result = command.ExecuteScalar();

                        if (result == null)
                        {
                            transaction.Rollback();
                            return false;
                        }

                        questionId = Convert.ToInt32(result);
                    }

                    foreach (var option in options)
                    {
                        string optionQuery = @"INSERT INTO dbo.Options
                    (QuestionId, OptionText, IsCorrect)
                    VALUES (@questionId, @text, @correct)";

                        using (SqlCommand command = new SqlCommand(optionQuery, connection, transaction))
                        {
                            command.Parameters.Add("@questionId", SqlDbType.Int).Value = questionId;
                            command.Parameters.Add("@text", SqlDbType.NVarChar, 500).Value = option.OptionText!;
                            command.Parameters.Add("@correct", SqlDbType.Bit).Value = option.IsCorrect;

                            command.ExecuteNonQuery();
                        }
                    }

                    transaction.Commit();

                    return true;
                }
            }
        }
        public bool DeleteQuestion(int id, int testId, int teacherId)
        {
            using (SqlConnection connection = db.GetConnection())
            {
                connection.Open();

                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    string query = @"
                IF EXISTS (
                    SELECT 1 FROM dbo.Tests WITH (UPDLOCK, HOLDLOCK)
                    WHERE Id = @testId
                    AND TeacherId = @teacherId
                    AND IsPublished = 0
                )
                AND EXISTS (
                    SELECT 1 FROM dbo.Questions
                    WHERE Id = @id AND TestId = @testId
                )
                AND NOT EXISTS (
                    SELECT 1 FROM dbo.Attempts
                    WHERE TestId = @testId
                )
                BEGIN
                    DELETE FROM dbo.Options
                    WHERE QuestionId = @id;

                    DELETE FROM dbo.Questions
                    WHERE Id = @id AND TestId = @testId;

                    SELECT 1;
                END
                ELSE
                BEGIN
                    SELECT 0;
                END";

                    using (SqlCommand command = new SqlCommand(query, connection, transaction))
                    {
                        command.Parameters.Add("@id", SqlDbType.Int).Value = id;
                        command.Parameters.Add("@testId", SqlDbType.Int).Value = testId;
                        command.Parameters.Add("@teacherId", SqlDbType.Int).Value = teacherId;

                        bool result = Convert.ToInt32(command.ExecuteScalar()) == 1;

                        transaction.Commit();

                        return result;
                    }
                }
            }
        }
        public List<QuestionOption> GetOptions(int questionId, int testId, int teacherId)
        {
            List<QuestionOption> options = new List<QuestionOption>();

            using (SqlConnection connection = db.GetConnection())
            {
                connection.Open();

                string query = @"SELECT o.Id, o.QuestionId, o.OptionText, o.IsCorrect
            FROM dbo.Options o
            JOIN dbo.Questions q ON o.QuestionId = q.Id
            JOIN dbo.Tests t ON q.TestId = t.Id
            WHERE o.QuestionId = @questionId
            AND q.TestId = @testId
            AND t.TeacherId = @teacherId
            ORDER BY o.Id";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@questionId", SqlDbType.Int).Value = questionId;
                    command.Parameters.Add("@testId", SqlDbType.Int).Value = testId;
                    command.Parameters.Add("@teacherId", SqlDbType.Int).Value = teacherId;

                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            QuestionOption option = new QuestionOption();

                            option.Id = reader.GetInt32(0);
                            option.QuestionId = reader.GetInt32(1);
                            option.OptionText = reader.GetString(2);
                            option.IsCorrect = reader.GetBoolean(3);

                            options.Add(option);
                        }
                    }
                }
            }

            return options;
        }
        public bool UpdateQuestion(Question question, int teacherId,
    List<QuestionOption> options)
        {
            using (SqlConnection connection = db.GetConnection())
            {
                connection.Open();

                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    string query = @"
                IF EXISTS (
                    SELECT 1 FROM dbo.Tests WITH (UPDLOCK, HOLDLOCK)
                    WHERE Id = @testId AND TeacherId = @teacherId
                    AND IsPublished = 0
                )
                AND NOT EXISTS (
                    SELECT 1 FROM dbo.Attempts WHERE TestId = @testId
                )
                BEGIN
                    UPDATE dbo.Questions
                    SET QuestionText = @text,
                        QuestionType = @type,
                        Points = @points,
                        CorrectAnswer = @answer
                    WHERE Id = @id AND TestId = @testId;

                    IF @@ROWCOUNT = 1
                    BEGIN
                        DELETE FROM dbo.Options
                        WHERE QuestionId = @id;

                        SELECT 1;
                    END
                    ELSE
                        SELECT 0;
                END
                ELSE
                    SELECT 0;";

                    using (SqlCommand command = new SqlCommand(query, connection, transaction))
                    {
                        command.Parameters.Add("@id", SqlDbType.Int).Value = question.Id;
                        command.Parameters.Add("@testId", SqlDbType.Int).Value = question.TestId;
                        command.Parameters.Add("@teacherId", SqlDbType.Int).Value = teacherId;
                        command.Parameters.Add("@text", SqlDbType.NVarChar, 1000).Value = question.QuestionText;
                        command.Parameters.Add("@type", SqlDbType.NVarChar, 20).Value = question.QuestionType;
                        command.Parameters.Add("@points", SqlDbType.Int).Value = question.Points;
                        command.Parameters.Add("@answer", SqlDbType.NVarChar, 500).Value =
                            (object?)question.CorrectAnswer ?? DBNull.Value;

                        if (Convert.ToInt32(command.ExecuteScalar()) != 1)
                        {
                            transaction.Rollback();
                            return false;
                        }
                    }

                    foreach (var option in options)
                    {
                        string optionQuery = @"INSERT INTO dbo.Options
                    (QuestionId, OptionText, IsCorrect)
                    VALUES (@questionId, @text, @correct)";

                        using (SqlCommand command = new SqlCommand(optionQuery, connection, transaction))
                        {
                            command.Parameters.Add("@questionId", SqlDbType.Int).Value = question.Id;
                            command.Parameters.Add("@text", SqlDbType.NVarChar, 500).Value = option.OptionText!;
                            command.Parameters.Add("@correct", SqlDbType.Bit).Value = option.IsCorrect;

                            command.ExecuteNonQuery();
                        }
                    }

                    transaction.Commit();

                    return true;
                }
            }
        }
        public List<Question> GetForStudent(int attemptId, int studentId)
        {
            List<Question> questions = new List<Question>();

            using (SqlConnection connection = db.GetConnection())
            {
                connection.Open();

                string query = @"SELECT q.Id, q.TestId, q.QuestionText,
            q.QuestionType, q.Points, o.Id, o.OptionText
            FROM dbo.Attempts a
            JOIN dbo.Tests t ON a.TestId = t.Id
            JOIN dbo.Questions q ON t.Id = q.TestId
            LEFT JOIN dbo.Options o ON q.Id = o.QuestionId
            WHERE a.Id = @attemptId
            AND a.StudentId = @studentId
            AND a.FinishedAt IS NULL
            AND t.IsPublished = 1
            ORDER BY q.Id, o.Id";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@attemptId", SqlDbType.Int).Value = attemptId;
                    command.Parameters.Add("@studentId", SqlDbType.Int).Value = studentId;

                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            int questionId = reader.GetInt32(0);

                            Question? question = questions.Find(q => q.Id == questionId);

                            if (question == null)
                            {
                                question = new Question();

                                question.Id = questionId;
                                question.TestId = reader.GetInt32(1);
                                question.QuestionText = reader.GetString(2);
                                question.QuestionType = reader.GetString(3);
                                question.Points = reader.GetInt32(4);

                                questions.Add(question);
                            }

                            if (!reader.IsDBNull(5))
                            {
                                QuestionOption option = new QuestionOption();

                                option.Id = reader.GetInt32(5);
                                option.QuestionId = questionId;
                                option.OptionText = reader.GetString(6);

                                question.Options.Add(option);
                            }
                        }
                    }
                }
            }

            return questions;
        }

    }
}