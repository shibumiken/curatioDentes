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
    public partial class CashierPage : Page
    {
        public CashierPage()
        {
            InitializeComponent();
            // По умолчанию показываем текущий месяц
            dpFrom.SelectedDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            dpTo.SelectedDate = DateTime.Today;
            this.Loaded += (s, e) => LoadBills();
        }

        // ── Загрузка и фильтрация ─────────────────────────────────
        private void LoadBills()
        {
            using (var db = new Entities())
            {
                var query = db.bills
                    .Include("visits")
                    .Include("patients")
                    .Include("doctors")
                    .AsQueryable();

                // Фильтр по статусу
                string statusFilter = (cbStatusFilter.SelectedItem as ComboBoxItem)?.Content?.ToString();
                if (statusFilter != "Все" && !string.IsNullOrEmpty(statusFilter))
                    query = query.Where(b => b.status_ == statusFilter);

                // Фильтр по дате
                //if (dpFrom.SelectedDate.HasValue)
                //{
                //    var from = dpFrom.SelectedDate.Value.Date;
                //    query = query.Where(b => b.created_at >= from);
                //}
                //if (dpTo.SelectedDate.HasValue)
                //{
                //    var to = dpTo.SelectedDate.Value.Date.AddDays(1);
                //    query = query.Where(b => b.created_at < to);
                //}

                DateTime? fromDate = dpFrom.SelectedDate.HasValue
                    ? dpFrom.SelectedDate.Value.Date
                    : (DateTime?)null;

                DateTime? toDate = dpTo.SelectedDate.HasValue
                    ? dpTo.SelectedDate.Value.Date.AddDays(1)
                    : (DateTime?)null;

                if (fromDate.HasValue)
                    query = query.Where(b => b.created_at >= fromDate.Value);

                if (toDate.HasValue)
                    query = query.Where(b => b.created_at < toDate.Value);

                var billsList = query.OrderByDescending(b => b.created_at).ToList();

                var rows = billsList.Select(b => new BillRow
                {
                    Id = b.id,
                    CreatedAtStr = b.created_at.ToString("dd.MM.yyyy HH:mm"),
                    PatientName = b.patients?.name_ ?? "—",
                    DoctorName = b.doctors?.name_ ?? "—",
                    TotalStr = $"{b.total_amount:N0} руб.",
                    Status = b.status_ ?? "новый",
                    StatusColor = GetStatusBrush(b.status_),
                    PaidAtStr = b.paid_at.HasValue
                                    ? b.paid_at.Value.ToString("dd.MM.yyyy HH:mm")
                                    : "—",
                    CanPay = b.status_ == "новый",
                    CanCancel = b.status_ == "новый"
                }).ToList();

                dgBills.ItemsSource = rows;

                // Итоги
                int paidTotal = billsList.Where(b => b.status_ == "оплачен").Sum(b => b.total_amount);
                int pendingTotal = billsList.Where(b => b.status_ == "новый").Sum(b => b.total_amount);

                txtBillCount.Text = $"Счетов: {billsList.Count}";
                txtPaidTotal.Text = $"{paidTotal:N0} руб.";
                txtPendingTotal.Text = $"{pendingTotal:N0} руб.";
            }
        }

        // ── Отметить оплаченным ───────────────────────────────────
        private void MarkPaid_Click(object sender, RoutedEventArgs e)
        {
            if (!((sender as System.Windows.Controls.Button)?.Tag is int billId)) return;

            var confirm = System.Windows.MessageBox.Show(
                "Отметить счёт как оплаченный?",
                "Подтверждение", MessageBoxButton.YesNo);
            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                using (var db = new Entities())
                {
                    var bill = db.bills.Find(billId);
                    if (bill == null) return;

                    bill.status_ = "оплачен";
                    bill.paid_at = DateTime.Now;
                    db.SaveChanges();
                }
                LoadBills();
            }
            catch (Exception ex)
            {
                MessageBox.Error($"Ошибка:\n{ex.Message}", "Ошибка");
            }
        }

        // ── Отменить счёт ────────────────────────────────────────
        private void MarkCancelled_Click(object sender, RoutedEventArgs e)
        {
            if (!((sender as System.Windows.Controls.Button)?.Tag is int billId)) return;

            var confirm = System.Windows.MessageBox.Show(
                "Отменить счёт? Это действие нельзя отменить.",
                "Подтверждение", MessageBoxButton.YesNo);
            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                using (var db = new Entities())
                {
                    var bill = db.bills.Find(billId);
                    if (bill == null) return;

                    bill.status_ = "отменён";
                    db.SaveChanges();
                }
                LoadBills();
            }
            catch (Exception ex)
            {
                MessageBox.Error($"Ошибка:\n{ex.Message}", "Ошибка");
            }
        }

        // ── Фильтры ───────────────────────────────────────────────
        private void Filter_Changed(object sender, SelectionChangedEventArgs e)
        {
            if (dpFrom == null || dpTo == null || cbStatusFilter == null) return;
            LoadBills();
        }

        private void ResetFilters_Click(object sender, RoutedEventArgs e)
        {
            cbStatusFilter.SelectedIndex = 0;
            dpFrom.SelectedDate = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            dpTo.SelectedDate = DateTime.Today;
            LoadBills();
        }

        // ── Вспомогательные ──────────────────────────────────────
        private Brush GetStatusBrush(string status)
        {
            switch (status)
            {
                case "оплачен": return new SolidColorBrush(Color.FromRgb(76, 175, 80));
                case "отменён": return new SolidColorBrush(Color.FromRgb(244, 67, 54));
                default: return new SolidColorBrush(Color.FromRgb(255, 152, 0));
            }
        }
    }

    public class BillRow
    {
        public int Id { get; set; }
        public string CreatedAtStr { get; set; }
        public string PatientName { get; set; }
        public string DoctorName { get; set; }
        public string TotalStr { get; set; }
        public string Status { get; set; }
        public Brush StatusColor { get; set; }
        public string PaidAtStr { get; set; }
        public bool CanPay { get; set; }
        public bool CanCancel { get; set; }
    }
}