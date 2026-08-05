using DocumentFormat.OpenXml.Drawing.Charts;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

    namespace cursachh.Pages
    {
        public partial class ReportsPage : Page
        {
            private bool _isInitializing = true; 

            public ReportsPage()
            {
                InitializeComponent();
                LoadYears();
                _isInitializing = false;
                PopulatePeriodComboBox(); // Инициализирует и вызовет RefreshData
            }

            private void LoadYears()
            {
                using (var db = new Entities())
                {
                    // Достаем из базы только те года, в которых реально есть счета
                    var availableYears = db.bills
                        .Select(b => b.created_at.Year)
                        .Distinct()
                        .OrderByDescending(y => y)
                        .ToList();

                    // Если база вообще пустая, добавим текущий год как заглушку
                    if (!availableYears.Any())
                    {
                        availableYears.Add(DateTime.Now.Year);
                    }

                    cbYear.ItemsSource = availableYears;

                    // Автоматически выбираем самый свежий год, за который есть данные в БД
                    cbYear.SelectedIndex = 0;
                }
            }

            private void PopulatePeriodComboBox()
            {
                if (_isInitializing || cbFilterType.SelectedItem == null || cbPeriod == null) return;

                string periodType = (cbFilterType.SelectedItem as ComboBoxItem).Content.ToString();

                cbPeriod.SelectionChanged -= Filter_Changed;
                cbPeriod.ItemsSource = null;

                if (periodType == "По кварталам")
                {
                    cbPeriod.Visibility = Visibility.Visible;
                    cbPeriod.ItemsSource = new List<string> { "1 квартал", "2 квартал", "3 квартал", "4 квартал" };
                    cbPeriod.SelectedIndex = 0;
                }
                else if (periodType == "По месяцам")
                {
                    cbPeriod.Visibility = Visibility.Visible;
                    cbPeriod.ItemsSource = new List<string> { "Январь", "Февраль", "Март", "Апрель", "Май", "Июнь", "Июль", "Август", "Сентябрь", "Октябрь", "Ноябрь", "Декабрь" };
                    cbPeriod.SelectedIndex = 0;
                }
                else // "За год"
                {
                    cbPeriod.Visibility = Visibility.Collapsed;
                }

                cbPeriod.SelectionChanged += Filter_Changed;

                // Принудительно рассчитываем данные
                RefreshData();
            }

            private void RefreshData()
            {
                if (_isInitializing || cbYear.SelectedItem == null || cbFilterType.SelectedItem == null) return;

                int year = (int)cbYear.SelectedItem;
                string filterType = (cbFilterType.SelectedItem as ComboBoxItem).Content.ToString();
                string selectedPeriod = cbPeriod.SelectedItem as string;

                using (var db = new Entities())
                {
                    // Базовый фильтр по году
                    var query = db.bills.Where(b => b.created_at.Year == year);

                    // Фильтрация по кварталам
                    if (filterType == "По кварталам" && !string.IsNullOrEmpty(selectedPeriod))
                    {
                        int quarter = int.Parse(selectedPeriod.Split(' ')[0]);
                        int startMonth = (quarter - 1) * 3 + 1;
                        int endMonth = startMonth + 2;
                        query = query.Where(b => b.created_at.Month >= startMonth && b.created_at.Month <= endMonth);
                    }
                    // Фильтрация по месяцам
                    else if (filterType == "По месяцам" && !string.IsNullOrEmpty(selectedPeriod))
                    {
                        int month = GetMonthNumber(selectedPeriod);
                        query = query.Where(b => b.created_at.Month == month);
                    }

                    var filteredBills = query.ToList();

                    var paidBills = filteredBills
                        .Where(b => b.status_ != null && b.status_.Equals("Оплачен", StringComparison.OrdinalIgnoreCase))
                        .ToList();

                    // Считаем показатели
                    decimal totalRevenue = paidBills.Sum(b => (decimal)b.total_amount);
                    decimal taxes = totalRevenue * 0.06m;
                    decimal netProfit = totalRevenue - taxes;

                    // Обновляем UI карточек
                    txtTotalRevenue.Text = $"{totalRevenue:N0} руб.";
                    txtTaxes.Text = $"{taxes:N0} руб.";
                    txtNetProfit.Text = $"{netProfit:N0} руб.";

                    // Обновляем прогресс-бар
                    double progress = (double)(totalRevenue / 1000000m * 100);
                    progressRevenue.Value = Math.Min(progress, 100);

                    // ПОСТРОЕНИЕ ТАБЛИЦЫ: Доходность по специалистам
                    var doctorsList = db.doctors.ToList();

                    var doctorStats = paidBills
                        .GroupBy(b => b.doctor_id)
                        .Select(g => {
                            var doctor = doctorsList.FirstOrDefault(d => d.id == g.Key);
                            return new DoctorRevenueRow
                            {
                                DoctorId = g.Key,
                                DoctorName = doctor?.name_ ?? "Неизвестный врач",
                                Speciality = doctor?.speciality ?? "-",
                                VisitsCount = g.Count(),
                                TotalRevenue = g.Sum(b => (decimal)b.total_amount)
                            };
                        })
                        .OrderByDescending(s => s.TotalRevenue)
                        .ToList();

                    dgDoctorsRevenue.ItemsSource = doctorStats;
                }
            }

            private int GetMonthNumber(string monthName)
            {
                switch (monthName)
                {
                    case "Январь": return 1;
                    case "Февраль": return 2;
                    case "Март": return 3;
                    case "Апрель": return 4;
                    case "Май": return 5;
                    case "Июнь": return 6;
                    case "Июль": return 7;
                    case "Август": return 8;
                    case "Сентябрь": return 9;
                    case "Октябрь": return 10;
                    case "Ноябрь": return 11;
                    case "Декабрь": return 12;
                    default: return 0;
                }
            }

            private void Filter_Changed(object sender, SelectionChangedEventArgs e)
            {
                RefreshData();
            }

            private void FilterType_Changed(object sender, SelectionChangedEventArgs e)
            {
                PopulatePeriodComboBox();
            }

            public class DoctorRevenueRow
            {
                public int DoctorId { get; set; }
                public string DoctorName { get; set; }
                public string Speciality { get; set; }
                public int VisitsCount { get; set; }
                public decimal TotalRevenue { get; set; }
            }

            private void dgDoctorsRevenue_SelectionChanged(object sender, SelectionChangedEventArgs e) { }
        }
    }
