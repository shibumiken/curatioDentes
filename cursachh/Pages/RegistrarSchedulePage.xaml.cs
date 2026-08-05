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
    public partial class RegistrarSchedulePage : Page
    {
        private DateTime _currentDate = DateTime.Today;
        private bool _isDayView = true;
        private int? _selectedDoctorId = null;

        public RegistrarSchedulePage()
        {
            InitializeComponent();
            LoadDoctors();
        }

        // ── Загрузка списка врачей ────────────────────────────────
        private void LoadDoctors()
        {
            using (var db = new Entities())
            {
                var doctors = db.doctors.ToList();
                cbDoctors.ItemsSource = doctors;

                if (doctors.Any())
                {
                    cbDoctors.SelectedIndex = 0;
                    _selectedDoctorId = doctors[0].id;
                }
            }
        }

        private void CbDoctors_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cbDoctors.SelectedItem is doctors selected)
            {
                _selectedDoctorId = selected.id;
                RenderSchedule();
            }
        }

        // ── Навигация ──────────────────────────────────────────────
        private void BtnPrev_Click(object sender, RoutedEventArgs e)
        {
            _currentDate = _isDayView ? _currentDate.AddDays(-1) : _currentDate.AddDays(-7);
            RenderSchedule();
        }

        private void BtnNext_Click(object sender, RoutedEventArgs e)
        {
            _currentDate = _isDayView ? _currentDate.AddDays(1) : _currentDate.AddDays(7);
            RenderSchedule();
        }

        private void BtnToday_Click(object sender, RoutedEventArgs e)
        {
            _currentDate = DateTime.Today;
            RenderSchedule();
        }

        private void BtnDayView_Click(object sender, RoutedEventArgs e)
        {
            _isDayView = true;
            btnDayView.Appearance = Wpf.Ui.Controls.ControlAppearance.Primary;
            btnWeekView.Appearance = Wpf.Ui.Controls.ControlAppearance.Secondary;
            RenderSchedule();
        }

        private void BtnWeekView_Click(object sender, RoutedEventArgs e)
        {
            _isDayView = false;
            btnDayView.Appearance = Wpf.Ui.Controls.ControlAppearance.Secondary;
            btnWeekView.Appearance = Wpf.Ui.Controls.ControlAppearance.Primary;
            RenderSchedule();
        }

        private void BtnAddVisit_Click(object sender, RoutedEventArgs e)
        {
            if (_selectedDoctorId == null)
            {
                MessageBox.Warning("Выберите врача!", "Ошибка");
                return;
            }

            var addWindow = new AddVisitByRegistrarWindow(_selectedDoctorId.Value, _currentDate);
            addWindow.Owner = Window.GetWindow(this);
            addWindow.ShowDialog();
            RenderSchedule();
        }

        // ── Основной рендер ────────────────────────────────────────
        private void RenderSchedule()
        {
            if (_selectedDoctorId == null)
            {
                var msg = new TextBlock
                {
                    Text = "⚠ Выберите врача, чтобы посмотреть его расписание.",
                    FontSize = 14,
                    Foreground = Brushes.OrangeRed,
                    Margin = new Thickness(20),
                    TextWrapping = TextWrapping.Wrap
                };
                scheduleGrid.ColumnDefinitions.Add(new ColumnDefinition());
                scheduleGrid.RowDefinitions.Add(new RowDefinition());
                Grid.SetRow(msg, 0); Grid.SetColumn(msg, 0);
                scheduleGrid.Children.Add(msg);
                return;
            }

            scheduleGrid.Children.Clear();
            scheduleGrid.ColumnDefinitions.Clear();
            scheduleGrid.RowDefinitions.Clear();

            if (_isDayView)
                RenderDayView(_currentDate);
            else
                RenderWeekView();
        }

        // ── Вид: День (КОПИРУЕМ ИЗ ShedulePage, но для выбранного врача) ─────
        private void RenderDayView(DateTime date)
        {
            txtCurrentPeriod.Text = date.ToString("dddd, d MMMM yyyy",
                new System.Globalization.CultureInfo("ru-RU"));

            var slots = GenerateSlots(date);

            using (var db = new Entities())
            {
                var start = date.Date;
                var end = start.AddDays(1);

                var visits = db.visits
                    .Where(v => v.doctor_id == _selectedDoctorId &&
                                v.visit_datetime >= start &&
                                v.visit_datetime < end)
                    .ToList();

                scheduleGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
                scheduleGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                for (int i = 0; i < slots.Count; i++)
                {
                    scheduleGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(52) });

                    var timeLabel = new TextBlock
                    {
                        Text = slots[i].ToString("HH:mm"),
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(0, 0, 8, 0),
                        Foreground = Brushes.Gray,
                        FontSize = 13
                    };
                    Grid.SetRow(timeLabel, i);
                    Grid.SetColumn(timeLabel, 0);
                    scheduleGrid.Children.Add(timeLabel);

                    var visit = visits.FirstOrDefault(v =>
                        v.visit_datetime.Hour == slots[i].Hour &&
                        v.visit_datetime.Minute == slots[i].Minute);

                    var slotBorder = CreateSlotBorder(visit, db, slots[i]);
                    Grid.SetRow(slotBorder, i);
                    Grid.SetColumn(slotBorder, 1);
                    scheduleGrid.Children.Add(slotBorder);
                }
            }
        }

        // ── Вид: Неделя (аналогично) ──────────────────────────────
        private void RenderWeekView()
        {
            int diff = ((int)_currentDate.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
            DateTime weekStart = _currentDate.AddDays(-diff);
            DateTime weekEnd = weekStart.AddDays(6);

            txtCurrentPeriod.Text = $"{weekStart:d MMMM} — {weekEnd:d MMMM yyyy}";

            var slots = GenerateSlots(weekStart);

            scheduleGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });
            for (int d = 0; d < 7; d++)
                scheduleGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            scheduleGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(36) });
            string[] dayNames = { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Вс" };

            for (int d = 0; d < 7; d++)
            {
                DateTime day = weekStart.AddDays(d);
                bool isToday = day.Date == DateTime.Today;

                var header = new TextBlock
                {
                    Text = $"{dayNames[d]}\n{day:dd.MM}",
                    TextAlignment = TextAlignment.Center,
                    FontWeight = isToday ? FontWeights.Bold : FontWeights.Normal,
                    Foreground = isToday ? new SolidColorBrush(Color.FromRgb(33, 150, 243)) : Brushes.Black,
                    FontSize = 12
                };
                Grid.SetRow(header, 0);
                Grid.SetColumn(header, d + 1);
                scheduleGrid.Children.Add(header);
            }

            using (var db = new Entities())
            {
                var start = weekStart.Date;
                var end = weekEnd.AddDays(1).Date;
                var visits = db.visits
                    .Where(v => v.doctor_id == _selectedDoctorId &&
                                v.visit_datetime >= start &&
                                v.visit_datetime < end)
                    .ToList();

                for (int i = 0; i < slots.Count; i++)
                {
                    scheduleGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) });
                    int row = i + 1;

                    var timeLabel = new TextBlock
                    {
                        Text = slots[i].ToString("HH:mm"),
                        VerticalAlignment = VerticalAlignment.Center,
                        Foreground = Brushes.Gray,
                        FontSize = 11,
                        Margin = new Thickness(0, 0, 4, 0)
                    };
                    Grid.SetRow(timeLabel, row);
                    Grid.SetColumn(timeLabel, 0);
                    scheduleGrid.Children.Add(timeLabel);

                    for (int d = 0; d < 7; d++)
                    {
                        DateTime day = weekStart.AddDays(d);
                        var visit = visits.FirstOrDefault(v =>
                            v.visit_datetime.Date == day.Date &&
                            v.visit_datetime.Hour == slots[i].Hour &&
                            v.visit_datetime.Minute == slots[i].Minute);

                        var slotBorder = CreateSlotBorder(visit, db, day.Date + slots[i].TimeOfDay);
                        Grid.SetRow(slotBorder, row);
                        Grid.SetColumn(slotBorder, d + 1);
                        scheduleGrid.Children.Add(slotBorder);
                    }
                }
            }
        }

        // ── Создание карточки слота ────────────────────────────────
        private Border CreateSlotBorder(visits visit, Entities db, DateTime slotTime)
        {
            var border = new Border
            {
                Margin = new Thickness(2),
                CornerRadius = new CornerRadius(6),
                Cursor = System.Windows.Input.Cursors.Hand,
                Background = Brushes.Transparent
            };

            if (visit == null)
            {
                border.Background = new SolidColorBrush(Color.FromArgb(30, 0, 0, 0));
                border.Child = new TextBlock
                {
                    Text = "",
                    VerticalAlignment = VerticalAlignment.Center,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    Foreground = Brushes.Gray,
                    FontSize = 11,
                    IsHitTestVisible = false
                };

                border.MouseLeftButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    if (_selectedDoctorId == null) return;

                    var addWindow = new AddVisitByRegistrarWindow(_selectedDoctorId.Value, slotTime);
                    addWindow.Owner = Window.GetWindow(this);
                    addWindow.ShowDialog();
                    RenderSchedule();
                };
            }
            else
            {
                int visitId = visit.id;
                string status = visit.status_ ?? "запланирован";
                bool isConfirmed = visit.is_confirmed ?? true;

                var patient = db.patients.FirstOrDefault(p => p.id == visit.patient_id);
                string patientName = patient?.name_ ?? "Пациент";

                border.Background = GetStatusBrush(status);

                var panel = new StackPanel { Margin = new Thickness(6, 4, 6, 4), IsHitTestVisible = false };
                panel.Children.Add(new TextBlock
                {
                    Text = patientName,
                    FontWeight = FontWeights.SemiBold,
                    FontSize = 12,
                    Foreground = Brushes.White,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    IsHitTestVisible = false
                });
                panel.Children.Add(new TextBlock
                {
                    Text = isConfirmed ? status : "⚠ ждёт подтверждения",
                    FontSize = 10,
                    Foreground = new SolidColorBrush(Color.FromArgb(200, 255, 255, 255)),
                    IsHitTestVisible = false
                });
                border.Child = panel;

                border.MouseRightButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    using (var freshDb = new Entities())
                    {
                        var freshVisit = freshDb.visits.Find(visitId);
                        if (freshVisit != null)
                            OpenVisitActions(freshVisit);
                    }
                };
            }

            return border;
        }

        // ── Контекстное меню (для регистратора) ────────────────────
        private void OpenVisitActions(visits visit)
        {
            var menu = new ContextMenu();

            var statusInfo = new MenuItem
            {
                Header = $"📋 Статус: {visit.status_ ?? "не указан"}",
                IsEnabled = false
            };
            menu.Items.Add(statusInfo);
            menu.Items.Add(new Separator());

            // Подтвердить запись врача (если не подтверждена)
            bool isConfirmed = visit.is_confirmed ?? false;
            if (!isConfirmed)
            {
                var confirmItem = new MenuItem { Header = "✅ Подтвердить запись" };
                confirmItem.Click += (s, e) =>
                {
                    using (var db = new Entities())
                    {
                        var v = db.visits.Find(visit.id);
                        if (v != null)
                        {
                            v.is_confirmed = true;
                            db.SaveChanges();
                        }
                    }
                    RenderSchedule();
                };
                menu.Items.Add(confirmItem);
                menu.Items.Add(new Separator());
            }

            // Отметить как пришёл/не пришёл
            if (visit.status_ == "запланирован" || visit.status_ == null)
            {
                var markArrived = new MenuItem { Header = "✓ Отметить как пришёл" };
                markArrived.Click += (s, e) =>
                {
                    using (var db = new Entities())
                    {
                        var v = db.visits.Find(visit.id);
                        v.status_ = "пришёл";
                        db.SaveChanges();
                    }
                    RenderSchedule();
                };
                menu.Items.Add(markArrived);

                var markNotCome = new MenuItem { Header = "✗ Не пришёл" };
                markNotCome.Click += (s, e) =>
                {
                    using (var db = new Entities())
                    {
                        var v = db.visits.Find(visit.id);
                        v.status_ = "не пришёл";
                        db.SaveChanges();
                    }
                    RenderSchedule();
                };
                menu.Items.Add(markNotCome);
            }

            // Отменить запись
            if (visit.status_ != "завершён" && visit.status_ != "идёт приём")
            {
                menu.Items.Add(new Separator());
                var cancelItem = new MenuItem { Header = "🗑️ Отменить запись" };
                cancelItem.Click += (s, e) =>
                {
                    var result = System.Windows.MessageBox.Show(
                        "Удалить эту запись?",
                        "Подтверждение",
                        MessageBoxButton.YesNo);

                    if (result == MessageBoxResult.Yes)
                    {
                        using (var db = new Entities())
                        {
                            var v = db.visits.Find(visit.id);
                            db.visits.Remove(v);
                            db.SaveChanges();
                        }
                        RenderSchedule();
                    }
                };
                menu.Items.Add(cancelItem);
            }

            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
            menu.PlacementTarget = Window.GetWindow(this);
            menu.IsOpen = true;
        }

        // ── Вспомогательные ───────────────────────────────────────
        private List<DateTime> GenerateSlots(DateTime date)
        {
            var slots = new List<DateTime>();
            var start = date.Date.AddHours(8);
            var end = date.Date.AddHours(20);
            while (start < end)
            {
                slots.Add(start);
                start = start.AddMinutes(60);
            }
            return slots;
        }

        private Brush GetStatusBrush(string status)
        {
            switch (status)
            {
                case "пришёл": return new SolidColorBrush(Color.FromRgb(76, 175, 80));
                case "идёт приём": return new SolidColorBrush(Color.FromRgb(33, 150, 243));
                case "завершён": return new SolidColorBrush(Color.FromRgb(156, 39, 176));
                case "не пришёл": return new SolidColorBrush(Color.FromRgb(255, 152, 0));
                default: return new SolidColorBrush(Color.FromRgb(158, 158, 158));
            }
        }
    }
}
