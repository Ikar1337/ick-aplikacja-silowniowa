using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using TreningApp.Database;
using TreningApp.Models;
using System.Globalization;

namespace TreningApp
{
    public partial class MainWindow : Window
    {
        private List<Exercise> allExercises = new List<Exercise>();
        private List<WorkoutPlan> allPlans = new List<WorkoutPlan>();
        private List<WorkoutHistory> allHistory = new List<WorkoutHistory>();
        private DateTime currentCalendarMonth = DateTime.Now;
        private List<CalendarDay> calendarDays = new List<CalendarDay>();

        public MainWindow()
        {
            InitializeComponent();
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            LoadExercisesFromDatabase();
            LoadPlansFromDatabase();
            LoadHistoryFromDatabase();
            UpdateDashboardStats(); // Aktualizacja liczby treningów na ekranie głównym

        }

        #region NAWIGACJA (Zaktualizowane indeksy)
        private void BtnNavDashboard_Click(object sender, RoutedEventArgs e)
        {
            MainTabControl.SelectedIndex = 0;
            SetActiveNavigationColor(BtnNavDashboard);
        }

        private void BtnNavExercises_Click(object sender, RoutedEventArgs e)
        {
            MainTabControl.SelectedIndex = 1;
            SetActiveNavigationColor(BtnNavExercises);
        }

        private void BtnNavPlans_Click(object sender, RoutedEventArgs e)
        {
            MainTabControl.SelectedIndex = 2;
            SetActiveNavigationColor(BtnNavPlans);
        }

        private void BtnNavHistory_Click(object sender, RoutedEventArgs e)
        {
            MainTabControl.SelectedIndex = 3;
            SetActiveNavigationColor(BtnNavHistory);
        }

        private void SetActiveNavigationColor(Button activeBtn)
        {
            // Resetujemy wszystkie przyciski do przezroczystości
            BtnNavDashboard.Background = Brushes.Transparent; BtnNavDashboard.FontWeight = FontWeights.SemiBold;
            BtnNavExercises.Background = Brushes.Transparent; BtnNavExercises.FontWeight = FontWeights.SemiBold;
            BtnNavPlans.Background = Brushes.Transparent; BtnNavPlans.FontWeight = FontWeights.SemiBold;
            BtnNavHistory.Background = Brushes.Transparent; BtnNavHistory.FontWeight = FontWeights.SemiBold;

            // Podświetlamy tylko kliknięty przycisk
            activeBtn.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#5C6BC0"));
            activeBtn.FontWeight = FontWeights.Bold;
        }
        #endregion

        #region LOGIKA: DASHBOARD
        private void UpdateDashboardStats()
        {
            // 1. Aktualizacja łącznej liczby odbytych treningów
            if (TxtStatsCount != null && allHistory != null)
            {
                TxtStatsCount.Text = allHistory.Count.ToString();
            }

            // 2. Wyznaczanie ulubionego planu na podstawie algorytmu grupowania SQL z historii
            try
            {
                using (var connection = new SQLiteConnection(DatabaseManager.ConnectionString))
                {
                    connection.Open();
                    string favoriteQuery = @"
                        SELECT PlanName, COUNT(PlanName) AS Frequency 
                        FROM WorkoutHistory 
                        GROUP BY PlanName 
                        ORDER BY Frequency DESC 
                        LIMIT 1";

                    using (var command = new SQLiteCommand(favoriteQuery, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            string plan = reader["PlanName"].ToString();
                            int count = Convert.ToInt32(reader["Frequency"]);
                            TxtFavoritePlan.Text = $"{plan} ({count}x)";
                        }
                        else
                        {
                            TxtFavoritePlan.Text = "Brak treningów w historii";
                        }
                    }
                }
            }
            catch { TxtFavoritePlan.Text = "Brak danych"; }

            // 3. Ładowanie planów do ComboBoxa na Dashboardzie
            if (CmbDashboardPlans != null)
            {
                CmbDashboardPlans.ItemsSource = null;
                CmbDashboardPlans.ItemsSource = allPlans;
                if (allPlans.Count > 0) CmbDashboardPlans.SelectedIndex = 0;
            }

            // 4. Pobieranie z bazy najbliższego zaplanowanego treningu
            LoadNextScheduledWorkout();
        }

