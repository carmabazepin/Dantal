using Microsoft.Data.SqlClient;
using System.Data;
using Dantal.Models;

namespace Dantal.Data
{
    public class AttemptRepository
    {
        private Database db;

        public AttemptRepository(Database database)
        {
            db = database;
        }

        public int? StartAttempt(int testId, int studentId)
        {
            using (SqlConnection connection = db.GetConnection())
            {
                connection.Open();

                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    string query = @"
                        DECLARE @attemptId INT;
                        DECLARE @timeLimit INT;
                        DECLARE @maxScore INT;
                        DECLARE @startedAt DATETIME2;

                        SELECT @timeLimit = TimeLimit
                        FROM dbo.Tests WITH (UPDLOCK, HOLDLOCK)
                        WHERE Id = @testId AND IsPublished = 1;

                        IF @timeLimit IS NOT NULL
                        BEGIN
                            SELECT TOP 1 @attemptId = Id
                            FROM dbo.Attempts
                            WHERE StudentId = @studentId
                            AND TestId = @testId
                            AND FinishedAt IS NULL
                            ORDER BY Id DESC;

                            IF @attemptId IS NULL
                            BEGIN
                                SELECT @maxScore = SUM(Points)
                                FROM dbo.Questions
                                WHERE TestId = @testId;

                                IF @maxScore > 0
                                BEGIN
                                    SET @startedAt = SYSUTCDATETIME();

                                    INSERT INTO dbo.Attempts
                                    (StudentId, TestId, StartedAt,
                                    DeadlineAt, MaxScore)
                                    VALUES
                                    (@studentId, @testId, @startedAt,
                                    DATEADD(MINUTE, @timeLimit, @startedAt),
                                    @maxScore);

                                    SET @attemptId = SCOPE_IDENTITY();
                                END
                            END
                        END

                        SELECT @attemptId;";

                    using (SqlCommand command = new SqlCommand(query, connection, transaction))
                    {
                        command.Parameters.Add("@testId", SqlDbType.Int).Value = testId;
                        command.Parameters.Add("@studentId", SqlDbType.Int).Value = studentId;

                        object? result = command.ExecuteScalar();

                        transaction.Commit();

                        if (result == null || result == DBNull.Value)
                        {
                            return null;
                        }

                        return Convert.ToInt32(result);
                    }
                }
            }
        }

