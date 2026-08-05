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
    public partial class ServicesPage : Page
    {
        Entities entities = new Entities();

        public ServicesPage()
        {
            InitializeComponent();
            LoadServices();
        }

        private void LoadServices()
        {
            using (var db = new Entities())
            {
                var list = db.services.ToList();
                dgServices.ItemsSource = list;
            }

        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            var addWindow = new AddServiceWindow();
            addWindow.Owner = Window.GetWindow(this);
            if (addWindow.ShowDialog() == true)
            {
                LoadServices();
            }
        }

        private void BtnEdit_Click(object sender, RoutedEventArgs e)
        {
            if (dgServices.SelectedItem is services selected)
            {
                var editWindow = new EditServiceWindow(selected)
                {
                    Owner = Window.GetWindow(this)
                };
                if (editWindow.ShowDialog() == true)
                {
                    LoadServices();
                }
            }
            else
            {
                MessageBox.Warning("Выберите услугу для редактирования!", "Ошибка");
            }
        }

        private void BtnDelete_Click(object sender, RoutedEventArgs e)
        {
            try
            {

                Button btn = sender as Button;
                
                int serviceId = Convert.ToInt32(btn.Tag);

                var service = entities.services.FirstOrDefault(s => s.Id == serviceId);
                if (service == null)
                {
                    MessageBox.Warning("Service not found!", "Test");
                    return;
                }

                var result = MessageBox.Show(
                    "Удалить услугу '" + service.name + "'?",
                    "Подтверждение",
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Question);

                if (result != MessageBoxResult.Yes)
                    return;

                entities.services.Remove(service);
                entities.SaveChanges();
                LoadServices();

                MessageBox.Information("Deleted", "Test");
            }
            catch (Exception ex)
            {
                MessageBox.Error(ex.InnerException != null ? ex.InnerException.Message : ex.Message);
            }
        }
    }
}
