using System;
using System.Data.SQLite;
using System.IO;

namespace TreningApp.Database
{
    public static class DatabaseManager
    {
        private const string DbFileName = "trening.db";
        public static string ConnectionString => $"Data Source={DbFileName};Version=3;";

        public static void InitializeDatabase()
        {
            bool dbExists = File.Exists(DbFileName);

            using (var connection = new SQLiteConnection(ConnectionString))
            {
                connection.Open();

                if (!dbExists)
                {
                    // 1. Tabela Użytkowników
                    string createUsersTable = @"
                        CREATE TABLE IF NOT EXISTS Users (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            Username TEXT NOT NULL UNIQUE,
                            Password TEXT NOT NULL
                        );";

                    // 2. Tabela Ćwiczeń (Rozbudowana o ImageUrl i VideoUrl)
                    string createExercisesTable = @"
                        CREATE TABLE IF NOT EXISTS Exercises (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            Name TEXT NOT NULL,
                            MuscleGroup TEXT NOT NULL,
                            ImageUrl TEXT,
                            VideoUrl TEXT
                        );";

                    // 3. Tabela Planów treningowych
                    string createPlansTable = @"
                        CREATE TABLE IF NOT EXISTS WorkoutPlans (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            UserId INTEGER,
                            PlanName TEXT NOT NULL,
                            FOREIGN KEY(UserId) REFERENCES Users(Id) ON DELETE CASCADE
                        );";

                    // 4. Nowa Tabela: Szczegóły ćwiczeń w planie (Kolejność, Serie, Powtórzenia, Ciężar, Przerwa)
                    string createPlanExercisesTable = @"
                        CREATE TABLE IF NOT EXISTS PlanExercises (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            PlanId INTEGER,
                            ExerciseId INTEGER,
                            OrderIndex INTEGER NOT NULL,
                            Sets INTEGER NOT NULL,
                            Reps INTEGER NOT NULL,
                            Weight REAL NOT NULL,
                            RestTime INTEGER NOT NULL,
                            FOREIGN KEY(PlanId) REFERENCES WorkoutPlans(Id) ON DELETE CASCADE,
                            FOREIGN KEY(ExerciseId) REFERENCES Exercises(Id) ON DELETE CASCADE
                        );";

                    // 5. Tabela ogólnej historii treningów
                    string createHistoryTable = @"
                        CREATE TABLE IF NOT EXISTS WorkoutHistory (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            UserId INTEGER,
                            WorkoutDate TEXT NOT NULL,
                            PlanName TEXT NOT NULL
                        );";

                    // 6. Tabela szczegółów wykonanych ćwiczeń w ramach historii
                    string createHistoryDetailsTable = @"
                        CREATE TABLE IF NOT EXISTS WorkoutHistoryDetails (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            HistoryId INTEGER,
                            ExerciseName TEXT NOT NULL,
                            Sets INTEGER NOT NULL,
                            Reps INTEGER NOT NULL,
                            Weight REAL NOT NULL,
                            FOREIGN KEY(HistoryId) REFERENCES WorkoutHistory(Id) ON DELETE CASCADE
                       );";

                    // 7. Nowa Tabela: Harmonogram zaplanowanych aktywności
                    string createScheduleTable = @"
                        CREATE TABLE IF NOT EXISTS WorkoutSchedule (
                            Id INTEGER PRIMARY KEY AUTOINCREMENT,
                            PlannedDate TEXT NOT NULL,
                            PlannedTime TEXT NOT NULL,
                            PlanId INTEGER,
                            FOREIGN KEY(PlanId) REFERENCES WorkoutPlans(Id) ON DELETE CASCADE
                        );";

                    // Tabela zaplanowanych treningów na Dashboard
                    string createScheduledTable = @"
                          CREATE TABLE IF NOT EXISTS ScheduledWorkouts (
                              Id INTEGER PRIMARY KEY AUTOINCREMENT,
                              PlanName TEXT NOT NULL,
                               WorkoutDate TEXT NOT NULL
                         );";

                    using (var cmd = new SQLiteCommand(createScheduledTable, connection)) { cmd.ExecuteNonQuery(); }

                    using (var command = new SQLiteCommand(connection))
                    {
                        command.CommandText = createUsersTable; command.ExecuteNonQuery();
                        command.CommandText = createExercisesTable; command.ExecuteNonQuery();
                        command.CommandText = createPlansTable; command.ExecuteNonQuery();
                        command.CommandText = createPlanExercisesTable; command.ExecuteNonQuery();
                        command.CommandText = createHistoryTable; command.ExecuteNonQuery();
                        command.CommandText = createHistoryDetailsTable; command.ExecuteNonQuery();
                        command.CommandText = createScheduleTable; command.ExecuteNonQuery();
                    }

                    // Uruchomienie metod wprowadzających dane testowe
                    SeedDefaultExercises(connection);
                    SeedDefaultHistory(connection);
                    SeedDefaultSchedule(connection);
                }
            }
        }