        public Attempt? GetById(int id, int studentId)
        {
            using (SqlConnection connection = db.GetConnection())
            {
                connection.Open();

                string query = @"SELECT a.Id, a.StudentId, a.TestId,
                    a.StartedAt, a.DeadlineAt, a.FinishedAt,
                    a.Score, a.MaxScore, t.Title
                    FROM dbo.Attempts a
                    JOIN dbo.Tests t ON a.TestId = t.Id
                    WHERE a.Id = @id AND a.StudentId = @studentId";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@id", SqlDbType.Int).Value = id;
                    command.Parameters.Add("@studentId", SqlDbType.Int).Value = studentId;

                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            Attempt attempt = new Attempt();

                            attempt.Id = reader.GetInt32(0);
                            attempt.StudentId = reader.GetInt32(1);
                            attempt.TestId = reader.GetInt32(2);
                            attempt.StartedAt = reader.GetDateTime(3);
                            attempt.DeadlineAt = reader.GetDateTime(4);
                            attempt.FinishedAt = reader.IsDBNull(5)
                                ? null : reader.GetDateTime(5);
                            attempt.Score = reader.IsDBNull(6)
                                ? null : reader.GetInt32(6);
                            attempt.MaxScore = reader.GetInt32(7);
                            attempt.TestTitle = reader.GetString(8);

                            return attempt;
                        }
                    }
                }
            }

            return null;
        }
        public bool FinishAttempt(int id, int studentId,
    Dictionary<int, List<int>> selectedOptions,
    Dictionary<int, string> answerTexts)
        {
            using (SqlConnection connection = db.GetConnection())
            {
                connection.Open();

                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    int testId;
                    DateTime deadline;
                    bool finished;

                    string attemptQuery = @"SELECT TestId, DeadlineAt, FinishedAt
                FROM dbo.Attempts WITH (UPDLOCK, HOLDLOCK)
                WHERE Id = @id AND StudentId = @studentId";

                    using (SqlCommand command = new SqlCommand(attemptQuery, connection, transaction))
                    {
                        command.Parameters.Add("@id", SqlDbType.Int).Value = id;
                        command.Parameters.Add("@studentId", SqlDbType.Int).Value = studentId;

                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            if (!reader.Read())
                            {
                                return false;
                            }

                            testId = reader.GetInt32(0);
                            deadline = reader.GetDateTime(1);
                            finished = !reader.IsDBNull(2);
                        }
                    }

                    if (finished)
                    {
                        transaction.Commit();
                        return true;
                    }

                    DateTime now = DateTime.UtcNow;
                    bool expired = now >= deadline.AddSeconds(5);

                    List<Question> questions = new List<Question>();

                    string questionQuery = @"SELECT q.Id, q.QuestionType,
                q.Points, q.CorrectAnswer, o.Id, o.IsCorrect
                FROM dbo.Questions q
                LEFT JOIN dbo.Options o ON q.Id = o.QuestionId
                WHERE q.TestId = @testId
                ORDER BY q.Id, o.Id";

                    using (SqlCommand command = new SqlCommand(questionQuery, connection, transaction))
                    {
                        command.Parameters.Add("@testId", SqlDbType.Int).Value = testId;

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
                                    question.QuestionType = reader.GetString(1);
                                    question.Points = reader.GetInt32(2);
                                    question.CorrectAnswer = reader.IsDBNull(3)
                                        ? null : reader.GetString(3);

                                    questions.Add(question);
                                }

                                if (!reader.IsDBNull(4))
                                {
                                    QuestionOption option = new QuestionOption();

                                    option.Id = reader.GetInt32(4);
                                    option.IsCorrect = reader.GetBoolean(5);

                                    question.Options.Add(option);
                                }
                            }
                        }
                    }

                    int score = 0;

                    foreach (var question in questions)
                    {
                        int earnedPoints = 0;
                        string? answerText = null;
                        string? selectedIds = null;

                        if (!expired)
                        {
                            switch (question.QuestionType)
                            {
                                case "single":
                                case "multiple":

                                    if (selectedOptions.TryGetValue(question.Id, out var selected))
                                    {
                                        var correct = question.Options
                                            .Where(o => o.IsCorrect)
                                            .Select(o => o.Id)
                                            .ToHashSet();

                                        var chosen = selected.ToHashSet();

                                        if (correct.Count > 0 && chosen.SetEquals(correct))
                                        {
                                            earnedPoints = question.Points;
                                        }

                                        selectedIds = string.Join(",", chosen.Where(
                                            optionId => question.Options.Any(o => o.Id == optionId)));
                                    }

                                    break;

                                case "open":

                                    if (answerTexts.TryGetValue(question.Id, out var text))
                                    {
                                        answerText = text.Trim();

                                        if (answerText.Length > 500)
                                        {
                                            return false;
                                        }

                                        if (!string.IsNullOrWhiteSpace(answerText) &&
                                            string.Equals(answerText,
                                                question.CorrectAnswer?.Trim(),
                                                StringComparison.OrdinalIgnoreCase))
                                        {
                                            earnedPoints = question.Points;
                                        }
                                    }

                                    break;
                            }
                        }

                        score += earnedPoints;

                        string answerQuery = @"INSERT INTO dbo.Answers
                    (AttemptId, QuestionId, SelectedOptionIds,
                    AnswerText, EarnedPoints)
                    VALUES
                    (@attemptId, @questionId, @selectedIds,
                    @answerText, @earnedPoints)";

                        using (SqlCommand command = new SqlCommand(answerQuery, connection, transaction))
                        {
                            command.Parameters.Add("@attemptId", SqlDbType.Int).Value = id;
                            command.Parameters.Add("@questionId", SqlDbType.Int).Value = question.Id;
                            command.Parameters.Add("@selectedIds", SqlDbType.NVarChar, -1).Value =
                                (object?)selectedIds ?? DBNull.Value;
                            command.Parameters.Add("@answerText", SqlDbType.NVarChar, 500).Value =
                                (object?)answerText ?? DBNull.Value;
                            command.Parameters.Add("@earnedPoints", SqlDbType.Int).Value = earnedPoints;

                            command.ExecuteNonQuery();
                        }
                    }

                    string updateQuery = @"UPDATE dbo.Attempts
                SET Score = @score, FinishedAt = @finishedAt
                WHERE Id = @id AND StudentId = @studentId";

                    using (SqlCommand command = new SqlCommand(updateQuery, connection, transaction))
                    {
                        command.Parameters.Add("@score", SqlDbType.Int).Value = score;
                        command.Parameters.Add("@finishedAt", SqlDbType.DateTime2).Value = now;
                        command.Parameters.Add("@id", SqlDbType.Int).Value = id;
                        command.Parameters.Add("@studentId", SqlDbType.Int).Value = studentId;

                        command.ExecuteNonQuery();
                    }

                    transaction.Commit();

                    return true;
                }
            }
        }
        public List<Attempt> GetHistory(int studentId)
        {
            List<Attempt> attempts = new List<Attempt>();

            using (SqlConnection connection = db.GetConnection())
            {
                connection.Open();

                string query = @"SELECT a.Id, a.StudentId, a.TestId,
            a.StartedAt, a.DeadlineAt, a.FinishedAt,
            a.Score, a.MaxScore, t.Title
            FROM dbo.Attempts a
            JOIN dbo.Tests t ON a.TestId = t.Id
            WHERE a.StudentId = @studentId
            AND a.FinishedAt IS NOT NULL
            ORDER BY a.FinishedAt DESC";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@studentId", SqlDbType.Int).Value = studentId;

                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            Attempt attempt = new Attempt();

                            attempt.Id = reader.GetInt32(0);
                            attempt.StudentId = reader.GetInt32(1);
                            attempt.TestId = reader.GetInt32(2);
                            attempt.StartedAt = reader.GetDateTime(3);
                            attempt.DeadlineAt = reader.GetDateTime(4);
                            attempt.FinishedAt = reader.GetDateTime(5);
                            attempt.Score = reader.IsDBNull(6)
                                ? null : reader.GetInt32(6);
                            attempt.MaxScore = reader.GetInt32(7);
                            attempt.TestTitle = reader.GetString(8);

                            attempts.Add(attempt);
                        }
                    }
                }
            }

            return attempts;
        }
        public List<Attempt> GetTeacherResults(int testId, int teacherId)
        {
            List<Attempt> attempts = new List<Attempt>();

            using (SqlConnection connection = db.GetConnection())
            {
                connection.Open();

                string query = @"SELECT a.Id, a.StudentId, a.TestId,
            a.StartedAt, a.DeadlineAt, a.FinishedAt,
            a.Score, a.MaxScore, t.Title, u.FullName
            FROM dbo.Attempts a
            JOIN dbo.Tests t ON a.TestId = t.Id
            JOIN dbo.Users u ON a.StudentId = u.Id
            WHERE a.TestId = @testId
            AND t.TeacherId = @teacherId
            AND a.FinishedAt IS NOT NULL
            ORDER BY a.FinishedAt DESC";

                using (SqlCommand command = new SqlCommand(query, connection))
                {
                    command.Parameters.Add("@testId", SqlDbType.Int).Value = testId;
                    command.Parameters.Add("@teacherId", SqlDbType.Int).Value = teacherId;

                    using (SqlDataReader reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            Attempt attempt = new Attempt();

                            attempt.Id = reader.GetInt32(0);
                            attempt.StudentId = reader.GetInt32(1);
                            attempt.TestId = reader.GetInt32(2);
                            attempt.StartedAt = reader.GetDateTime(3);
                            attempt.DeadlineAt = reader.GetDateTime(4);
                            attempt.FinishedAt = reader.GetDateTime(5);
                            attempt.Score = reader.IsDBNull(6)
                                ? null : reader.GetInt32(6);
                            attempt.MaxScore = reader.GetInt32(7);
                            attempt.TestTitle = reader.GetString(8);
                            attempt.StudentName = reader.GetString(9);

                            attempts.Add(attempt);
                        }
                    }
                }
            }

            return attempts;
        }
    }
}