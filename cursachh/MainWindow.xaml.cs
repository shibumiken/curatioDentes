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
using MessageBox = Wpf.Ui.Violeta.Controls.MessageBox;

namespace cursachh
{
    /// <summary>
    /// Логика взаимодействия для MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        Entities entities = new Entities();
        public MainWindow()
        {
            InitializeComponent();
            login_TB.TextChanged += TextFields_Changed;
            password_TB.PasswordChanged += TextFields_Changed;
            sign_in_BT.IsEnabled = false;
        }

        private void TextFields_Changed(object sender, EventArgs e)
        {
            sign_in_BT.IsEnabled =
                !string.IsNullOrWhiteSpace(login_TB.Text) &&
                !string.IsNullOrWhiteSpace(password_TB.Password);
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            string m_aut = "Ошибка";
            string m_errorincor = "Проверьте правильность данных!";
            string m_errorincor2 = "Одно из полей или оба не заполнено!";

            if (string.IsNullOrWhiteSpace(login_TB.Text) || string.IsNullOrWhiteSpace(password_TB.Password))
            {
                MessageBox.Error(m_errorincor2, m_aut, MessageBoxButton.OK);
                return;
            }

            string Login = login_TB.Text.Trim();
            string Password = password_TB.Password;

            bool flag = false;

            foreach (var userLogin in entities.users)
            {
                if (userLogin.email.Trim().Equals(Login, StringComparison.OrdinalIgnoreCase))
                {
                    bool passwordCorrect = false;

                    // Если пароль начинается с "$2a$" или "$2b$" - это BCrypt хэш
                    if (userLogin.password_.StartsWith("$2"))
                    {
                        passwordCorrect = PasswordHelper.VerifyPassword(Password, userLogin.password_);
                    }
                    else
                    {
                        passwordCorrect = (Password == userLogin.password_);
                    }

                    if (passwordCorrect)
                    {
                        flag = true;
                        App.LoggedInUser = userLogin;

                        if (userLogin.role_ == "admin")
                        {
                            var window_ = new MainAdmin();
                            window_.Show();
                        }
                        else if (userLogin.role_ == "doctor")
                        {
                            var window_ = new MainDoctor();
                            window_.Show();
                        }
                        else if (userLogin.role_ == "registrar")
                        {
                            var window_ = new MainRegistrar(); 
                            window_.Show();
                        }
                        else if (userLogin.role_ == "headdoc")
                        {
                            var window_ = new MainHeadDoctor(); 
                            window_.Show();
                        }
                        else if (userLogin.role_ == "accountant")
                        {
                            var window_ = new MainAccountant();
                            window_.Show();
                        }
                        else
                        {
                            var window_ = new MainUser();
                            window_.Show();
                        }

                        Close();
                        break;
                    }
                }
            }

            if (!flag)
            {
                MessageBox.Error(m_errorincor, m_aut, MessageBoxButton.OK);
            }
        }

        private void sign_up_BT_Click(object sender, RoutedEventArgs e)
        {
            
            var w = new Registration();
            w.Show();

            this.Close();
        }
    }
}