        private static void SeedDefaultExercises(SQLiteConnection connection)
        {
            // Dodajemy od razu przykładowe linki do grafik i wideo instruktarzowych (np. z darmowych serwisów lub YouTube)
            string insertExercises = @"
                INSERT INTO Exercises (Name, MuscleGroup, ImageUrl, VideoUrl) VALUES 
                ('Wyciskanie sztangi', 'Klatka piersiowa', 'https://images.unsplash.com/photo-1571019614242-c5c5dee9f50b?w=200', 'https://www.youtube.com/watch?v=rT7DgCr-3pg'),
                ('Przysiad ze sztangą', 'Nogi', 'https://images.unsplash.com/photo-1574680096145-d05b474e2155?w=200', 'https://www.youtube.com/watch?v=MVMnk0HiTMg'),
                ('Podciąganie na drążku', 'Plecy', 'https://images.unsplash.com/photo-1598971639058-fab3c3109a00?w=200', 'https://www.youtube.com/watch?v=eGo4IYlbE5g'),
                ('Uginanie ramion z hantlami', 'Biceps', 'https://images.unsplash.com/photo-1581009146145-b5ef050c2e1e?w=200', 'https://www.youtube.com/watch?v=ykJmrZ5v0Oo');";

            using (var command = new SQLiteCommand(insertExercises, connection))
            {
                command.ExecuteNonQuery();
            }
        }

        private static void SeedDefaultHistory(SQLiteConnection connection)
        {
            string checkQuery = "SELECT COUNT(1) FROM WorkoutHistory";
            using (var checkCmd = new SQLiteCommand(checkQuery, connection))
            {
                if ((long)checkCmd.ExecuteScalar() == 0)
                {
                    string insertHistory = "INSERT INTO WorkoutHistory (UserId, WorkoutDate, PlanName) VALUES (1, '2026-05-15', 'Trening Siłowy A');";
                    using (var cmd = new SQLiteCommand(insertHistory, connection)) { cmd.ExecuteNonQuery(); }

                    long lastId = connection.LastInsertRowId;

                    string insertDetails = $@"
                        INSERT INTO WorkoutHistoryDetails (HistoryId, ExerciseName, Sets, Reps, Weight) VALUES 
                        ({lastId}, 'Wyciskanie sztangi', 4, 10, 60.0),
                        ({lastId}, 'Przysiad ze sztangą', 3, 12, 80.0);";

                    using (var cmd = new SQLiteCommand(insertDetails, connection)) { cmd.ExecuteNonQuery(); }
                }
            }
        }

        private static void SeedDefaultSchedule(SQLiteConnection connection)
        {
            // Dodajemy jeden przykładowy wpis do harmonogramu aktywności
            string insertSchedule = "INSERT INTO WorkoutSchedule (PlannedDate, PlannedTime, PlanId) VALUES ('2026-05-18', '18:00', 1);";
            try
            {
                // Najpierw upewnijmy się, że istnieje jakikolwiek plan o ID 1
                string insertDummyPlan = "INSERT OR IGNORE INTO WorkoutPlans (Id, UserId, PlanName) VALUES (1, 1, 'Trening Siłowy A');";
                using (var cmd = new SQLiteCommand(insertDummyPlan, connection)) { cmd.ExecuteNonQuery(); }

                using (var cmd = new SQLiteCommand(insertSchedule, connection)) { cmd.ExecuteNonQuery(); }
            }
            catch { }
        }
    }
}