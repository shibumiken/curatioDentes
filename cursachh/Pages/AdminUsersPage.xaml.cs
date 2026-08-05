using System;
using System.Collections.Generic;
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
using System.Windows.Navigation;
using System.Windows.Shapes;
using MessageBox = Wpf.Ui.Violeta.Controls.MessageBox;

namespace cursachh.Pages
{
    /// <summary>
    /// Логика взаимодействия для AdminUsersPage.xaml
    /// </summary>
    public partial class AdminUsersPage : Page
    {
        Entities entities = new Entities();
        public AdminUsersPage()
        {
            InitializeComponent();

            LoadUsers();
        }
        private void LoadUsers()
        {
            entities = new Entities(); // Свежий контекст для обновления данных после редактирования

            var usersList = entities.users.ToList();

            var displayList = usersList.Select(u => new UserDisplay
            {
                id = u.id,
                email = u.email,
                name_ = u.name_,
                role_ = u.role_,
                UserType = GetRoleRussianName(u.role_)
            }).ToList();

            dgUsers.ItemsSource = displayList;
        }

        private static string GetRoleRussianName(string role)
        {
            switch (role?.ToLower())
            {
                case "admin":
                    return "Администратор";
                case "doctor":
                    return "Врач";
                case "registrar":
                    return "Регистратор";
                case "headdoc":
                    return "Главный врач";
                case "accountant":
                    return "Бухгалтер";
                case "user":
                case "patient":
                    return "Пациент";
                default:
                    return role ?? "Не определена";
            }
        }

        private void DgUsers_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgUsers.SelectedItem is UserDisplay selected && selected != null)
            {
                var editWindow = new EditUserWindow(selected.id);
                editWindow.Owner = Window.GetWindow(this);
                editWindow.ShowDialog();

                LoadUsers();

                dgUsers.SelectedItem = null;
            }
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            var addWindow = new AddUserWindow();
            addWindow.Owner = Window.GetWindow(this);
            addWindow.ShowDialog();

            LoadUsers();

            dgUsers.SelectedItem = null;
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            if (dgUsers.SelectedItem is UserDisplay selected && selected != null)
            {
                var userToDelete = entities.users.Find(selected.id);
                if (userToDelete != null)
                {
                    entities.users.Remove(userToDelete);
                    entities.SaveChanges();
                    LoadUsers();
                }
            }
        }


        public class UserDisplay
        {
            public int id { get; set; }
            public string email { get; set; }
            public string name_ { get; set; }
            public string role_ { get; set; }
            public string UserType { get; set; }
        }
    }
}
