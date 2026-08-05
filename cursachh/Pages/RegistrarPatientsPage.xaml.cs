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

namespace cursachh.Pages
{
    /// <summary>
    /// Логика взаимодействия для RegistrarPatientsPage.xaml
    /// </summary>
    public partial class RegistrarPatientsPage : Page
    {
        Entities db = new Entities();
        public RegistrarPatientsPage()
        {
            InitializeComponent();
            LoadPatients();
        }

        private void LoadPatients(string searchText = null)
        {
            var patients = db.patients.OrderBy(p => p.name_).ToList();

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                searchText = searchText.Trim().ToLower();
                patients = db.patients.Where(p => p.name_.ToLower().Contains(searchText)).ToList();
            }

            dgPatients.ItemsSource = patients;
        }

        private void BtnAddPatient_Click(object sender, RoutedEventArgs e)
        {
            AddPatientQuickWindow addWindow = new AddPatientQuickWindow();

            if (addWindow.ShowDialog() == true)
            {
                LoadPatients();
            }

        }

        private void txtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            LoadPatients(txtSearch.Text);
        }

        private void dgPatients_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {

        }
    }
}
