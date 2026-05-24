using System;
using System.Data.SQLite;
using System.Windows;
using TreningApp.Database;

namespace TreningApp
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        // Obsługa logowania
        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string username = TxtUsername.Text.Trim();
            string password = TxtPassword.Password;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                LblError.Text = "Uzupełnij wszystkie pola!"; // Zapobieganie błędom / Status systemu
                return;
            }

            using (var connection = new SQLiteConnection(DatabaseManager.ConnectionString))
            {
                connection.Open();
                string query = "SELECT COUNT(1) FROM Users WHERE Username = @Username AND Password = @Password";

                using (var command = new SQLiteCommand(query, connection))
                {
                    command.Parameters.AddWithValue("@Username", username);
                    command.Parameters.AddWithValue("@Password", password);

                    long count = (long)command.ExecuteScalar();

                    if (count > 0)
                    {
                        // Sukces: Otwieramy główne okno aplikacji
                        MainWindow mainWindow = new MainWindow();
                        mainWindow.Show();
                        this.Close(); // Zamykamy okno logowania
                    }
                    else
                    {
                        LblError.Text = "Niepoprawny login lub hasło.";
                    }
                }
            }
        }

        // Obsługa szybkiej rejestracji
        private void RegisterButton_Click(object sender, RoutedEventArgs e)
        {
            string username = TxtUsername.Text.Trim();
            string password = TxtPassword.Password;

            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                LblError.Text = "Wpisz login i hasło, które chcesz zarejestrować!";
                return;
            }

            try
            {
                using (var connection = new SQLiteConnection(DatabaseManager.ConnectionString))
                {
                    connection.Open();
                    string query = "INSERT INTO Users (Username, Password) VALUES (@Username, @Password)";

                    using (var command = new SQLiteCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@Username", username);
                        command.Parameters.AddWithValue("@Password", password);
                        command.ExecuteNonQuery();
                    }
                }

                MessageBox.Show("Konto utworzone pomyślnie! Możesz się teraz zalogować.", "Rejestracja", MessageBoxButton.OK, MessageBoxImage.Information);
                TxtPassword.Clear();
                LblError.Text = "";
            }
            catch (SQLiteException ex)
            {
                // Jeśli nazwa użytkownika jest już w bazie (mamy UNIQUE w tabeli)
                if (ex.ResultCode == SQLiteErrorCode.Constraint)
                {
                    LblError.Text = "Ta nazwa użytkownika jest już zajęta.";
                }
                else
                {
                    LblError.Text = "Błąd bazy danych: " + ex.Message;
                }
            }
        }
    }
}