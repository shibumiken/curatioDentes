using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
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
using MessageBox = Wpf.Ui.Violeta.Controls.MessageBox;


namespace cursachh
{
    /// <summary>
    /// Логика взаимодействия для Registration.xaml
    /// </summary>
    public partial class Registration : Window
    {
        Entities entities = new Entities();

        public Registration()
        {
            InitializeComponent();
            firstname_TB.TextChanged += TextFields_Changed;
            secondname_TB.TextChanged += TextFields_Changed;
            email_TB.TextChanged += TextFields_Changed;
            speciality_TB.TextChanged += TextFields_Changed;
            password_TB.PasswordChanged += TextFields_Changed;

            sign_up_BT.IsEnabled = false;
        }

        private void TextFields_Changed(object sender, EventArgs e)
        {
            sign_up_BT.IsEnabled =
                !string.IsNullOrWhiteSpace(email_TB.Text) &&
                !string.IsNullOrWhiteSpace(firstname_TB.Text) &&
                !string.IsNullOrWhiteSpace(secondname_TB.Text) &&
                !string.IsNullOrWhiteSpace(password_TB.Password) &&
                !string.IsNullOrWhiteSpace(speciality_TB.Text);
        }

        private void SignUp_Click(object sender, RoutedEventArgs e)
        {
            string email = email_TB.Text.Trim();
            string firstName = firstname_TB.Text.Trim();
            string secondName = secondname_TB.Text.Trim();
            string password = password_TB.Password.Trim();
            string birthDateStr = speciality_TB.Text.Trim();

            //  Проверка уникальности почты
            if (entities.users.Any(u => u.email == email))
            {
                MessageBox.Error("Пользователь с такой почтой уже существует", "Ошибка");
                return;
            }

            try
            {
                //  Создаем пользователя
                var newUser = new users
                {
                    email = email,
                    password_ = PasswordHelper.HashPassword(password),
                    name_ = $"{firstName} {secondName}",
                    role_ = "doctor" 
                };

                entities.users.Add(newUser);
                entities.SaveChanges(); // Сохраняем для генерации newUser.id

                //Создаем запись в таблице doctors
                var newDoctor = new doctors
                {
                    user_id = newUser.id, // Связываем доктора с его учетной записью
                    name_ = newUser.name_,
                    speciality = speciality_TB.Text
                };

                entities.doctors.Add(newDoctor);
                entities.SaveChanges();

                MessageBox.Information("Регистрация врача прошла успешно!", "Готово");

                var win = new MainWindow();
                win.Show();
                this.Close();
            }
            catch (Exception ex)
            {
                var realException = ex;
                while (realException.InnerException != null)
                {
                    realException = realException.InnerException;
                }
                MessageBox.Error($"Ошибка при сохранении:\n{realException.Message}", "Ошибка БД");
            }
        }

        private void Back_Click(object sender, RoutedEventArgs e)
        {
            new MainWindow().Show();
            this.Close();
        }
    }
}
