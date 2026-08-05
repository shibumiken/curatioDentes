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
using Button = System.Windows.Controls.Button;

namespace cursachh.Pages
{
    public partial class ShedulePage : Page
    {
        private DateTime _currentDate = DateTime.Today;
        private bool _isDayView = true;

        public ShedulePage()
        {
            InitializeComponent();
            RenderSchedule();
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
            var addWindow = new AddVisitByDoctorWindow(_currentDate);
            addWindow.Owner = Window.GetWindow(this);
            addWindow.ShowDialog();
            RenderSchedule();
        }

        private void ScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            var scrollViewer = (ScrollViewer)sender;
            scrollViewer.ScrollToVerticalOffset(scrollViewer.VerticalOffset - e.Delta);
            e.Handled = true;
        }

        // ── Основной рендер ────────────────────────────────────────
        private void RenderSchedule()
        {
            scheduleGrid.Children.Clear();
            scheduleGrid.ColumnDefinitions.Clear();
            scheduleGrid.RowDefinitions.Clear();

            if (_isDayView)
                RenderDayView(_currentDate);
            else
                RenderWeekView();
        }

        // ── Вид: День ─────────────────────────────────────────────
        private void RenderDayView(DateTime date)
        {
            txtCurrentPeriod.Text = date.ToString("dddd, d MMMM yyyy",
                new System.Globalization.CultureInfo("ru-RU"));

            var doctor = GetCurrentDoctor();
            if (doctor == null)
            {
                var msg = new TextBlock
                {
                    Text = "⚠ Ваш профиль врача не найден в системе.\nОбратитесь к администратору.",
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

            // Временные слоты 8:00 — 19:00 по 30 минут
            var slots = GenerateSlots(date);

            using (var db = new Entities())
            {
                var start = date.Date;
                var end = start.AddDays(1);

                var visits = db.visits
                    .Where(v => v.doctor_id == doctor.id &&
                                v.visit_datetime >= start &&
                                v.visit_datetime < end)
                    .ToList();

                // Колонка времени + колонка слотов
                scheduleGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(70) });
                scheduleGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                for (int i = 0; i < slots.Count; i++)
                {
                    scheduleGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(52) });

                    // Время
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

                    // Ищем визит на этот слот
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

        // ── Вид: Неделя ───────────────────────────────────────────
        private void RenderWeekView()
        {
            // Начало недели — понедельник
            int diff = ((int)_currentDate.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
            DateTime weekStart = _currentDate.AddDays(-diff);
            DateTime weekEnd = weekStart.AddDays(6);

            txtCurrentPeriod.Text = $"{weekStart:d MMMM} — {weekEnd:d MMMM yyyy}";

            var doctor = GetCurrentDoctor();
            if (doctor == null) 
            {
                var msg = new TextBlock
                {
                    Text = "⚠ Ваш профиль врача не найден в системе.\nОбратитесь к администратору.",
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

            var slots = GenerateSlots(weekStart); // слоты времени

            // Заголовки дней
            scheduleGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) }); // время
            for (int d = 0; d < 7; d++)
                scheduleGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Строка заголовков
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
                    .Where(v => v.doctor_id == doctor.id &&
                                v.visit_datetime >= start &&
                                v.visit_datetime < end)
                    .ToList();

                for (int i = 0; i < slots.Count; i++)
                {
                    scheduleGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) });
                    int row = i + 1;

                    // Метка времени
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

