using System;
using System.Data.SqlClient;
using System.Windows;

namespace Kursovoy
{
    public partial class LoginWindow : Window
    {
        private const string ConnStr = "Server=stud-mssql.sttec.yar.ru,38325; Database=user150_db; User ID=user150_db; Password=user150;";

        public LoginWindow()
        {
            InitializeComponent();
        }

        private void LoginButton_Click(object sender, RoutedEventArgs e)
        {
            string username = UsernameTextBox.Text.Trim();
            string password = PasswordBox.Password.Trim();

            if (TryAuthenticateUser(username, password, out int userId, out string role))
            {
                if (role == "Admin")
                {
                    var adminWindow = new AdminWindow();
                    adminWindow.Show();
                    this.Close();
                }
                else if (role == "Employee")
                {
                    var employeeWindow = new EmployeeWindow(userId);
                    employeeWindow.Show();
                    this.Close();
                }
                else
                {
                    MessageBox.Show("Неизвестная роль пользователя", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
            else
            {
                ErrorText.Text = "Неверный логин или пароль";
                // MessageBox.Show("Неверный логин или пароль", "Ошибка входа", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private bool TryAuthenticateUser(string username, string password, out int userId, out string role)
        {
            userId = 0;
            role = null;

            try
            {
                using (SqlConnection conn = new SqlConnection(ConnStr))
                {
                    conn.Open();
                    string sql = @"
                        SELECT TOP 1 [UserID], [Role]
                        FROM dbo.G_Users
                        WHERE [Username] = @Username AND [PasswordHash] = @PasswordHash";

                    using (SqlCommand cmd = new SqlCommand(sql, conn))
                    {
                        cmd.Parameters.AddWithValue("@Username", username);
                        cmd.Parameters.AddWithValue("@PasswordHash", password);

                        using (var reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                userId = reader.GetInt32(reader.GetOrdinal("UserID"));
                                role = reader.GetString(reader.GetOrdinal("Role"));
                                return true;
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка подключения к базе данных: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }

            return false;
        }
    }
}