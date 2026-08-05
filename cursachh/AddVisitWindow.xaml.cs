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
    /// <summary>
    /// Логика взаимодействия для AddVisitWindow.xaml
    /// </summary>
    public partial class AddVisitWindow : Window
    {
        private readonly int patientId;
        private readonly int doctorId;
        private readonly Entities db = new Entities();
        private System.Collections.ObjectModel.ObservableCollection<TreatmentItem> treatments =
    new System.Collections.ObjectModel.ObservableCollection<TreatmentItem>();
        private List<services> _allServices;

        public AddVisitWindow(int patientId, int doctorId)
        {
            InitializeComponent();
            this.patientId = patientId;
            this.doctorId = doctorId;

            //// Загружаем номера зубов один раз
            //var card = db.medical_cards.FirstOrDefault(mc => mc.patient_id == patientId);
            //var teethNumbers = new List<string> { "Общий" };

            //if (card != null)
            //{
            //    teethNumbers.AddRange(db.teeth
            //        .Where(t => t.medical_card_id == card.id)
            //        .Select(t => t.tooth_number)
            //        .ToList());
            //}
            _allServices = db.services.OrderBy(s => s.name).ToList();

            // Привязываем к DataGrid (но сам список зубов будет в каждой строке)
            dgTreatments.ItemsSource = treatments;
        }

        // Добавление новой процедуры
        private void AddTreatment_Click(object sender, RoutedEventArgs e)
        {
            var card = db.medical_cards.FirstOrDefault(mc => mc.patient_id == patientId);
            var teethNumbers = new List<string> { "Общий" };

            if (card != null)
            {
                teethNumbers.AddRange(db.teeth
                    .Where(t => t.medical_card_id == card.id)
                    .Select(t => t.tooth_number)
                    .ToList());
            }

            treatments.Add(new TreatmentItem
            {
                TeethNumbers = teethNumbers,
                ToothNumber = "Общий",
                ServicesList = _allServices,
                Name = "",
                Price = 0m,
                Notes = ""
            });

            //dgTreatments.Items.Refresh();  // обновляем таблицу
        }

        // Удаление процедуры
        private void RemoveTreatment_Click(object sender, RoutedEventArgs e)
        {
            if (dgTreatments.SelectedItem is TreatmentItem selected)
            {
                treatments.Remove(selected);
                //dgTreatments.Items.Refresh();
            }
        }

        // Сохранение приёма
        private void SaveVisit_Click(object sender, RoutedEventArgs e)
        {
            if (dpVisitDate.SelectedDate == null)
            {
                MessageBox.Warning("Выберите дату приёма!", "Ошибка");
                return;
            }

            // Проверка всех процедур
            foreach (var t in treatments)
            {
                if (string.IsNullOrWhiteSpace(t.Name))
                    continue;

                if (t.ToothNumber == "Общий" || string.IsNullOrEmpty(t.ToothNumber))
                {
                    MessageBox.Warning("Для каждой процедуры нужно выбрать конкретный зуб (не 'Общий')!", "Ошибка");
                    return;
                }

                var tooth = db.teeth.FirstOrDefault(th => th.tooth_number == t.ToothNumber);
                if (tooth == null)
                {
                    MessageBox.Error($"Зуб {t.ToothNumber} не найден в базе!", "Ошибка");
                    return;
                }

                // tooth.id — точно int, не null
                int toothId = tooth.id;
            }

            try
            {
                if (!TimeSpan.TryParse(txtVisitTime.Text, out TimeSpan visitTime))
                {
                    MessageBox.Warning("Введите время в формате HH:mm!", "Ошибка");
                    return;
                }

                var visit = new visits
                {
                    patient_id = patientId,
                    doctor_id = doctorId,
                    visit_datetime = dpVisitDate.SelectedDate.Value + visitTime,
                    notes = txtVisitNotes.Text?.Trim()
                };

                db.visits.Add(visit);
                db.SaveChanges();

                foreach (var t in treatments)
                {
                    if (string.IsNullOrWhiteSpace(t.Name))
                        continue;

                    var tooth = db.teeth.FirstOrDefault(th => th.tooth_number == t.ToothNumber);
                    if (tooth == null) continue; 

                    var treatment = new treatments
                    {
                        visit_id = visit.id,
                        doctor_id = doctorId,      
                        tooth_id = tooth.id,   
                        name_ = t.Name.Trim(),
                        price = (int)Math.Round(t.Price), 
                        notes = t.Notes?.Trim()
                    };

                    db.treatments.Add(treatment);
                }

                db.SaveChanges();

                MessageBox.Information("Приём успешно добавлен", "Готово");
                Close();
            }
            catch (Exception ex)
            {
                string msg = ex.Message;
                if (ex.InnerException != null)
                    msg += "\n\nInner: " + ex.InnerException.Message;

                MessageBox.Error(msg, "Ошибка при сохранении приёма");
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }

    // Вспомогательный класс для строки процедуры
    public class TreatmentItem : System.ComponentModel.INotifyPropertyChanged
    {
        public List<string> TeethNumbers { get; set; }
        public string ToothNumber { get; set; }
        public List<services> ServicesList { get; set; }
        public string Notes { get; set; }

        private services _selectedService;
        public services SelectedService
        {
            get => _selectedService;
            set
            {
                _selectedService = value;
                Price = value?.price ?? 0m;
                Name = value?.name ?? "";
                OnPropertyChanged(nameof(SelectedService));
                OnPropertyChanged(nameof(Price));
            }
        }

        public string Name { get; set; }
        public decimal Price { get; set; }

        public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(name));
    }
}