                // Левый клик — добавить запись
                border.MouseLeftButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    var addWindow = new AddVisitByDoctorWindow(slotTime);
                    addWindow.Owner = Window.GetWindow(this);
                    addWindow.ShowDialog();
                    RenderSchedule();
                };

                // Правый клик — тоже можно оставить (опционально)
                border.MouseRightButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    var addWindow = new AddVisitByDoctorWindow(slotTime);
                    addWindow.Owner = Window.GetWindow(this);
                    addWindow.ShowDialog();
                    RenderSchedule();
                };
            }
            else
            {
                // Захватываем только примитивные значения — грузим свежий объект при клике
                int visitId = visit.id;
                int patientId = visit.patient_id;
                string status = visit.status_ ?? "запланирован";
                bool isConfirmed = visit.is_confirmed ?? true;

                var patient = db.patients.FirstOrDefault(p => p.id == patientId);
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

                // Левый клик — открыть окно приёма для редактирования/продолжения
                border.MouseLeftButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    using (var freshDb = new Entities())
                    {
                        var freshVisit = freshDb.visits.Find(visitId);
                        if (freshVisit == null) return;

                        var freshPatient = freshDb.patients.FirstOrDefault(p => p.id == freshVisit.patient_id);
                        var freshDoctor = freshDb.doctors.FirstOrDefault(d => d.user_id == App.LoggedInUser.id);
                        if (freshDoctor == null) return;

                        // Открываем AppointmentWindow напрямую для редактирования визита
                        var appointmentWindow = new AppointmentWindow(freshVisit.id, freshVisit.patient_id, freshDoctor.id);
                        appointmentWindow.Owner = Window.GetWindow(this);
                        appointmentWindow.ShowDialog();
                        RenderSchedule();
                    }
                };

                // Правый клик — контекстное меню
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

        // ── Действия при клике на визит ────────────────────────────
        private void OpenVisitActions(visits visit)
        {

            doctors doctor;
            using (var db = new Entities())
            {
                doctor = db.doctors.FirstOrDefault(d => d.user_id == App.LoggedInUser.id);
            }
            if (doctor == null)
            {
                System.Windows.MessageBox.Show("Врач не найден!", "Ошибка");
                return;
            }

            var menu = new ContextMenu();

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

            if (visit.status_ == "запланирован" || visit.status_ == "пришёл")
            {
                //var startItem = new MenuItem { Header = "▶ Начать приём" };

                bool confirmed = visit.is_confirmed ?? false;
                var startItem = new MenuItem
                {
                    Header = confirmed ? "▶ Начать приём" : "▶ Начать приём  ⚠ не подтверждена",
                    IsEnabled = confirmed
                };
                if (!confirmed)
                {
                    startItem.ToolTip = "Запись ещё не подтверждена регистратором";
                }
                startItem.Click += (s, e) =>
                {
                    using (var db = new Entities())
                    {
                        var v = db.visits.Find(visit.id);
                        v.status_ = "идёт приём";
                        db.SaveChanges();
                    }
                    var appointmentWindow = new AppointmentWindow(visit.id, visit.patient_id, doctor.id);
                    appointmentWindow.Owner = Window.GetWindow(this);
                    appointmentWindow.ShowDialog();
                    RenderSchedule();
                };
                menu.Items.Add(startItem);
            }

            if (visit.status_ == "идёт приём")
            {
                var continueItem = new MenuItem { Header = "▶ Продолжить приём" };
                continueItem.Click += (s, e) =>
                {
                    var appointmentWindow = new AppointmentWindow(visit.id, visit.patient_id, doctor.id);
                    appointmentWindow.Owner = Window.GetWindow(this);
                    appointmentWindow.ShowDialog();
                    RenderSchedule();
                };
                menu.Items.Add(continueItem);
            }

            if (menu.Items.Count == 0)
            {
                System.Windows.MessageBox.Show($"Меню пусто! Статус визита: {visit.status_}", "Отладка");
                return;
            }


            menu.Placement = System.Windows.Controls.Primitives.PlacementMode.MousePoint;
            menu.PlacementTarget = Window.GetWindow(this);
            menu.IsOpen = true;
        }

        // ── Вспомогательные ────────────────────────────────
        private doctors GetCurrentDoctor()
        {
            using (var db = new Entities())
            {
                return db.doctors.FirstOrDefault(d => d.user_id == App.LoggedInUser.id);
            }
        }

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
