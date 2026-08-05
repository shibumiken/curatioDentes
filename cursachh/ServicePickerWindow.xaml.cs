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
using System.Windows.Shapes;

namespace cursachh
{
    public partial class ServicePickerWindow : Window
    {
        private readonly List<services> _allServices;
        public services SelectedService { get; private set; }

        public ServicePickerWindow(List<services> services)
        {
            InitializeComponent();
            _allServices = services;
            dgServices.ItemsSource = _allServices;
        }

        private void TxtSearch_TextChanged(object sender, System.Windows.Controls.TextChangedEventArgs e)
        {
            string q = txtSearch.Text.ToLower();
            dgServices.ItemsSource = string.IsNullOrWhiteSpace(q)
                ? _allServices
                : _allServices.Where(s => s.name.ToLower().Contains(q)).ToList();
        }

        private void Select_Click(object sender, RoutedEventArgs e)
        {
            if (dgServices.SelectedItem is services selected)
            {
                SelectedService = selected;
                DialogResult = true;
                Close();
            }
            else
            {
                Wpf.Ui.Violeta.Controls.MessageBox.Warning("Выберите услугу из списка!", "Ошибка");
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
