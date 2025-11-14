using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;

namespace Kursovoy
{
    public partial class EmployeeWindow : Window
    {
        private const string ConnStr = "Server=stud-mssql.sttec.yar.ru,38325; Database=user150_db; User ID=user150_db; Password=user150;";
        private readonly int currentUserID;

        public EmployeeWindow(int userID)
        {
            InitializeComponent();
            currentUserID = userID;

            // Профиль
            LoadEmployeeProfile();

            // Данные
            LoadBookings();
            LoadRooms();
            LoadPayments();
            LoadCleaningStatus();
        }

        private void LoadEmployeeProfile()
        {
            const string sql = @"
                SELECT [Username], [PasswordHash], [Role], [Stag], [Reiting]
                FROM dbo.G_Users
                WHERE [UserID] = @UserID";

            try
            {
                using (var conn = new SqlConnection(ConnStr))
                using (var cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@UserID", currentUserID);
                    conn.Open();

                    using (var reader = cmd.ExecuteReader(CommandBehavior.SingleRow))
                    {
                        if (reader.Read())
                        {
                            string username = reader["Username"] as string ?? "";
                            string role = reader["Role"] as string ?? "";
                            string password = reader["PasswordHash"] as string ?? "";

                            int stag = reader["Stag"] != DBNull.Value ? Convert.ToInt32(reader["Stag"]) : 0;
                            double reiting = reader["Reiting"] != DBNull.Value ? Convert.ToDouble(reader["Reiting"]) : 0.0;

                            TxtProfileUsername.Text = username;
                            TxtProfileRole.Text = role;
                            TxtProfilePassword.Text = password; // показываем как есть

                            TxtProfileExperience.Text = $"{stag} {PluralizeYears(stag)}";
                            TxtProfileRating.Text = $"{reiting:0.0} / 5";
                            TxtProfileRatingStars.Text = BuildStars(reiting);

                            TxtAvatarLetter.Text = !string.IsNullOrWhiteSpace(username)
                                ? username.Substring(0, 1).ToUpper()
                                : "U";

                            this.Title = $"Личный кабинет — {username}";
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки профиля: " + ex.Message);
            }
        }

        private void LoadBookings()
        {
            string sql = @"
                SELECT b.BookingID, r.RoomNumber, b.GuestName, b.CheckInDate, b.CheckOutDate, b.BookingDate
                FROM dbo.G_Bookings b
                JOIN dbo.G_Rooms r ON b.RoomID = r.RoomID
                WHERE b.UserID = @UserID";

            BookingsDataGrid.ItemsSource = LoadDataTable(sql, "@UserID", currentUserID).DefaultView;
        }

        private void LoadRooms()
        {
            string sql = @"
                SELECT r.RoomNumber, t.TypeName, t.Description, t.PricePerNight
                FROM dbo.G_Rooms r
                JOIN dbo.G_RoomTypes t ON r.RoomTypeID = t.RoomTypeID";

            RoomsDataGrid.ItemsSource = LoadDataTable(sql).DefaultView;
        }

        private void LoadPayments()
        {
            //  столбец p.Status
            string sql = @"
                SELECT p.PaymentID, p.BookingID, p.PaymentDate, p.Amount, p.PaymentMethod, p.Status
                FROM dbo.G_Payments p
                JOIN dbo.G_Bookings b ON p.BookingID = b.BookingID
                WHERE b.UserID = @UserID";

            PaymentsDataGrid.ItemsSource = LoadDataTable(sql, "@UserID", currentUserID).DefaultView;
        }

        private void LoadCleaningStatus()
        {
            //  таблица dbo.G_RoomCleaningStatus
            string sql = @"
                SELECT RoomID, RoomNumber, CleaningDone, LinenClean
                FROM dbo.G_RoomCleaningStatus
                WHERE RoomID IN (SELECT RoomID FROM dbo.G_Rooms)";

            CleaningStatusDataGrid.ItemsSource = LoadDataTable(sql).DefaultView;
        }

        private DataTable LoadDataTable(string sql, string paramName = null, object paramValue = null)
        {
            var dt = new DataTable();

            try
            {
                using (var conn = new SqlConnection(ConnStr))
                using (var cmd = new SqlCommand(sql, conn))
                {
                    if (paramName != null)
                        cmd.Parameters.AddWithValue(paramName, paramValue);

                    conn.Open();
                    using (var adapter = new SqlDataAdapter(cmd))
                    {
                        adapter.Fill(dt);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки данных: " + ex.Message);
            }

            return dt;
        }

        private void CleaningStatusDataGrid_CellEditEnding(object sender, System.Windows.Controls.DataGridCellEditEndingEventArgs e)
        {
            if (e.EditAction == System.Windows.Controls.DataGridEditAction.Commit)
            {
                var row = (DataRowView)e.Row.Item;
                int roomID = Convert.ToInt32(row["RoomID"]);
                bool cleaningDone = (bool)row["CleaningDone"];
                bool linenClean = (bool)row["LinenClean"];

                string updateSql = @"
                    UPDATE dbo.G_RoomCleaningStatus
                    SET CleaningDone = @CleaningDone, LinenClean = @LinenClean
                    WHERE RoomID = @RoomID";

                try
                {
                    using (SqlConnection conn = new SqlConnection(ConnStr))
                    using (SqlCommand cmd = new SqlCommand(updateSql, conn))
                    {
                        conn.Open();
                        cmd.Parameters.AddWithValue("@CleaningDone", cleaningDone);
                        cmd.Parameters.AddWithValue("@LinenClean", linenClean);
                        cmd.Parameters.AddWithValue("@RoomID", roomID);
                        cmd.ExecuteNonQuery();
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Ошибка сохранения статуса уборки: " + ex.Message);
                }
            }
        }

        private void SaveCleaningStatus_Click(object sender, RoutedEventArgs e)
        {
            var dataView = CleaningStatusDataGrid.ItemsSource as DataView;
            if (dataView == null) return;

            string updateSql = @"
                UPDATE dbo.G_RoomCleaningStatus
                SET CleaningDone = @CleaningDone, LinenClean = @LinenClean
                WHERE RoomID = @RoomID";

            try
            {
                using (SqlConnection conn = new SqlConnection(ConnStr))
                {
                    conn.Open();
                    foreach (DataRowView rowView in dataView)
                    {
                        using (SqlCommand cmd = new SqlCommand(updateSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@CleaningDone", (bool)rowView["CleaningDone"]);
                            cmd.Parameters.AddWithValue("@LinenClean", (bool)rowView["LinenClean"]);
                            cmd.Parameters.AddWithValue("@RoomID", (int)rowView["RoomID"]);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
                MessageBox.Show("Изменения успешно сохранены.");
                LoadCleaningStatus();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения: " + ex.Message);
            }
        }

        private void SavePayments_Click(object sender, RoutedEventArgs e)
        {
            var dataView = PaymentsDataGrid.ItemsSource as DataView;
            if (dataView == null) return;

            string updateSql = @"
                UPDATE dbo.G_Payments
                SET Status = @Status
                WHERE PaymentID = @PaymentID";

            try
            {
                using (SqlConnection conn = new SqlConnection(ConnStr))
                {
                    conn.Open();
                    foreach (DataRowView rowView in dataView)
                    {
                        using (SqlCommand cmd = new SqlCommand(updateSql, conn))
                        {
                            cmd.Parameters.AddWithValue("@Status", (bool)rowView["Status"]);
                            cmd.Parameters.AddWithValue("@PaymentID", (int)rowView["PaymentID"]);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
                MessageBox.Show("Статусы оплат успешно сохранены.");
                LoadPayments();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при сохранении статусов оплат: " + ex.Message);
            }
        }

        // Футеры Сохранить изменения
        private void SaveProfile_Click(object sender, RoutedEventArgs e)
        {
            
            MessageBox.Show("Профиль обновлён (визуально). Добавим редактирование позже.", "Профиль");
            LoadEmployeeProfile();
        }

        private void SaveBookings_Click(object sender, RoutedEventArgs e)
        {
            LoadBookings();
            MessageBox.Show("Бронирования обновлены.", "Бронирования");
        }

        private void SaveRooms_Click(object sender, RoutedEventArgs e)
        {
            LoadRooms();
            MessageBox.Show("Справочник комнат обновлён.", "Комнаты");
        }

        private void ExitButton_Click(object sender, RoutedEventArgs e)
        {
            new LoginWindow().Show();
            this.Close();
        }

        // Утилиты
        private static string PluralizeYears(int years)
        {
            int n = Math.Abs(years) % 100;
            int n1 = n % 10;
            if (n > 10 && n < 20) return "лет";
            if (n1 > 1 && n1 < 5) return "года";
            if (n1 == 1) return "год";
            return "лет";
        }

        private static string BuildStars(double rating)
        {
            double r = Math.Max(0, Math.Min(5, Math.Round(rating * 2, MidpointRounding.AwayFromZero) / 2.0));
            int full = (int)Math.Floor(r);
            bool half = (r - full) >= 0.5;
            int empty = 5 - full - (half ? 1 : 0);
            return new string('★', full) + (half ? "☆" : "") + new string('☆', empty);
        }
    }
}