using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Windows;
using TreningApp.Database;
using TreningApp.Models;

namespace TreningApp
{
    public partial class ExerciseDetailsWindow : Window
    {
        private Exercise currentExercise;

        // Konstruktor przyjmujący wybrane ćwiczenie z bazy
        public ExerciseDetailsWindow(Exercise exercise)
        {
            InitializeComponent();
            currentExercise = exercise;
            TxtExerciseName.Text = currentExercise.Name;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            LoadVideo();
            LoadSpecificExerciseHistory();
        }

        private void LoadVideo()
        {
            try
            {
                if (!string.IsNullOrEmpty(currentExercise.VideoUrl))
                {
                    // Konwersja standardowego linku YouTube do formatu embed (wymagane przez WebBrowser)
                    string embedUrl = currentExercise.VideoUrl;
                    if (embedUrl.Contains("watch?v="))
                    {
                        embedUrl = embedUrl.Replace("watch?v=", "embed/");
                    }

                    // Prosty HTML ładujący odtwarzacz YouTube na pełny ekran kontrolki
                    string html = $"<html><head><meta http-equiv='X-UA-Compatible' content='IE=Edge'/></head>" +
                                  $"<body style='margin:0;padding:0;background:black;'>" +
                                  $"<iframe width='100%' height='100%' src='{embedUrl}' frameborder='0' allowfullscreen></iframe>" +
                                  $"</body></html>";

                    WbrVideo.NavigateToString(html);
                }
            }
            catch { /* Ignoruj błędy ładowania komponentu przeglądarki */ }
        }

        private void LoadSpecificExerciseHistory()
        {
            var historyRows = new List<SpecificHistoryRow>();

            try
            {
                using (var connection = new SQLiteConnection(DatabaseManager.ConnectionString))
                {
                    connection.Open();
                    // Pobieramy dane łącząc nagłówek historii z detalami wykonanego ćwiczenia
                    string query = @"
                        SELECT h.WorkoutDate, h.PlanName, d.Sets, d.Reps, d.Weight 
                        FROM WorkoutHistoryDetails d
                        JOIN WorkoutHistory h ON d.HistoryId = h.Id
                        WHERE d.ExerciseName = @ExerciseName
                        ORDER BY h.WorkoutDate DESC";

                    using (var command = new SQLiteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@ExerciseName", currentExercise.Name);
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                historyRows.Add(new SpecificHistoryRow
                                {
                                    WorkoutDate = reader["WorkoutDate"].ToString(),
                                    PlanName = reader["PlanName"].ToString(),
                                    Sets = Convert.ToInt32(reader["Sets"]),
                                    Reps = Convert.ToInt32(reader["Reps"]),
                                    Weight = Convert.ToDouble(reader["Weight"])
                                });
                            }
                        }
                    }
                }

                DgdExerciseHistory.ItemsSource = historyRows;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Błąd pobierania historii ćwiczenia: " + ex.Message);
            }
        }

        // Pomocnicza klasa strukturalna dla tabeli historii szczegółowej
        private class SpecificHistoryRow
        {
            public string WorkoutDate { get; set; }
            public string PlanName { get; set; }
            public int Sets { get; set; }
            public int Reps { get; set; }
            public double Weight { get; set; }
        }
    }
}