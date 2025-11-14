using System;
using System.Data;
using System.Data.SqlClient;
using System.Windows;
using System.Windows.Controls;

namespace Kursovoy
{
    public partial class AdminWindow : Window
    {
        private readonly string ConnStr = "Server=stud-mssql.sttec.yar.ru,38325; Database=user150_db; User ID=user150_db; Password=user150;";

        // Таблицы
        private DataTable usersTable, roomsTable, roomTypesTable, bookingsTable, paymentsTable;

        // фильтрации (поиск)
        private DataView usersView, roomsView, roomTypesView, bookingsView, paymentsView;

        public AdminWindow()
        {
            InitializeComponent();
            LoadAllData();
            LoadComboBoxes();
            DpPaymentDate.SelectedDate = DateTime.Now;
        }

        private void LoadAllData()
        {
            // Пользователи
            usersTable = LoadDataTable("SELECT UserID, Username, PasswordHash, Role FROM dbo.G_Users");
            usersView = new DataView(usersTable);
            UsersDataGrid.ItemsSource = usersView;

            // Типы комнат
            roomTypesTable = LoadDataTable("SELECT RoomTypeID, TypeName, Description, PricePerNight FROM dbo.G_RoomTypes");
            roomTypesView = new DataView(roomTypesTable);
            RoomTypesDataGrid.ItemsSource = roomTypesView;

            // Комнаты 
            roomsTable = LoadDataTable(@"
                SELECT r.RoomID, r.RoomNumber, r.RoomTypeID, t.TypeName
                FROM dbo.G_Rooms r
                JOIN dbo.G_RoomTypes t ON r.RoomTypeID = t.RoomTypeID");
            roomsView = new DataView(roomsTable);
            RoomsDataGrid.ItemsSource = roomsView;

            // Бронирования
            bookingsTable = LoadDataTable(@"
                SELECT b.BookingID, b.UserID, u.Username, b.RoomID, r.RoomNumber, b.GuestName, b.CheckInDate, b.CheckOutDate, b.BookingDate
                FROM dbo.G_Bookings b
                JOIN dbo.G_Users u ON b.UserID = u.UserID
                JOIN dbo.G_Rooms r ON b.RoomID = r.RoomID
                ORDER BY b.BookingDate DESC");
            bookingsView = new DataView(bookingsTable);
            BookingsDataGrid.ItemsSource = bookingsView;

            // Оплаты
            paymentsTable = LoadDataTable("SELECT PaymentID, BookingID, PaymentDate, Amount, PaymentMethod FROM dbo.G_Payments");
            paymentsView = new DataView(paymentsTable);
            PaymentsDataGrid.ItemsSource = paymentsView;
        }

        private void LoadComboBoxes()
        {
            // Роли
            CbRole.Items.Clear();
            CbRole.Items.Add(new ComboBoxItem() { Content = "Admin" });
            CbRole.Items.Add(new ComboBoxItem() { Content = "Employee" });

            // Типы комнат
            DataTable roomTypes = LoadDataTable("SELECT RoomTypeID, TypeName FROM dbo.G_RoomTypes");
            CbRoomType.ItemsSource = roomTypes.DefaultView;
            CbRoomType.DisplayMemberPath = "TypeName";
            CbRoomType.SelectedValuePath = "RoomTypeID";

            // Пользователи для брони
            DataTable users = LoadDataTable("SELECT UserID, Username FROM dbo.G_Users");
            CbBookingUser.ItemsSource = users.DefaultView;
            CbBookingUser.DisplayMemberPath = "Username";
            CbBookingUser.SelectedValuePath = "UserID";

            // Комнаты для брони
            DataTable rooms = LoadDataTable("SELECT RoomID, RoomNumber FROM dbo.G_Rooms");
            CbBookingRoom.ItemsSource = rooms.DefaultView;
            CbBookingRoom.DisplayMemberPath = "RoomNumber";
            CbBookingRoom.SelectedValuePath = "RoomID";

            // Брони для оплат
            DataTable bookings = LoadDataTable("SELECT BookingID FROM dbo.G_Bookings");
            CbPaymentBooking.ItemsSource = bookings.DefaultView;
            CbPaymentBooking.DisplayMemberPath = "BookingID";
            CbPaymentBooking.SelectedValuePath = "BookingID";
        }

        private DataTable LoadDataTable(string sql)
        {
            var dt = new DataTable();
            try
            {
                using (var conn = new SqlConnection(ConnStr))
                using (var cmd = new SqlCommand(sql, conn))
                using (var adapter = new SqlDataAdapter(cmd))
                {
                    conn.Open();
                    adapter.Fill(dt);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки данных: " + ex.Message);
            }
            return dt;
        }

        // ПОИСК

        private void TbUserSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            string filter = (TbUserSearch.Text ?? "").Trim().Replace("'", "''");
            usersView.RowFilter = string.IsNullOrEmpty(filter)
                ? ""
                : $"Username LIKE '%{filter}%'";
        }

        private void TbRoomSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            string filter = (TbRoomSearch.Text ?? "").Trim().Replace("'", "''");
            roomsView.RowFilter = string.IsNullOrEmpty(filter)
                ? ""
                : $"RoomNumber LIKE '%{filter}%' OR TypeName LIKE '%{filter}%'";
        }

        private void TbRoomTypeSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            string filter = (TbRoomTypeSearch.Text ?? "").Trim().Replace("'", "''");
            roomTypesView.RowFilter = string.IsNullOrEmpty(filter)
                ? ""
                : $"TypeName LIKE '%{filter}%'";
        }

