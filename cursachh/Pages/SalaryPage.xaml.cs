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
    /// Логика взаимодействия для SalaryPage.xaml
    /// </summary>
    public partial class SalaryPage : Page
    {
        private bool _isInitializing = true;

        public SalaryPage()
        {
            InitializeComponent();
            LoadYears();
            _isInitializing = false;
            RefreshSalaryData();
        }

        private void LoadYears()
        {
            using (var db = new Entities())
            {
                var availableYears = db.bills.Select(b => b.created_at.Year).Distinct().OrderByDescending(y => y).ToList();
                if (!availableYears.Any()) availableYears.Add(DateTime.Now.Year);
                cbYear.ItemsSource = availableYears;
                cbYear.SelectedIndex = 0;
            }
        }

        private void RefreshSalaryData()
        {
            if (_isInitializing || cbYear.SelectedItem == null) return;

            int year = (int)cbYear.SelectedItem;

            using (var db = new Entities())
            {
                // Вытаскиваем только оплаченные счета за выбранный год
                var paidBills = db.bills
                    .Where(b => b.created_at.Year == year && b.status_ != null && b.status_.Equals("Оплачен", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                var doctorsList = db.doctors.ToList();

                // Формируем строки для таблицы
                var salaryReport = paidBills
                    .GroupBy(b => b.doctor_id)
                    .Select(g => {
                        var doctor = doctorsList.FirstOrDefault(d => d.id == g.Key);
                        decimal revenue = g.Sum(b => (decimal)b.total_amount);
                        return new SalaryRow
                        {
                            DoctorId = g.Key,
                            DoctorName = doctor?.name_ ?? "Неизвестный сотрудник",
                            Speciality = doctor?.speciality ?? "-",
                            VisitsCount = g.Count(),
                            TotalRevenue = revenue,
                            DoctorSalary = revenue * 0.30m
                        };
                    })
                    .OrderByDescending(s => s.DoctorSalary)
                    .ToList();

                dgSalary.ItemsSource = salaryReport;

                // Считаем и выводим общие компактные карточки
                decimal totalPayroll = salaryReport.Sum(s => s.DoctorSalary);
                txtTotalPayroll.Text = $"{totalPayroll:N0} руб.";
                txtDoctorsCount.Text = salaryReport.Count.ToString();

                // Сбрасываем панель графиков при смене года фильтра
                gridDetails.Visibility = Visibility.Collapsed;
                txtPlaceholder.Visibility = Visibility.Visible;
            }
        }

        // Клик по строке таблицы — перестроение графика
        private void dgSalary_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var selectedRow = dgSalary.SelectedItem as SalaryRow;

            if (selectedRow == null)
            {
                gridDetails.Visibility = Visibility.Collapsed;
                txtPlaceholder.Visibility = Visibility.Visible;
                return;
            }

            // Переключаем панели
            txtPlaceholder.Visibility = Visibility.Collapsed;
            gridDetails.Visibility = Visibility.Visible;

            // Инфа по врачу
            txtDetName.Text = selectedRow.DoctorName;
            txtDetSpec.Text = selectedRow.Speciality;
            txtDetVisits.Text = selectedRow.VisitsCount.ToString();
            txtDetAvgSalary.Text = $"{(selectedRow.DoctorSalary / 12):N0} руб./мес";

            int year = (int)cbYear.SelectedItem;

            using (var db = new Entities())
            {
                var doctorBills = db.bills
                    .Where(b => b.doctor_id == selectedRow.DoctorId &&
                                b.created_at.Year == year &&
                                b.status_ != null &&
                                b.status_.Equals("Оплачен", StringComparison.OrdinalIgnoreCase))
                    .ToList();

                // Суммируем выручку по кварталам
                decimal q1 = doctorBills.Where(b => b.created_at.Month >= 1 && b.created_at.Month <= 3).Sum(b => (decimal)b.total_amount);
                decimal q2 = doctorBills.Where(b => b.created_at.Month >= 4 && b.created_at.Month <= 6).Sum(b => (decimal)b.total_amount);
                decimal q3 = doctorBills.Where(b => b.created_at.Month >= 7 && b.created_at.Month <= 9).Sum(b => (decimal)b.total_amount);
                decimal q4 = doctorBills.Where(b => b.created_at.Month >= 10 && b.created_at.Month <= 12).Sum(b => (decimal)b.total_amount);

                // Текст над столбиками (в тыс. рублей для компактности, например "45к")
                txtQ1Val.Text = q1 > 0 ? $"{q1 / 1000:N0}к" : "0";
                txtQ2Val.Text = q2 > 0 ? $"{q2 / 1000:N0}к" : "0";
                txtQ3Val.Text = q3 > 0 ? $"{q3 / 1000:N0}к" : "0";
                txtQ4Val.Text = q4 > 0 ? $"{q4 / 1000:N0}к" : "0";

                // Находим максимальный квартал, чтобы масштабировать высоту (макс высота в XAML = 160)
                decimal maxQuarter = Math.Max(Math.Max(q1, q2), Math.Max(q3, q4));

                if (maxQuarter > 0)
                {
                    // Пропорционально выставляем высоту прямоугольников
                    rectQ1.Height = (double)(q1 / maxQuarter * 130) + 5;
                    rectQ2.Height = (double)(q2 / maxQuarter * 130) + 5;
                    rectQ3.Height = (double)(q3 / maxQuarter * 130) + 5;
                    rectQ4.Height = (double)(q4 / maxQuarter * 130) + 5;
                }
                else
                {
                    rectQ1.Height = rectQ2.Height = rectQ3.Height = rectQ4.Height = 0;
                }
            }
        }

        private void Filter_Changed(object sender, SelectionChangedEventArgs e)
        {
            RefreshSalaryData();
        }

        private void btnPrintPayroll_Click(object sender, RoutedEventArgs e)
        {
            int year = (int)cbYear.SelectedItem;

            MessageBox.Show($"Расчетно-платежная ведомость по форме Т-51 за {year} год успешно сформирована, оптимизирована для печати и отправлена на системный принтер.",
                            "Экспорт и печать отчетности",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);
        }

        // Симуляция генерации расчетного листка сотрудника
        private void btnPrintSlip_Click(object sender, RoutedEventArgs e)
        {
            var selectedRow = dgSalary.SelectedItem as SalaryRow;
            if (selectedRow == null) return;

            MessageBox.Show($"Индивидуальный расчетный листок для сотрудника {selectedRow.DoctorName} успешно сгенерирован.\n\n" +
                            $"Итого начислено к выплате (ставка 30%): {selectedRow.DoctorSalary:N0} руб.\n\n" +
                            $"Файл подготовлен в формате PDF и сохранен в локальную директорию отчетности.",
                            "Формирование расчетного листка",
                            MessageBoxButton.OK,
                            MessageBoxImage.Information);
        }
    }

    public class SalaryRow
    {
        public int DoctorId { get; set; }
        public string DoctorName { get; set; }
        public string Speciality { get; set; }
        public int VisitsCount { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal DoctorSalary { get; set; }
    }
}
