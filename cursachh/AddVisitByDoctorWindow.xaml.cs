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
using MessageBox = Wpf.Ui.Violeta.Controls.MessageBox;

namespace cursachh
{
    public partial class AddVisitByDoctorWindow : Window
    {
        private readonly DateTime _preselectedDate;

        public AddVisitByDoctorWindow(DateTime preselectedDate)
        {
            InitializeComponent();
            _preselectedDate = preselectedDate;

            dpDate.SelectedDate = preselectedDate.Date;
            txtTime.Text = preselectedDate.TimeOfDay > TimeSpan.Zero
                ? preselectedDate.ToString("HH:mm")
                : "";

            LoadPatients();
        }

        private void LoadPatients()
        {
            using (var db = new Entities())
            {
                // Только пациенты этого врача
                var doctor = db.doctors.FirstOrDefault(d => d.user_id == App.LoggedInUser.id);
                if (doctor == null) return;

                var patients = db.medical_cards
                    .Where(mc => mc.doctor_id == doctor.id)
                    .Select(mc => mc.patient_id)
                    .ToList();

                var patientList = db.patients
                    .Where(p => patients.Contains(p.id))
                    .OrderBy(p => p.name_)
                    .ToList();

                cmbPatient.ItemsSource = patientList;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            // Валидация
            if (cmbPatient.SelectedItem == null)
            {
                MessageBox.Warning("Выберите пациента!", "Ошибка");
                return;
            }

            if (dpDate.SelectedDate == null)
            {
                MessageBox.Warning("Выберите дату!", "Ошибка");
                return;
            }

            if (!TimeSpan.TryParse(txtTime.Text.Trim(), out TimeSpan time))
            {
                MessageBox.Warning("Введите время в формате HH:mm!", "Ошибка");
                return;
            }

            try
            {
                using (var db = new Entities())
                {
                    var doctor = db.doctors.FirstOrDefault(d => d.user_id == App.LoggedInUser.id);
                    if (doctor == null)
                    {
                        MessageBox.Error("Врач не найден в системе!", "Ошибка");
                        return;
                    }

                    var selectedPatient = cmbPatient.SelectedItem as patients;
                    DateTime visitDateTime = dpDate.SelectedDate.Value.Date + time;

                    // Проверка на пересечение с другой записью
                    bool conflict = db.visits.Any(v =>
                        v.doctor_id == doctor.id &&
                        v.visit_datetime == visitDateTime &&
                        v.status_ != "не пришёл" &&
                        v.status_ != "завершён");

                    if (conflict)
                    {
                        MessageBox.Warning(
                            $"На {visitDateTime:dd.MM.yyyy HH:mm} уже есть запись!",
                            "Конфликт времени");
                        return;
                    }

                    var visit = new visits
                    {
                        patient_id = selectedPatient.id,
                        doctor_id = doctor.id,
                        visit_datetime = visitDateTime,
                        notes = txtNotes.Text?.Trim(),
                        status_ = "запланирован",
                        created_by_role = "doctor",
                        is_confirmed = false  // ждёт подтверждения регистратора
                    };

                    db.visits.Add(visit);
                    db.SaveChanges();

                    MessageBox.Information(
                        $"Запись создана на {visitDateTime:dd.MM.yyyy HH:mm}.\nОжидает подтверждения регистратора.",
                        "Готово");

                    DialogResult = true;
                    Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Error($"Ошибка:\n{ex.Message}\n\n{ex.InnerException?.Message}", "Ошибка");
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
