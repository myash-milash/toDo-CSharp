using MySql.Data.MySqlClient;
using System;
using System.Data;
using System.Windows;
using System.Windows.Controls;

namespace toDoDesktop
{
    public partial class AdminWindow : Window
    {
        string connStr = "Server=localhost;Database=todobd;Uid=root;Pwd=root;";
        int selectedId = -1;

        public AdminWindow()
        {
            InitializeComponent();
            LoadUsers();
        }

        private void LoadUsers()
        {
            try
            {
                using (var conn = new MySqlConnection(connStr))
                {
                    var adapter = new MySqlDataAdapter("SELECT iduser, login, password, isAdmin FROM user", conn);
                    var table = new DataTable();
                    adapter.Fill(table);
                    UsersGrid.ItemsSource = table.DefaultView;
                }
            }
            catch (Exception ex) { ShowError("Ошибка загрузки списка: " + ex.Message); }
        }

        private void UsersGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (UsersGrid.SelectedItem is DataRowView row)
            {
                selectedId = Convert.ToInt32(row["iduser"]);
                LoginBox.Text = row["login"].ToString();
                PasswordBox.Text = row["password"].ToString();
                IsAdminCheck.IsChecked = Convert.ToBoolean(row["isAdmin"]);
            }
        }

        private void AddButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginBox.Text.Trim();
            string pass = PasswordBox.Text.Trim();

            if (login == "" || pass == "") { ShowError("Заполните логин и пароль!"); return; }

            try
            {
                using (var conn = new MySqlConnection(connStr))
                {
                    conn.Open();

                    var checkCmd = new MySqlCommand("SELECT COUNT(*) FROM user WHERE login = @login", conn);
                    checkCmd.Parameters.AddWithValue("@login", login);
                    if (Convert.ToInt32(checkCmd.ExecuteScalar()) > 0)
                    {
                        ShowError("Пользователь с таким логином уже существует!");
                        return;
                    }

                    var cmd = new MySqlCommand("INSERT INTO user (login, password, isAdmin) VALUES (@login, @pass, @admin)", conn);
                    cmd.Parameters.AddWithValue("@login", login);
                    cmd.Parameters.AddWithValue("@pass", pass);
                    cmd.Parameters.AddWithValue("@admin", IsAdminCheck.IsChecked == true ? 1 : 0);
                    cmd.ExecuteNonQuery();

                    ShowInfo("Пользователь успешно добавлен!");
                    LoadUsers();
                }
            }
            catch (Exception ex) { ShowError("Ошибка добавления: " + ex.Message); }
        }

        private void SaveButton_Click(object sender, RoutedEventArgs e)
        {
            string login = LoginBox.Text.Trim();
            string pass = PasswordBox.Text.Trim();

            if (selectedId == -1) { ShowError("Сначала выберите пользователя в таблице!"); return; }
            if (login == "" || pass == "") { ShowError("Логин и пароль не могут быть пустыми!"); return; }

            try
            {
                using (var conn = new MySqlConnection(connStr))
                {
                    conn.Open();

                    var checkCmd = new MySqlCommand("SELECT COUNT(*) FROM user WHERE login = @login AND iduser <> @id", conn);
                    checkCmd.Parameters.AddWithValue("@login", login);
                    checkCmd.Parameters.AddWithValue("@id", selectedId);
                    if (Convert.ToInt32(checkCmd.ExecuteScalar()) > 0)
                    {
                        ShowError("Пользователь с таким логином уже существует!");
                        return;
                    }

                    var cmd = new MySqlCommand("UPDATE user SET login = @login, password = @pass, isAdmin = @admin WHERE iduser = @id", conn);
                    cmd.Parameters.AddWithValue("@login", login);
                    cmd.Parameters.AddWithValue("@pass", pass);
                    cmd.Parameters.AddWithValue("@admin", IsAdminCheck.IsChecked == true ? 1 : 0);
                    cmd.Parameters.AddWithValue("@id", selectedId);
                    cmd.ExecuteNonQuery();

                    ShowInfo("Данные пользователя обновлены!");
                    LoadUsers();
                }
            }
            catch (Exception ex) { ShowError("Ошибка сохранения: " + ex.Message); }
        }

        private void DeleteButton_Click(object sender, RoutedEventArgs e)
        {
            if (selectedId == -1) { ShowError("Сначала выберите пользователя в таблице!"); return; }

            try
            {
                using (var conn = new MySqlConnection(connStr))
                {
                    conn.Open();
                    var cmd = new MySqlCommand("DELETE FROM user WHERE iduser = @id", conn);
                    cmd.Parameters.AddWithValue("@id", selectedId);
                    cmd.ExecuteNonQuery();

                    selectedId = -1;
                    LoginBox.Text = "";
                    PasswordBox.Text = "";
                    IsAdminCheck.IsChecked = false;

                    ShowInfo("Пользователь удалён!");
                    LoadUsers();
                }
            }
            catch (Exception ex) { ShowError("Ошибка удаления: " + ex.Message); }
        }

        private void ShowError(string text) => MessageBox.Show(text, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
        private void ShowInfo(string text) => MessageBox.Show(text, "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
    }
}