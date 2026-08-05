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
    public partial class AddVisitByRegistrarWindow : Window
    {
        private int _preselectedDoctorId;
        private DateTime _preselectedDateTime;
        public DoctorItem selected;
        public AddVisitByRegistrarWindow(int doctorId, DateTime dateTime)
        {
            InitializeComponent();
            _preselectedDoctorId = doctorId;
            _preselectedDateTime = dateTime;

            LoadDoctors();
            LoadPatients();
            LoadTimeSlots();
        }

        // ── Загрузка врачей ────────────────────────────────────────
        private void LoadDoctors()
        {
            using (var db = new Entities())
            {
                var doctors = db.doctors
                    .ToList()
                    .Select(d => new DoctorItem
                    {
                        Id = d.id,
                        DisplayName = $"{d.name_} — {d.speciality}"
                    })
                    .ToList();

                cbDoctor.ItemsSource = doctors;

                // Выбираем предустановленного врача
                selected = doctors.FirstOrDefault(d => d.Id == _preselectedDoctorId);
                if (selected != null)
                    cbDoctor.SelectedItem = selected;
            }
        }

        // ── Загрузка пациентов ─────────────────────────────────────
        private void LoadPatients()
        {
            using (var db = new Entities())
            {
                var patients = db.patients.OrderBy(p => p.name_).ToList();
                cbPatient.ItemsSource = patients;
            }
        }

        // ── Загрузка временных слотов ──────────────────────────────
        private void LoadTimeSlots()
        {
            var times = new List<string>();
            for (int h = 8; h < 19; h++)
            {
                times.Add($"{h:D2}:00");
                //times.Add($"{h:D2}:30");
            }
            cbTime.ItemsSource = times;

            // Предустанавливаем дату и время
            dpDate.SelectedDate = _preselectedDateTime.Date;
            string preselectedTime = _preselectedDateTime.ToString("HH:mm");
            cbTime.SelectedItem = times.FirstOrDefault(t => t == preselectedTime);
        }

        // ── При смене врача обновляем доступные слоты ──────────────
        private void CbDoctor_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateAvailableSlots();
        }

        private void DpDate_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            UpdateAvailableSlots();
        }

        private void UpdateAvailableSlots()
        {
            if (cbDoctor.SelectedItem == null || dpDate.SelectedDate == null)
                return;

            var doctorId = (cbDoctor.SelectedItem as DoctorItem).Id;
            var selectedDate = dpDate.SelectedDate.Value.Date;

            using (var db = new Entities())
            {
                var start = selectedDate;
                var end = selectedDate.AddDays(1);

                var bookedSlots = db.visits
                    .Where(v => v.doctor_id == doctorId &&
                                v.visit_datetime >= start &&
                                v.visit_datetime < end)
                    .Select(v => v.visit_datetime.Hour * 60 + v.visit_datetime.Minute)
                    .ToList();

                // Обновляем список времени, помечая занятые слоты
                var times = new List<string>();
                for (int h = 8; h < 19; h++)
                {
                    int slot00 = h * 60;
                    int slot30 = h * 60 + 30;

                    times.Add(bookedSlots.Contains(slot00)
                        ? $"{h:D2}:00 (занято)"
                        : $"{h:D2}:00");

                    times.Add(bookedSlots.Contains(slot30)
                        ? $"{h:D2}:30 (занято)"
                        : $"{h:D2}:30");
                }

                string currentSelection = cbTime.SelectedItem as string;
                cbTime.ItemsSource = times;

                // Восстанавливаем выбранное время если оно свободно
                if (!string.IsNullOrEmpty(currentSelection))
                {
                    var match = times.FirstOrDefault(t => t.StartsWith(currentSelection.Substring(0, 5)));
                    if (match != null)
                        cbTime.SelectedItem = match;
                }
            }
        }

        // ── Добавить нового пациента ───────────────────────────────
        private void BtnAddPatient_Click(object sender, RoutedEventArgs e)
        {
            var addWindow = new AddPatientQuickWindow();
            addWindow.Owner = this;

            if (addWindow.ShowDialog() == true)
            {
                LoadPatients();

                // Выбираем только что добавленного пациента
                using (var db = new Entities())
                {
                    var lastPatient = db.patients.OrderByDescending(p => p.id).FirstOrDefault();
                    if (lastPatient != null)
                        cbPatient.SelectedItem = lastPatient;
                }
            }
        }

        // ── Сохранение записи ──────────────────────────────────────
        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // Валидация
            if (cbDoctor.SelectedItem == null)
            {
                MessageBox.Warning("Выберите врача!", "Ошибка");
                return;
            }

            if (cbPatient.SelectedItem == null)
            {
                MessageBox.Warning("Выберите пациента!", "Ошибка");
                return;
            }

            if (dpDate.SelectedDate == null)
            {
                MessageBox.Warning("Выберите дату!", "Ошибка");
                return;
            }

            if (cbTime.SelectedItem == null)
            {
                MessageBox.Warning("Выберите время!", "Ошибка");
                return;
            }

            string timeStr = cbTime.SelectedItem.ToString();
            if (timeStr.Contains("(занято)"))
            {
                MessageBox.Warning("Выбранное время уже занято!", "Ошибка");
                return;
            }

            try
            {
                var doctorId = (cbDoctor.SelectedItem as DoctorItem).Id;
                var patient = cbPatient.SelectedItem as patients;
                var date = dpDate.SelectedDate.Value.Date;
                var timeParts = timeStr.Split(':');
                var hour = int.Parse(timeParts[0]);
                var minute = int.Parse(timeParts[1]);
                var visitDateTime = date.AddHours(hour).AddMinutes(minute);

                using (var db = new Entities())
                {
                    // Проверяем еще раз что слот свободен
                    var existing = db.visits.FirstOrDefault(v =>
                        v.doctor_id == doctorId &&
                        v.visit_datetime == visitDateTime);

                    if (existing != null)
                    {
                        MessageBox.Warning("Это время уже занято!", "Ошибка");
                        return;
                    }

                    // Создаем запись
                    var visit = new visits
                    {
                        patient_id = patient.id,
                        doctor_id = doctorId,
                        visit_datetime = visitDateTime,
                        status_ = "запланирован",
                        is_confirmed = true,
                        notes = txtNotes.Text.Trim(),
                        created_by_role = "registrar"
                    };

                    db.visits.Add(visit);
                    db.SaveChanges();
                }

                MessageBox.Information("Запись успешно создана!", "Готово");
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Error($"Ошибка при сохранении:\n{ex.Message}", "Ошибка");
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }

    // ── Вспомогательный класс для отображения врачей ───────────
    public class DoctorItem
    {
        public int Id { get; set; }
        public string DisplayName { get; set; }
    }
}
