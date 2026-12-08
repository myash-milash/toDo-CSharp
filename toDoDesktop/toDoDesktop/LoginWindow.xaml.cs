using MySql.Data.MySqlClient;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;


namespace toDoDesktop
{
   
    public partial class LoginWindow : Window
    { 
       string connStr = "Server=localhost;Database=todobd;Uid=root;Pwd=root;";

        public LoginWindow()
        {
            InitializeComponent();
        }

        private void LoginBtn_Click(object sender, RoutedEventArgs e)
        {
           
            try {
                using (var conn = new MySqlConnection(connStr))
                {
                    conn.Open();

                    var cmd = new MySqlCommand("SELECT iduser,password,isAdmin,login FROM user WHERE @l = login AND @p = password", conn);
                    cmd.Parameters.AddWithValue("@p", passwordInput.Password);
                    cmd.Parameters.AddWithValue("@l", loginInput.Text);
                 
                    string dbPass = null;
                    bool isAdmin = false;
                    int userId = 0;

                    using (var reader= cmd.ExecuteReader())
                    {
                        if (reader.Read()) {
                            dbPass = reader["password"].ToString();
                            isAdmin = Convert.ToBoolean(reader["isAdmin"]);
                            userId = Convert.ToInt32(reader["iduser"]);
                        }
                    }
                   
                    if (userId>0)
                    {
                        MessageBox.Show("correct");
                        if (isAdmin)
                        {
                            MessageBox.Show("admin");
                            var adminWindow= new AdminWindow();
                            adminWindow.Show();

                        }
                        else
                        {
                            var mainWindow = new MainWindow(userId);
                        mainWindow.Show();
                        

                        }
                        this.Close();
                    }
                    else {
                        MessageBox.Show("incorrect");
                    }


                } }
            catch (Exception ex) { MessageBox.Show(ex.Message); }

        }
    }
}
