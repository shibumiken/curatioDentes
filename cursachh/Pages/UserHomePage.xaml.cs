using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using Wpf.Ui.Controls;
using Wpf.Ui.Violeta.Controls;
using Button = Wpf.Ui.Controls.Button;
using MessageBox = Wpf.Ui.Violeta.Controls.MessageBox;

namespace cursachh.Pages
{
    /// <summary>
    /// Логика взаимодействия для UserHomePage.xaml
    /// </summary>
    public partial class UserHomePage : Page
    {
        Entities entities = new Entities();


        public UserHomePage()
        {
            InitializeComponent();
            LoadPatientData();
        }

        private void LoadPatientData()
        {
            int userId = App.LoggedInUser.id;

            using (var freshDb = new Entities())
            {
                var patient = freshDb.patients.FirstOrDefault(p => p.user_id == userId);
                if (patient == null) { MessageBox.Error("Пациент не найден!", "Ошибка"); return; }

                var medicalCard = freshDb.medical_cards.FirstOrDefault(mc => mc.patient_id == patient.id);
                if (medicalCard == null) { MessageBox.Error("Медицинская карта не найдена!", "Ошибка"); return; }

                txtPatientName.Text = patient.name_ ?? "—";
                txtBirthDate.Text = patient.birth_date.ToShortDateString() ?? "—";
                txtEmail.Text = App.LoggedInUser.email ?? "—";

                var mainDoctor = freshDb.doctors.FirstOrDefault(d => d.id == medicalCard.doctor_id);
                txtDoctorName.Text = mainDoctor != null
                    ? $"{mainDoctor.name_} ({mainDoctor.speciality ?? "—"})"
                    : "Не назначен";

                var visits = freshDb.visits
                    .Where(v => v.patient_id == patient.id)
                    .OrderByDescending(v => v.visit_datetime)
                    .ToList();

                var displayList = new List<VisitRow>();
                foreach (var visit in visits)
                {
                    var visitDoctor = freshDb.doctors.FirstOrDefault(d => d.id == visit.doctor_id);
                    var treatmentNames = freshDb.treatments
                        .Where(t => t.visit_id == visit.id)
                        .Select(t => t.name_)
                        .ToList();

                    displayList.Add(new VisitRow
                    {
                        VisitId = visit.id,
                        VisitDate = visit.visit_datetime,
                        DoctorName = visitDoctor?.name_ ?? "—",
                        Notes = visit.notes ?? "—",
                        ProceduresStr = treatmentNames.Any() ? string.Join(",\n", treatmentNames) : "—"
                    });
                }

                Visits.ItemsSource = displayList;

                // Зубы тоже через свежий контекст
                var teethList = freshDb.teeth.Where(t => t.medical_card_id == medicalCard.id).ToList();
                LoadTeeth(teethList);
            }
        }

        private void LoadTeeth(List<teeth> teethList)
        {
            var teethButtons = new List<Wpf.Ui.Controls.Button>
            {
                btn11, btn12, btn13, btn14, btn15, btn16, btn17, btn18,
                btn21, btn22, btn23, btn24, btn25, btn26, btn27, btn28,
                btn31, btn32, btn33, btn34, btn35, btn36, btn37, btn38,
                btn41, btn42, btn43, btn44, btn45, btn46, btn47, btn48
            };

            foreach (var btn in teethButtons)
            {
                // Tag всегда остаётся строкой — номер зуба
                string toothNumber = btn.Content.ToString();
                btn.Tag = toothNumber;

                btn.Click -= Tooth_Click;
                btn.Click -= Tooth_null_Click;

                var tooth = teethList.FirstOrDefault(t => t.tooth_number == toothNumber);
                if (tooth != null)
                {
                    btn.Background = GetColorByStatus(tooth.status_);
                    btn.Click += Tooth_Click;
                }
                else
                {
                    btn.Background = Brushes.SlateGray;
                    btn.Click += Tooth_null_Click;
                }
            }
        }

        private void Tooth_Click(object sender, RoutedEventArgs e)
        {
            var btn = sender as Wpf.Ui.Controls.Button;
            if (btn == null) return;

            string toothNumber = btn.Tag as string ?? btn.Content.ToString();

            // Грузим свежие данные по номеру зуба
            using (var freshDb = new Entities())
            {
                int userId = App.LoggedInUser.id;
                var patient = freshDb.patients.FirstOrDefault(p => p.user_id == userId);
                if (patient == null) return;

                var card = freshDb.medical_cards.FirstOrDefault(mc => mc.patient_id == patient.id);
                if (card == null) return;

                var tooth = freshDb.teeth.FirstOrDefault(t => t.medical_card_id == card.id && t.tooth_number == toothNumber);
                if (tooth == null) return;

                string details = $"Зуб: {tooth.tooth_number}\n" +
                                 $"Статус: {tooth.status_ ?? "Не обследован"}\n" +
                                 $"Диагноз: {tooth.diagnosis ?? "—"}\n" +
                                 $"Заметки: {tooth.notes ?? "—"}\n" +
                                 $"Рентген: {(tooth.xray_image != null ? "Есть" : "Нет")}";

                MessageBox.Information(details, "Детали зуба");
            }
        }

        private void Visits_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (Visits.SelectedItem is VisitRow selectedVisit)
            {
                var detailsWindow = new VisitDetailsWindow(selectedVisit.VisitId);
                detailsWindow.Owner = Window.GetWindow(this);
                detailsWindow.ShowDialog();

                // После закрытия окна снимаем выделение, чтобы можно было кликнуть заново
                Visits.SelectedItem = null;
            }
        }

        private Brush GetColorByStatus(string status)
        {
            switch (status)
            {
                case "здоровый": return Brushes.LightGreen;
                case "требуется лечение": return Brushes.Orange;
                case "в процессе лечения": return Brushes.Yellow;
                case "требуется коронка": return Brushes.CornflowerBlue;
                case "лечение завершено": return Brushes.LightGray;
                case "удалён": return Brushes.IndianRed;
                default: return Brushes.SlateGray;
            }
        }

        private void Tooth_null_Click(object sender, RoutedEventArgs e)
        {
            Wpf.Ui.Controls.Button btn = sender as Wpf.Ui.Controls.Button;
            if (btn == null) return;

            string details = "Статус: Не обследован";

            MessageBox.Information(details, "Детали зуба");
        }
    }

    public class VisitRow
    {
        public int VisitId { get; set; }
        public DateTime? VisitDate { get; set; }
        public string DoctorName { get; set; }
        public string Notes { get; set; }
        public string ProceduresStr { get; set; }
    }

}