        private void LoadNextScheduledWorkout()
        {
            try
            {
                using (var connection = new SQLiteConnection(DatabaseManager.ConnectionString))
                {
                    connection.Open();
                    // Pobieramy najbliższy trening wpisany do tabeli harmonogramu
                    string query = "SELECT PlanName, WorkoutDate FROM ScheduledWorkouts ORDER BY Id DESC LIMIT 1";

                    using (var command = new SQLiteCommand(query, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            TxtNextWorkoutPlan.Text = reader["PlanName"].ToString();
                            TxtNextWorkoutTime.Text = "Zaplanowano: " + reader["WorkoutDate"].ToString();
                        }
                        else
                        {
                            TxtNextWorkoutPlan.Text = "Brak zaplanowanych sesji";
                            TxtNextWorkoutTime.Text = "Użyj kreatora poniżej, aby zaplanować aktywność.";
                        }
                    }
                }
            }
            catch { /* Cicha obsługa inicjalizacyjna */ }
        }

        // Zdarzenie zapisu nowego treningu w harmonogramie
        private void BtnScheduleWorkout_Click(object sender, RoutedEventArgs e)
        {
            if (CmbDashboardPlans.SelectedValue == null)
            {
                MessageBox.Show("Wybierz plan treningowy, który chcesz zaplanować!", "Ostrzeżenie", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            if (DpkDashboardDate.SelectedDate == null)
            {
                MessageBox.Show("Wybierz dzień z kalendarza!", "Ostrzeżenie", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string selectedPlanName = CmbDashboardPlans.SelectedValue.ToString();
            string datePart = DpkDashboardDate.SelectedDate.Value.ToString("dd.MM.yyyy");
            string timePart = TxtDashboardTime.Text.Trim();

            if (string.IsNullOrEmpty(timePart)) timePart = "18:00";
            string fullDateTimeString = $"{datePart}, o godzinie {timePart}";

            try
            {
                using (var connection = new SQLiteConnection(DatabaseManager.ConnectionString))
                {
                    connection.Open();
                    string query = "INSERT INTO ScheduledWorkouts (PlanName, WorkoutDate) VALUES (@PlanName, @WorkoutDate)";
                    using (var command = new SQLiteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@PlanName", selectedPlanName);
                        command.Parameters.AddWithValue("@WorkoutDate", fullDateTimeString);
                        command.ExecuteNonQuery();
                    }
                }

                // Odświeżamy widok statusu (Heurystyka)
                LoadNextScheduledWorkout();
                MessageBox.Show($"Trening '{selectedPlanName}' pomyślnie dopisany do Twojego harmonogramu!", "Zapisano", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Błąd zapisu harmonogramu: " + ex.Message);
            }
        }
        #endregion
        #region LOGIKA: BAZA ĆWICZEŃ
        private void LoadExercisesFromDatabase()
        {
            // KLUCZOWE ZABEZPIECZENIE: Jeśli tabela nie została jeszcze zbudowana w XAML, przerywamy!
            if (DgdExercises == null) return;

            allExercises.Clear();
            try
            {
                using (var connection = new SQLiteConnection(DatabaseManager.ConnectionString))
                {
                    connection.Open();
                    string query = "SELECT Id, Name, MuscleGroup FROM Exercises";
                    using (var command = new SQLiteCommand(query, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            allExercises.Add(new Exercise
                            {
                                Id = Convert.ToInt32(reader["Id"]),
                                Name = reader["Name"].ToString(),
                                MuscleGroup = reader["MuscleGroup"].ToString()
                            });
                        }
                    }
                }
                DgdExercises.ItemsSource = null;
                DgdExercises.ItemsSource = allExercises;
            }
            catch (Exception ex) { MessageBox.Show("Błąd ładowania ćwiczeń: " + ex.Message); }
        }

        private void FilterInputs_Changed(object sender, EventArgs e)
        {
            // DODANO ZABEZPIECZENIE: Jeśli tabela DgdExercises to jeszcze null, natychmiast przerywamy!
            if (TxtSearch == null || CmbMuscleFilter == null || DgdExercises == null) return;

            string searchPhrase = TxtSearch.Text.ToLower().Trim();
            string selectedMuscle = (CmbMuscleFilter.SelectedItem as ComboBoxItem)?.Content.ToString();

            List<Exercise> filteredList = new List<Exercise>();
            foreach (var exercise in allExercises)
            {
                bool matchesSearch = exercise.Name.ToLower().Contains(searchPhrase);
                bool matchesMuscle = selectedMuscle == "Wszystkie" || exercise.MuscleGroup == selectedMuscle;
                if (matchesSearch && matchesMuscle) filteredList.Add(exercise);
            }
            DgdExercises.ItemsSource = null;
            DgdExercises.ItemsSource = filteredList;
        }
        #endregion

        #region LOGIKA: PLANY TRENINGOWE
        #region LOGIKA: PLANY TRENINGOWE
        private void LoadPlansFromDatabase()
        {
            if (DgdWorkoutPlans == null) return;

            allPlans.Clear();
            try
            {
                using (var connection = new SQLiteConnection(DatabaseManager.ConnectionString))
                {
                    connection.Open();
                    string query = "SELECT Id, UserId, PlanName FROM WorkoutPlans";
                    using (var command = new SQLiteCommand(query, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            allPlans.Add(new WorkoutPlan { Id = Convert.ToInt32(reader["Id"]), UserId = Convert.ToInt32(reader["UserId"]), PlanName = reader["PlanName"].ToString() });
                        }
                    }
                }
                DgdWorkoutPlans.ItemsSource = null;
                DgdWorkoutPlans.ItemsSource = allPlans;
            }
            catch (Exception ex) { MessageBox.Show("Błąd ładowania planów: " + ex.Message); }
        }

        // 1. Dodawanie samego nagłówka planu (np. "Trening Siłowy A")
        private void BtnAddPlan_Click(object sender, RoutedEventArgs e)
        {
            string planName = TxtNewPlanName.Text.Trim();
            if (string.IsNullOrEmpty(planName)) { MessageBox.Show("Wprowadź nazwę planu!", "Ostrzeżenie", MessageBoxButton.OK, MessageBoxImage.Warning); return; }
            try
            {
                using (var connection = new SQLiteConnection(DatabaseManager.ConnectionString))
                {
                    connection.Open();
                    string query = "INSERT INTO WorkoutPlans (UserId, PlanName) VALUES (1, @PlanName)";
                    using (var command = new SQLiteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@PlanName", planName);
                        command.ExecuteNonQuery();
                    }
                }
                TxtNewPlanName.Clear();
                LoadPlansFromDatabase();
                UpdateDashboardStats();
                MessageBox.Show("Nagłówek planu został dodany! Teraz wybierz go z listy pod spodem, aby przypisać ćwiczenia.", "Sukces", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex) { MessageBox.Show("Błąd: " + ex.Message); }
        }

        // 2. Zdarzenie zmiany wybranego planu z listy
        private void DgdWorkoutPlans_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (DgdWorkoutPlans.SelectedItem is WorkoutPlan selectedPlan)
            {
                // Przełączamy widoczność paneli (UX)
                TxtPlanPlaceholder.Visibility = Visibility.Collapsed;
                GridPlanEditor.Visibility = Visibility.Visible;

                TxtSelectedPlanTitle.Text = $"Edycja struktury planu: {selectedPlan.PlanName}";

                // Ładujemy dane powiązane
                PopulateExercisesComboBox();
                LoadPlanDetailsFromDatabase(selectedPlan.Id);
            }
        }

        // 3. Ładowanie ćwiczeń z bazy do ComboBoxa w kreatorze
        private void PopulateExercisesComboBox()
        {
            if (CmbExercisesList == null) return;
            CmbExercisesList.ItemsSource = null;
            CmbExercisesList.ItemsSource = allExercises; // Korzystamy z załadowanej już listy ćwiczeń
            if (allExercises.Count > 0) CmbExercisesList.SelectedIndex = 0;
        }

        // 4. Pobieranie struktury ćwiczeń dla wybranego planu z bazy za pomocą JOIN
        private void LoadPlanDetailsFromDatabase(int planId)
        {
            var planDetails = new List<PlanExerciseDetail>();
            try
            {
                using (var connection = new SQLiteConnection(DatabaseManager.ConnectionString))
                {
                    connection.Open();
                    string query = @"
                        SELECT pe.Id, pe.PlanId, pe.ExerciseId, e.Name AS ExerciseName, pe.OrderIndex, pe.Sets, pe.Reps, pe.Weight, pe.RestTime
                        FROM PlanExercises pe
                        JOIN Exercises e ON pe.ExerciseId = e.Id
                        WHERE pe.PlanId = @PlanId
                        ORDER BY pe.OrderIndex ASC";

                    using (var command = new SQLiteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@PlanId", planId);
                        using (var reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                planDetails.Add(new PlanExerciseDetail
                                {
                                    Id = Convert.ToInt32(reader["Id"]),
                                    PlanId = Convert.ToInt32(reader["PlanId"]),
                                    ExerciseId = Convert.ToInt32(reader["ExerciseId"]),
                                    ExerciseName = reader["ExerciseName"].ToString(),
                                    OrderIndex = Convert.ToInt32(reader["OrderIndex"]),
                                    Sets = Convert.ToInt32(reader["Sets"]),
                                    Reps = Convert.ToInt32(reader["Reps"]),
                                    Weight = Convert.ToDouble(reader["Weight"]),
                                    RestTime = Convert.ToInt32(reader["RestTime"])
                                });
                            }
                        }
                    }
                }
                DgdPlanDetails.ItemsSource = null;
                DgdPlanDetails.ItemsSource = planDetails;
            }
            catch (Exception ex) { MessageBox.Show("Błąd ładowania struktury planu: " + ex.Message); }
        }

        // 5. Przypisywanie nowego ćwiczenia z parametrami do wybranego planu
        private void BtnAddExerciseToPlan_Click(object sender, RoutedEventArgs e)
        {
            if (!(DgdWorkoutPlans.SelectedItem is WorkoutPlan selectedPlan)) return;
            if (CmbExercisesList.SelectedValue == null) { MessageBox.Show("Wybierz ćwiczenie z listy!"); return; }

            // Walidacja danych (Heurystyka: Zapobieganie błędom)
            if (!int.TryParse(TxtPlanSets.Text, out int sets) || sets <= 0 ||
                !int.TryParse(TxtPlanReps.Text, out int reps) || reps <= 0 ||
                !double.TryParse(TxtPlanWeight.Text, out double weight) || weight < 0 ||
                !int.TryParse(TxtPlanRest.Text, out int rest) || rest < 0)
            {
                MessageBox.Show("Wprowadź poprawne, dodatnie wartości liczbowe w polach parametrów!", "Błąd walidacji", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            int exerciseId = Convert.ToInt32(CmbExercisesList.SelectedValue);

            try
            {
                using (var connection = new SQLiteConnection(DatabaseManager.ConnectionString))
                {
                    connection.Open();

                    // Automatyczne wyliczanie kolejnego numeru OrderIndex dla tego planu
                    string countQuery = "SELECT COUNT(1) FROM PlanExercises WHERE PlanId = @PlanId";
                    int nextOrderIndex = 1;
                    using (var countCmd = new SQLiteCommand(countQuery, connection))
                    {
                        countCmd.Parameters.AddWithValue("@PlanId", selectedPlan.Id);
                        nextOrderIndex = Convert.ToInt32(countCmd.ExecuteScalar()) + 1;
                    }

                    // Zapis relacji do bazy danych
                    string insertQuery = @"
                        INSERT INTO PlanExercises (PlanId, ExerciseId, OrderIndex, Sets, Reps, Weight, RestTime) 
                        VALUES (@PlanId, @ExerciseId, @OrderIndex, @Sets, @Reps, @Weight, @RestTime)";

                    using (var command = new SQLiteCommand(insertQuery, connection))
                    {
                        command.Parameters.AddWithValue("@PlanId", selectedPlan.Id);
                        command.Parameters.AddWithValue("@ExerciseId", exerciseId);
                        command.Parameters.AddWithValue("@OrderIndex", nextOrderIndex);
                        command.Parameters.AddWithValue("@Sets", sets);
                        command.Parameters.AddWithValue("@Reps", reps);
                        command.Parameters.AddWithValue("@Weight", weight);
                        command.Parameters.AddWithValue("@RestTime", rest);
                        command.ExecuteNonQuery();
                    }
                }

                // Odświeżenie tabeli przypisanych ćwiczeń
                LoadPlanDetailsFromDatabase(selectedPlan.Id);
            }
            catch (Exception ex) { MessageBox.Show("Błąd zapisu ćwiczenia do planu: " + ex.Message); }
        }
        #endregion

        
        #endregion

        #region LOGIKA: HISTORIA
        private void LoadHistoryFromDatabase()
        {
            // KLUCZOWE ZABEZPIECZENIE: Jeśli tabela historii nie istnieje w pamięci, przerywamy!
            if (DgdHistory == null) return;

            allHistory.Clear();
            try
            {
                using (var connection = new SQLiteConnection(DatabaseManager.ConnectionString))
                {
                    connection.Open();
                    string query = "SELECT Id, WorkoutDate, PlanName FROM WorkoutHistory ORDER BY WorkoutDate DESC";
                    using (var command = new SQLiteCommand(query, connection))
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            allHistory.Add(new WorkoutHistory { Id = Convert.ToInt32(reader["Id"]), WorkoutDate = reader["WorkoutDate"].ToString(), PlanName = reader["PlanName"].ToString() });
                        }
                    }
                }
                DgdHistory.ItemsSource = null;
                DgdHistory.ItemsSource = allHistory;
            }
            catch (Exception ex) { MessageBox.Show("Błąd historii: " + ex.Message); }
        }

        private void DgdHistory_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // KLUCZOWE ZABEZPIECZENIE: Jeśli interfejs nie jest jeszcze w pełni załadowany, przerywamy!
            if (DgdHistoryDetails == null || TxtSelectedWorkoutTitle == null) return;

            if (DgdHistory.SelectedItem is WorkoutHistory selectedWorkout)
            {
                List<WorkoutHistoryDetail> details = new List<WorkoutHistoryDetail>();
                try
                {
                    using (var connection = new SQLiteConnection(DatabaseManager.ConnectionString))
                    {
                        connection.Open();
                        string query = "SELECT ExerciseName, Sets, Reps, Weight FROM WorkoutHistoryDetails WHERE HistoryId = @HistoryId";
                        using (var command = new SQLiteCommand(query, connection))
                        {
                            command.Parameters.AddWithValue("@HistoryId", selectedWorkout.Id);
                            using (var reader = command.ExecuteReader())
                            {
                                while (reader.Read())
                                {
                                    details.Add(new WorkoutHistoryDetail
                                    {
                                        ExerciseName = reader["ExerciseName"].ToString(),
                                        Sets = Convert.ToInt32(reader["Sets"]),
                                        Reps = Convert.ToInt32(reader["Reps"]),
                                        Weight = Convert.ToDouble(reader["Weight"])
                                    });
                                }
                            }
                        }
                    }
                    TxtSelectedWorkoutTitle.Text = $"Szczegóły z dnia {selectedWorkout.WorkoutDate} ({selectedWorkout.PlanName}):";
                    DgdHistoryDetails.Visibility = Visibility.Visible;
                    DgdHistoryDetails.ItemsSource = null;
                    DgdHistoryDetails.ItemsSource = details;
                }
                catch (Exception ex) { MessageBox.Show("Błąd szczegółów: " + ex.Message); }
            }
        }
        #endregion

        private void TutorialButton_Click(object sender, RoutedEventArgs e)
        {
            string guide = "System zarządzania treningiem – Samouczek:\n\n" +
                           "1. Dashboard: Szybki rzut oka na Twoją aktywność, kalendarz i podstawowe statystyki z bazy danych.\n" +
                           "2. Baza Ćwiczeń: Przeszukuj i filtruj ćwiczenia sportowe według partii.\n" +
                           "3. Plany: Twórz i zapisuj autorskie konfiguracje.\n" +
                           "4. Historia: Przeglądaj swoje dawne postępy sportowe.";
            MessageBox.Show(guide, "Instrukcja Obsługi", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        private void DgdExercises_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
        {
            // Sprawdzamy czy użytkownik kliknął na poprawny wiersz z ćwiczeniem
            if (DgdExercises.SelectedItem is Exercise selectedExercise)
            {
                // Tworzymy okno szczegółów, przekazując mu zaznaczone ćwiczenie
                ExerciseDetailsWindow detailsWindow = new ExerciseDetailsWindow(selectedExercise);
                detailsWindow.Owner = this; // Okno otworzy się wyśrodkowane względem MainWindow
                detailsWindow.ShowDialog(); // Otwarcie w trybie modalnym (blokuje okno pod spodem dla spójności)
            }
        }

        private void MainTabControl_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }
    }
}