using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace toDoDesktop
{
    public partial class MainWindow : Window
    {
        string connStr = "Server=localhost;Database=todobd;Uid=root;Pwd=root;";

        public int curUserId;
        public MainWindow(int userId)
        {
            InitializeComponent();
             curUserId = userId;

            MessageBox.Show("Текущее id пользователя: "+curUserId.ToString());

            LoadTasks();

        }

        public void LoadTasks()
        {
            try
            {
                using (var conn = new MySqlConnection(connStr))
                {
                    conn.Open();
                    var adapter = new MySqlDataAdapter("SELECT idtask, description,status,title,id_user FROM task WHERE id_user = @uid", conn);
                    adapter.SelectCommand.Parameters.AddWithValue("@uid", curUserId);
                    var table = new DataTable();
                    adapter.Fill(table);
                    TaskList.ItemsSource = table.DefaultView;
                }

            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }

        }
        private void StatusCheckBox_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (var conn = new MySqlConnection(connStr))
                {
                    conn.Open();
                    var cmd = new MySqlCommand("UPDATE task SET status = @status WHERE idtask = @id", conn);
                    var chkBox = (CheckBox)sender;
                    bool status= chkBox.IsChecked == true;
                    var row = (DataRowView)chkBox.DataContext;
                    int taskId = Convert.ToInt32(row["idtask"]);
                    cmd.Parameters.AddWithValue("@id", taskId);
                    cmd.Parameters.AddWithValue("@status", status);
                    cmd.ExecuteNonQuery();
                  
                }

            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void addTaskBtn_Click(object sender, RoutedEventArgs e)
        {
            var taskTitle = taskInput.Text;
            var taskDesc = deskInput.Text;
            try
            {
                using (var conn = new MySqlConnection(connStr))
                {
                    conn.Open();
                    var cmd= new MySqlCommand("INSERT INTO task (description,status,title,id_user ) VALUES ( @desc,0,@title, @uid )", conn);

                    cmd.Parameters.AddWithValue("@uid", curUserId);
                    cmd.Parameters.AddWithValue("@desc", taskDesc);
                    cmd.Parameters.AddWithValue("@title", taskTitle);
                    cmd.ExecuteNonQuery();
                    LoadTasks();
                }

            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
            MessageBox.Show("Добавлена задача " + taskTitle);
        } 
        private void TaskList_SelectionChanged(object sender, RoutedEventArgs e)
        {
            var row = TaskList.SelectedItem as DataRowView; 
            if (row == null) return;

            string title = row["title"].ToString();
            string desc = row["description"].ToString();
            EditTitleBox.Text = title;
            EditDescBox.Text = desc;

        }

        private void SaveEditBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (var conn = new MySqlConnection(connStr))
                {
                    var row = TaskList.SelectedItem as DataRowView;
                    if (row == null) return;
                    conn.Open();
                    var cmd = new MySqlCommand("UPDATE task SET title = @title , description = @desc WHERE idtask = @id ", conn);
                    string title = EditTitleBox.Text;
                    string desc = EditDescBox.Text;

                    int taskId = Convert.ToInt32(row["idtask"]);
                    cmd.Parameters.AddWithValue("@id", taskId);
                    cmd.Parameters.AddWithValue("@title", title);
                    cmd.Parameters.AddWithValue("@desc", desc);

                    cmd.ExecuteNonQuery();
                   
                }
                LoadTasks();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }

        private void DeleteTaskBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (var conn = new MySqlConnection(connStr))
                {
                    var row = TaskList.SelectedItem as DataRowView;
                    if (row == null) return;
                    conn.Open();
                    var cmd = new MySqlCommand("DELETE FROM task WHERE idtask = @id ", conn);
                    EditTitleBox.Text = "";
                    EditDescBox.Text ="";

                    int taskId = Convert.ToInt32(row["idtask"]);
                    cmd.Parameters.AddWithValue("@id", taskId);

                    cmd.ExecuteNonQuery();

                }
                LoadTasks();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message);
            }
        }
    }

}