        private void TbBookingSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            string filter = (TbBookingSearch.Text ?? "").Trim().Replace("'", "''");
            bookingsView.RowFilter = string.IsNullOrEmpty(filter)
                ? ""
                : $"Username LIKE '%{filter}%' OR RoomNumber LIKE '%{filter}%' OR GuestName LIKE '%{filter}%'";
        }

        private void TbPaymentSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            string filter = (TbPaymentSearch.Text ?? "").Trim().Replace("'", "''");
            // Для числовых колонок используем Convert(..., 'System.String'), иначе LIKE упадёт
            paymentsView.RowFilter = string.IsNullOrEmpty(filter)
                ? ""
                : $"Convert(PaymentID, 'System.String') LIKE '%{filter}%' OR Convert(BookingID, 'System.String') LIKE '%{filter}%'";
        }

        // ПОЛЬЗОВАТЕЛИ

        private void AddUser_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TbUsername.Text) || CbRole.SelectedItem == null)
            {
                MessageBox.Show("Заполните имя пользователя и роль");
                return;
            }
            string pwd = PbPassword.Password != null ? PbPassword.Password.Trim() : "";
            if (string.IsNullOrEmpty(pwd))
            {
                MessageBox.Show("Введите пароль");
                return;
            }

            DataRow row = usersTable.NewRow();
            row["Username"] = TbUsername.Text.Trim();
            row["PasswordHash"] = pwd;
            row["Role"] = ((ComboBoxItem)CbRole.SelectedItem).Content.ToString();
            usersTable.Rows.Add(row);
            ClearUserInput();
        }

        private void EditUser_Click(object sender, RoutedEventArgs e)
        {
            DataRowView drv = UsersDataGrid.SelectedItem as DataRowView;
            if (drv == null) { MessageBox.Show("Выберите пользователя"); return; }

            if (!string.IsNullOrWhiteSpace(TbUsername.Text)) drv["Username"] = TbUsername.Text.Trim();
            if (!string.IsNullOrWhiteSpace(PbPassword.Password)) drv["PasswordHash"] = PbPassword.Password.Trim();
            if (CbRole.SelectedItem != null) drv["Role"] = ((ComboBoxItem)CbRole.SelectedItem).Content.ToString();
        }

        private void ClearUserInput()
        {
            TbUsername.Clear();
            PbPassword.Clear();
            CbRole.SelectedIndex = -1;
        }

        private void DeleteUser_Click(object sender, RoutedEventArgs e)
        {
            DataRowView drv = UsersDataGrid.SelectedItem as DataRowView;
            if (drv != null) drv.Row.Delete();
            else MessageBox.Show("Выберите пользователя");
        }

        private void SaveUser_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (var conn = new SqlConnection(ConnStr))
                {
                    conn.Open();
                    DataTable changes = usersTable.GetChanges();
                    if (changes == null) { MessageBox.Show("Нет изменений."); return; }

                    foreach (DataRow row in changes.Rows)
                    {
                        if (row.RowState == DataRowState.Added)
                        {
                            using (var cmd = new SqlCommand(@"
                                INSERT INTO dbo.G_Users (Username, PasswordHash, Role)
                                VALUES (@u,@p,@r);
                                SELECT CAST(SCOPE_IDENTITY() AS int);", conn))
                            {
                                cmd.Parameters.AddWithValue("@u", row["Username"]);
                                cmd.Parameters.AddWithValue("@p", row["PasswordHash"]);
                                cmd.Parameters.AddWithValue("@r", row["Role"]);
                                int newId = (int)cmd.ExecuteScalar();
                                row["UserID"] = newId;
                            }
                        }
                        else if (row.RowState == DataRowState.Modified)
                        {
                            using (var cmd = new SqlCommand(@"
                                UPDATE dbo.G_Users SET Username=@u, PasswordHash=@p, Role=@r
                                WHERE UserID=@id", conn))
                            {
                                cmd.Parameters.AddWithValue("@u", row["Username"]);
                                cmd.Parameters.AddWithValue("@p", row["PasswordHash"]);
                                cmd.Parameters.AddWithValue("@r", row["Role"]);
                                cmd.Parameters.AddWithValue("@id", row["UserID"]);
                                cmd.ExecuteNonQuery();
                            }
                        }
                        else if (row.RowState == DataRowState.Deleted)
                        {
                            int id = (int)row["UserID", DataRowVersion.Original];
                            using (var cmd = new SqlCommand("DELETE FROM dbo.G_Users WHERE UserID=@id", conn))
                            {
                                cmd.Parameters.AddWithValue("@id", id);
                                cmd.ExecuteNonQuery();
                            }
                        }
                    }

                    usersTable.AcceptChanges();
                }
                MessageBox.Show("Пользователи сохранены.");
                LoadAllData();
                LoadComboBoxes();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения пользователей: " + ex.Message);
            }
        }

        // комнаты

        private void AddRoom_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TbRoomNumber.Text) || CbRoomType.SelectedValue == null)
            {
                MessageBox.Show("Заполните номер и тип комнаты");
                return;
            }
            DataRow row = roomsTable.NewRow();
            row["RoomNumber"] = TbRoomNumber.Text.Trim();
            row["RoomTypeID"] = (int)CbRoomType.SelectedValue;

            // грид
            DataRowView drvType = CbRoomType.SelectedItem as DataRowView;
            row["TypeName"] = drvType != null ? drvType["TypeName"] : (object)DBNull.Value;

            roomsTable.Rows.Add(row);
            TbRoomNumber.Clear();
            CbRoomType.SelectedIndex = -1;
        }

        private void EditRoom_Click(object sender, RoutedEventArgs e)
        {
            DataRowView drv = RoomsDataGrid.SelectedItem as DataRowView;
            if (drv == null) { MessageBox.Show("Выберите комнату"); return; }

            if (!string.IsNullOrWhiteSpace(TbRoomNumber.Text)) drv["RoomNumber"] = TbRoomNumber.Text.Trim();
            if (CbRoomType.SelectedValue != null)
            {
                drv["RoomTypeID"] = (int)CbRoomType.SelectedValue;
                DataRowView t = CbRoomType.SelectedItem as DataRowView;
                if (t != null) drv["TypeName"] = t["TypeName"];
            }
        }

        private void DeleteRoom_Click(object sender, RoutedEventArgs e)
        {
            DataRowView drv = RoomsDataGrid.SelectedItem as DataRowView;
            if (drv != null) drv.Row.Delete();
            else MessageBox.Show("Выберите комнату");
        }

        private void SaveRoom_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (var conn = new SqlConnection(ConnStr))
                {
                    conn.Open();
                    DataTable changes = roomsTable.GetChanges();
                    if (changes == null) { MessageBox.Show("Нет изменений."); return; }

                    foreach (DataRow row in changes.Rows)
                    {
                        if (row.RowState == DataRowState.Added)
                        {
                            using (var cmd = new SqlCommand(@"
                                INSERT INTO dbo.G_Rooms (RoomNumber, RoomTypeID)
                                VALUES (@num, @type);
                                SELECT CAST(SCOPE_IDENTITY() AS int);", conn))
                            {
                                cmd.Parameters.AddWithValue("@num", row["RoomNumber"]);
                                cmd.Parameters.AddWithValue("@type", row["RoomTypeID"]);
                                int newId = (int)cmd.ExecuteScalar();
                                row["RoomID"] = newId;
                            }
                        }
                        else if (row.RowState == DataRowState.Modified)
                        {
                            using (var cmd = new SqlCommand(@"
                                UPDATE dbo.G_Rooms SET RoomNumber=@num, RoomTypeID=@type
                                WHERE RoomID=@id", conn))
                            {
                                cmd.Parameters.AddWithValue("@num", row["RoomNumber"]);
                                cmd.Parameters.AddWithValue("@type", row["RoomTypeID"]);
                                cmd.Parameters.AddWithValue("@id", row["RoomID"]);
                                cmd.ExecuteNonQuery();
                            }
                        }
                        else if (row.RowState == DataRowState.Deleted)
                        {
                            int id = (int)row["RoomID", DataRowVersion.Original];
                            using (var cmd = new SqlCommand("DELETE FROM dbo.G_Rooms WHERE RoomID=@id", conn))
                            {
                                cmd.Parameters.AddWithValue("@id", id);
                                cmd.ExecuteNonQuery();
                            }
                        }
                    }

                    roomsTable.AcceptChanges();
                }
                MessageBox.Show("Комнаты сохранены.");
                LoadAllData();
                LoadComboBoxes();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения комнат: " + ex.Message);
            }
        }

        // типы комнат

        private void AddRoomType_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(TbTypeName.Text) || string.IsNullOrWhiteSpace(TbTypePrice.Text))
            {
                MessageBox.Show("Заполните название и цену типа комнаты");
                return;
            }
            decimal price;
            if (!decimal.TryParse(TbTypePrice.Text, out price))
            {
                MessageBox.Show("Введите корректную цену");
                return;
            }
            DataRow row = roomTypesTable.NewRow();
            row["TypeName"] = TbTypeName.Text.Trim();
            row["Description"] = TbTypeDescription.Text.Trim();
            row["PricePerNight"] = price;
            roomTypesTable.Rows.Add(row);

            TbTypeName.Clear();
            TbTypeDescription.Clear();
            TbTypePrice.Clear();
        }

        private void EditRoomType_Click(object sender, RoutedEventArgs e)
        {
            DataRowView drv = RoomTypesDataGrid.SelectedItem as DataRowView;
            if (drv == null) { MessageBox.Show("Выберите тип"); return; }

            if (!string.IsNullOrWhiteSpace(TbTypeName.Text)) drv["TypeName"] = TbTypeName.Text.Trim();
            if (!string.IsNullOrWhiteSpace(TbTypeDescription.Text)) drv["Description"] = TbTypeDescription.Text.Trim();
            decimal p;
            if (decimal.TryParse(TbTypePrice.Text, out p)) drv["PricePerNight"] = p;
        }

        private void DeleteRoomType_Click(object sender, RoutedEventArgs e)
        {
            DataRowView drv = RoomTypesDataGrid.SelectedItem as DataRowView;
            if (drv != null) drv.Row.Delete();
            else MessageBox.Show("Выберите тип комнаты");
        }

        private void SaveRoomType_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (var conn = new SqlConnection(ConnStr))
                {
                    conn.Open();
                    DataTable changes = roomTypesTable.GetChanges();
                    if (changes == null) { MessageBox.Show("Нет изменений."); return; }

                    foreach (DataRow row in changes.Rows)
                    {
                        if (row.RowState == DataRowState.Added)
                        {
                            using (var cmd = new SqlCommand(@"
                                INSERT INTO dbo.G_RoomTypes (TypeName, Description, PricePerNight)
                                VALUES (@n,@d,@p);
                                SELECT CAST(SCOPE_IDENTITY() AS int);", conn))
                            {
                                cmd.Parameters.AddWithValue("@n", row["TypeName"]);
                                cmd.Parameters.AddWithValue("@d", row["Description"] == DBNull.Value ? "" : row["Description"]);
                                cmd.Parameters.AddWithValue("@p", row["PricePerNight"]);
                                int newId = (int)cmd.ExecuteScalar();
                                row["RoomTypeID"] = newId;
                            }
                        }
                        else if (row.RowState == DataRowState.Modified)
                        {
                            using (var cmd = new SqlCommand(@"
                                UPDATE dbo.G_RoomTypes
                                SET TypeName=@n, Description=@d, PricePerNight=@p
                                WHERE RoomTypeID=@id", conn))
                            {
                                cmd.Parameters.AddWithValue("@n", row["TypeName"]);
                                cmd.Parameters.AddWithValue("@d", row["Description"] == DBNull.Value ? "" : row["Description"]);
                                cmd.Parameters.AddWithValue("@p", row["PricePerNight"]);
                                cmd.Parameters.AddWithValue("@id", row["RoomTypeID"]);
                                cmd.ExecuteNonQuery();
                            }
                        }
                        else if (row.RowState == DataRowState.Deleted)
                        {
                            int id = (int)row["RoomTypeID", DataRowVersion.Original];
                            using (var cmd = new SqlCommand("DELETE FROM dbo.G_RoomTypes WHERE RoomTypeID=@id", conn))
                            {
                                cmd.Parameters.AddWithValue("@id", id);
                                cmd.ExecuteNonQuery();
                            }
                        }
                    }

                    roomTypesTable.AcceptChanges();
                }
                MessageBox.Show("Типы комнат сохранены.");
                LoadAllData();
                LoadComboBoxes();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения типов комнат: " + ex.Message);
            }
        }

        // бронь

        private void AddBooking_Click(object sender, RoutedEventArgs e)
        {
            if (CbBookingUser.SelectedValue == null || CbBookingRoom.SelectedValue == null ||
                string.IsNullOrWhiteSpace(TbGuestName.Text) ||
                !DpCheckInDate.SelectedDate.HasValue || !DpCheckOutDate.SelectedDate.HasValue)
            {
                MessageBox.Show("Заполните все поля");
                return;
            }
            if (DpCheckOutDate.SelectedDate <= DpCheckInDate.SelectedDate)
            {
                MessageBox.Show("Дата выезда должна быть позже даты заезда");
                return;
            }

            DataRow row = bookingsTable.NewRow();
            row["UserID"] = (int)CbBookingUser.SelectedValue;
            row["RoomID"] = (int)CbBookingRoom.SelectedValue;
            row["GuestName"] = TbGuestName.Text.Trim();
            row["CheckInDate"] = DpCheckInDate.SelectedDate.Value.Date;
            row["CheckOutDate"] = DpCheckOutDate.SelectedDate.Value.Date;
            row["BookingDate"] = DateTime.Now;

            // для отображения
            DataRowView u = CbBookingUser.SelectedItem as DataRowView;
            DataRowView r = CbBookingRoom.SelectedItem as DataRowView;
            row["Username"] = u != null ? u["Username"] : (object)DBNull.Value;
            row["RoomNumber"] = r != null ? r["RoomNumber"] : (object)DBNull.Value;

            bookingsTable.Rows.Add(row);

            CbBookingUser.SelectedIndex = -1;
            CbBookingRoom.SelectedIndex = -1;
            TbGuestName.Clear();
            DpCheckInDate.SelectedDate = null;
            DpCheckOutDate.SelectedDate = null;
        }

        private void EditBooking_Click(object sender, RoutedEventArgs e)
        {
            DataRowView drv = BookingsDataGrid.SelectedItem as DataRowView;
            if (drv == null) { MessageBox.Show("Выберите бронирование"); return; }

            if (CbBookingUser.SelectedValue != null)
            {
                drv["UserID"] = (int)CbBookingUser.SelectedValue;
                DataRowView u = CbBookingUser.SelectedItem as DataRowView;
                if (u != null) drv["Username"] = u["Username"];
            }
            if (CbBookingRoom.SelectedValue != null)
            {
                drv["RoomID"] = (int)CbBookingRoom.SelectedValue;
                DataRowView r = CbBookingRoom.SelectedItem as DataRowView;
                if (r != null) drv["RoomNumber"] = r["RoomNumber"];
            }
            if (!string.IsNullOrWhiteSpace(TbGuestName.Text)) drv["GuestName"] = TbGuestName.Text.Trim();
            if (DpCheckInDate.SelectedDate.HasValue) drv["CheckInDate"] = DpCheckInDate.SelectedDate.Value.Date;
            if (DpCheckOutDate.SelectedDate.HasValue) drv["CheckOutDate"] = DpCheckOutDate.SelectedDate.Value.Date;
        }

        private void DeleteBooking_Click(object sender, RoutedEventArgs e)
        {
            DataRowView drv = BookingsDataGrid.SelectedItem as DataRowView;
            if (drv != null) drv.Row.Delete();
            else MessageBox.Show("Выберите бронирование");
        }

        private void SaveBooking_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (var conn = new SqlConnection(ConnStr))
                {
                    conn.Open();
                    DataTable changes = bookingsTable.GetChanges();
                    if (changes == null) { MessageBox.Show("Нет изменений."); return; }

                    foreach (DataRow row in changes.Rows)
                    {
                        if (row.RowState == DataRowState.Added)
                        {
                            using (var cmd = new SqlCommand(@"
                                INSERT INTO dbo.G_Bookings (UserID, RoomID, GuestName, CheckInDate, CheckOutDate)
                                VALUES (@u,@r,@g,@ci,@co);
                                SELECT CAST(SCOPE_IDENTITY() AS int);", conn))
                            {
                                cmd.Parameters.AddWithValue("@u", row["UserID"]);
                                cmd.Parameters.AddWithValue("@r", row["RoomID"]);
                                cmd.Parameters.AddWithValue("@g", row["GuestName"]);
                                cmd.Parameters.AddWithValue("@ci", row["CheckInDate"]);
                                cmd.Parameters.AddWithValue("@co", row["CheckOutDate"]);
                                int newId = (int)cmd.ExecuteScalar();
                                row["BookingID"] = newId;
                            }
                        }
                        else if (row.RowState == DataRowState.Modified)
                        {
                            using (var cmd = new SqlCommand(@"
                                UPDATE dbo.G_Bookings
                                SET UserID=@u, RoomID=@r, GuestName=@g, CheckInDate=@ci, CheckOutDate=@co
                                WHERE BookingID=@id", conn))
                            {
                                cmd.Parameters.AddWithValue("@u", row["UserID"]);
                                cmd.Parameters.AddWithValue("@r", row["RoomID"]);
                                cmd.Parameters.AddWithValue("@g", row["GuestName"]);
                                cmd.Parameters.AddWithValue("@ci", row["CheckInDate"]);
                                cmd.Parameters.AddWithValue("@co", row["CheckOutDate"]);
                                cmd.Parameters.AddWithValue("@id", row["BookingID"]);
                                cmd.ExecuteNonQuery();
                            }
                        }
                        else if (row.RowState == DataRowState.Deleted)
                        {
                            int id = (int)row["BookingID", DataRowVersion.Original];
                            using (var cmd = new SqlCommand("DELETE FROM dbo.G_Bookings WHERE BookingID=@id", conn))
                            {
                                cmd.Parameters.AddWithValue("@id", id);
                                cmd.ExecuteNonQuery();
                            }
                        }
                    }

                    bookingsTable.AcceptChanges();
                }
                MessageBox.Show("Бронирования сохранены.");
                LoadAllData();
                LoadComboBoxes();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения бронирований: " + ex.Message);
            }
        }

       //оплата

        private void AddPayment_Click(object sender, RoutedEventArgs e)
        {
            if (CbPaymentBooking.SelectedValue == null || string.IsNullOrWhiteSpace(TbAmount.Text) ||
                string.IsNullOrWhiteSpace(TbPaymentMethod.Text) || !DpPaymentDate.SelectedDate.HasValue)
            {
                MessageBox.Show("Заполните все поля оплаты");
                return;
            }
            decimal amount;
            if (!decimal.TryParse(TbAmount.Text, out amount))
            {
                MessageBox.Show("Введите корректную сумму");
                return;
            }

            DataRow row = paymentsTable.NewRow();
            row["BookingID"] = (int)CbPaymentBooking.SelectedValue;
            row["PaymentDate"] = DpPaymentDate.SelectedDate.Value;
            row["Amount"] = amount;
            row["PaymentMethod"] = TbPaymentMethod.Text.Trim();
            paymentsTable.Rows.Add(row);

            CbPaymentBooking.SelectedIndex = -1;
            TbAmount.Clear();
            TbPaymentMethod.Clear();
            DpPaymentDate.SelectedDate = DateTime.Now;
        }

        private void EditPayment_Click(object sender, RoutedEventArgs e)
        {
            DataRowView drv = PaymentsDataGrid.SelectedItem as DataRowView;
            if (drv == null) { MessageBox.Show("Выберите оплату"); return; }

            if (CbPaymentBooking.SelectedValue != null) drv["BookingID"] = (int)CbPaymentBooking.SelectedValue;
            if (DpPaymentDate.SelectedDate.HasValue) drv["PaymentDate"] = DpPaymentDate.SelectedDate.Value;
            decimal a;
            if (decimal.TryParse(TbAmount.Text, out a)) drv["Amount"] = a;
            if (!string.IsNullOrWhiteSpace(TbPaymentMethod.Text)) drv["PaymentMethod"] = TbPaymentMethod.Text.Trim();
        }

        private void DeletePayment_Click(object sender, RoutedEventArgs e)
        {
            DataRowView drv = PaymentsDataGrid.SelectedItem as DataRowView;
            if (drv != null) drv.Row.Delete();
            else MessageBox.Show("Выберите оплату для удаления");
        }

        private void SavePayment_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (var conn = new SqlConnection(ConnStr))
                {
                    conn.Open();
                    DataTable changes = paymentsTable.GetChanges();
                    if (changes == null) { MessageBox.Show("Нет изменений."); return; }

                    foreach (DataRow row in changes.Rows)
                    {
                        if (row.RowState == DataRowState.Added)
                        {
                            using (var cmd = new SqlCommand(@"
                                INSERT INTO dbo.G_Payments (BookingID, PaymentDate, Amount, PaymentMethod)
                                VALUES (@b,@d,@a,@m);
                                SELECT CAST(SCOPE_IDENTITY() AS int);", conn))
                            {
                                cmd.Parameters.AddWithValue("@b", row["BookingID"]);
                                cmd.Parameters.AddWithValue("@d", row["PaymentDate"]);
                                cmd.Parameters.AddWithValue("@a", row["Amount"]);
                                cmd.Parameters.AddWithValue("@m", string.IsNullOrWhiteSpace(row["PaymentMethod"].ToString()) ? (object)DBNull.Value : row["PaymentMethod"]);
                                int newId = (int)cmd.ExecuteScalar();
                                row["PaymentID"] = newId;
                            }
                        }
                        else if (row.RowState == DataRowState.Modified)
                        {
                            using (var cmd = new SqlCommand(@"
                                UPDATE dbo.G_Payments
                                SET BookingID=@b, PaymentDate=@d, Amount=@a, PaymentMethod=@m
                                WHERE PaymentID=@id", conn))
                            {
                                cmd.Parameters.AddWithValue("@b", row["BookingID"]);
                                cmd.Parameters.AddWithValue("@d", row["PaymentDate"]);
                                cmd.Parameters.AddWithValue("@a", row["Amount"]);
                                cmd.Parameters.AddWithValue("@m", string.IsNullOrWhiteSpace(row["PaymentMethod"].ToString()) ? (object)DBNull.Value : row["PaymentMethod"]);
                                cmd.Parameters.AddWithValue("@id", row["PaymentID"]);
                                cmd.ExecuteNonQuery();
                            }
                        }
                        else if (row.RowState == DataRowState.Deleted)
                        {
                            int id = (int)row["PaymentID", DataRowVersion.Original];
                            using (var cmd = new SqlCommand("DELETE FROM dbo.G_Payments WHERE PaymentID=@id", conn))
                            {
                                cmd.Parameters.AddWithValue("@id", id);
                                cmd.ExecuteNonQuery();
                            }
                        }
                    }

                    paymentsTable.AcceptChanges();
                }
                MessageBox.Show("Оплаты сохранены.");
                LoadAllData();
                LoadComboBoxes();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения оплат: " + ex.Message);
            }
        }

      

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            new LoginWindow().Show();
            Close();
        }
    }
}