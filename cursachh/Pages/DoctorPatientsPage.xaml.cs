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
    /// Логика взаимодействия для DoctorPatientsPage.xaml
    /// </summary>
    public partial class DoctorPatientsPage : Page
    {
        Entities entities = new Entities();
        int doctorId = 0;
        public DoctorPatientsPage()
        {
            InitializeComponent();
            LoadDoctorPatients();
        }

        private void LoadDoctorPatients(string searchText = null)
        {
            // Находим ID текущего врача
            doctorId = entities.doctors
                .FirstOrDefault(d => d.user_id == App.LoggedInUser.id)?.id ?? 0;

            if (doctorId == 0)
            {
                MessageBox.Error("Ваш профиль врача не найден!", "Ошибка");
                return;
            }

            var patientsQuery = from mc in entities.medical_cards
                                where mc.doctor_id == doctorId
                                join p in entities.patients on mc.patient_id equals p.id
                                select new
                                {
                                    p.id,
                                    p.name_,
                                    p.birth_date
                                };

            if (!string.IsNullOrWhiteSpace(searchText))
            {
                searchText = searchText.Trim().ToLower();
                patientsQuery = patientsQuery.Where(p => p.name_.ToLower().Contains(searchText));
            }

            dgPatients.ItemsSource = patientsQuery.ToList();
        }

        private void txtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            LoadDoctorPatients(txtSearch.Text);
        }

        private void dgPatients_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgPatients.SelectedItem != null)
            {
                dynamic selected = dgPatients.SelectedItem;
                int patientId = selected.id;

                var patientWindow = new PatientCardWindow(patientId, doctorId);
                patientWindow.Owner = Window.GetWindow(this);
                patientWindow.ShowDialog();

                LoadDoctorPatients(txtSearch.Text);
                dgPatients.SelectedItem = null;
            }
        }
    }
}
