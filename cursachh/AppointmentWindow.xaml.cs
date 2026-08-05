using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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
    public partial class AppointmentWindow : Window
    {
        private readonly int _visitId;
        private readonly int _patientId;
        private readonly int _doctorId;

        private ObservableCollection<PlanItem> _plan = new ObservableCollection<PlanItem>();

        public AppointmentWindow(int visitId, int patientId, int doctorId)
        {
            InitializeComponent();
            _visitId = visitId;
            _patientId = patientId;
            _doctorId = doctorId;

            dgPlan.ItemsSource = _plan;
            _plan.CollectionChanged += (s, e) => UpdateTotal();

            using (var db = new Entities())
            {
                var visit = db.visits.Find(visitId);
                if (visit?.status_ == "завершён")
                {
                    dgPlan.IsReadOnly = true;
                    btnAddService.IsEnabled = false;
                    btnDeleteService.IsEnabled = false;
                    btnSavePlan.IsEnabled = false;
                    btnClearPlan.IsEnabled = false;
                    gridSchemaDown.IsEnabled = false;
                    gridSchemaUp.IsEnabled = false;
                    btnFinishAppointment.IsEnabled = false;
                    btnFinishAppointment.Content = "Приём завершён";
                    txtProtocol.IsReadOnly = true;
                    MessageBox.Information("Этот приём уже завершён. Редактирование недоступно.", "Информация");
                }
            }

            LoadHeader();
            LoadTeeth();
            LoadPlan();
        }

        // ── Шапка ──────────────────────────────────────────────────────
        private void LoadHeader()
        {
            using (var db = new Entities())
            {
                var patient = db.patients.FirstOrDefault(p => p.id == _patientId);
                var visit = db.visits.FirstOrDefault(v => v.id == _visitId);

                txtPatientHeader.Text = patient?.name_ ?? "Пациент";
                txtVisitHeader.Text = visit != null
                    ? $"Приём: {visit.visit_datetime:dd.MM.yyyy HH:mm}"
                    : "Приём";

                if (visit != null)
                {
                    txtProtocol.Text = visit.protocol ?? "";
                    txtVisitNotes.Text = visit.notes ?? ""; 
                }
            }
        }

        // ── Зубная формула ──────────────────────────────────────────
        private void LoadTeeth()
        {
            var buttons = GetToothButtons();
            using (var db = new Entities())
            {
                var card = db.medical_cards.FirstOrDefault(mc => mc.patient_id == _patientId);
                var teethList = card != null
                    ? db.teeth.Where(t => t.medical_card_id == card.id).ToList()
                    : new List<teeth>();

                foreach (var btn in buttons)
                {
                    string num = btn.Content.ToString();
                    btn.Tag = num;
                    btn.Click -= Tooth_Click;
                    btn.Click += Tooth_Click;
                    var tooth = teethList.FirstOrDefault(t => t.tooth_number == num);
                    btn.Background = GetColorByStatus(tooth?.status_);
                }
            }
        }

        private void Tooth_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is Wpf.Ui.Controls.Button btn)) return;
            string toothNumber = btn.Tag as string ?? btn.Content.ToString();

            using (var db = new Entities())
            {
                var card = db.medical_cards.FirstOrDefault(mc => mc.patient_id == _patientId);
                if (card == null) { MessageBox.Error("Медкарта не найдена", "Ошибка"); return; }

                var tooth = db.teeth.FirstOrDefault(t => t.medical_card_id == card.id && t.tooth_number == toothNumber);
                if (tooth == null)
                {
                    tooth = new teeth
                    {
                        medical_card_id = card.id,
                        tooth_number = toothNumber,
                        status_ = null
                    };
                    db.teeth.Add(tooth);
                    db.SaveChanges();
                }

                var editWindow = new ToothEditWindow(tooth.id, _patientId, _doctorId);
                editWindow.Owner = this;
                editWindow.ShowDialog();
            }
            LoadTeeth();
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

        private List<Wpf.Ui.Controls.Button> GetToothButtons() => new List<Wpf.Ui.Controls.Button>
    {
        btn11, btn12, btn13, btn14, btn15, btn16, btn17, btn18,
        btn21, btn22, btn23, btn24, btn25, btn26, btn27, btn28,
        btn31, btn32, btn33, btn34, btn35, btn36, btn37, btn38,
        btn41, btn42, btn43, btn44, btn45, btn46, btn47, btn48
    };

        // ── План лечения —────────────────────────
        private void LoadPlan()
        {
            _plan.Clear();
            using (var db = new Entities())
            {
                // Сначала ищем план для текущего визита
                var currentPlan = db.treatment_plans
                    .Where(tp => tp.visit_id == _visitId)
                    .OrderBy(tp => tp.id)
                    .ToList();

                if (currentPlan.Any())
                {
                    // Есть сохранённый план — грузим его
                    foreach (var tp in currentPlan)
                    {
                        var item = new PlanItem
                        {
                            PlanId = tp.id,
                            ServiceId = tp.service_id,
                            ServiceName = tp.service_name,
                            ToothNumber = tp.tooth_number ?? "Общий",
                            Price = tp.price,
                            Notes = tp.notes ?? "",
                            DoToday = tp.is_done
                        };
                        item.PropertyChanged += (s, ev) =>
                        {
                            if (ev.PropertyName == nameof(PlanItem.DoToday)) UpdateTotal();
                        };
                        _plan.Add(item);
                    }
                }
                else
                {
                    // Плана нет — ищем предыдущий визит этого пациента
                    // берём только невыполненные услуги из него
                    var previousVisit = db.visits
                        .Where(v => v.patient_id == _patientId
                                 && v.id != _visitId
                                 && v.status_ == "завершён") // Ищем только среди закрытых
                        .OrderByDescending(v => v.visit_datetime)
                        .FirstOrDefault();

                    if (previousVisit != null)
                    {
                        var previousPlan = db.treatment_plans
                            .Where(tp => tp.visit_id == previousVisit.id && !tp.is_done)
                            .OrderBy(tp => tp.id)
                            .ToList();

                        if (previousPlan.Any())
                        {
                            // Спрашиваем врача — хочет ли он перенести невыполненные услуги
                            var confirm = System.Windows.MessageBox.Show(
                                $"В прошлом визите ({previousVisit.visit_datetime:dd.MM.yyyy}) " +
                                $"остались невыполненные услуги ({previousPlan.Count} шт.).\n\n" +
                                "Перенести их в план текущего приёма?",
                                "Перенос плана лечения",
                                MessageBoxButton.YesNo);

                            if (confirm == MessageBoxResult.Yes)
                            {
                                foreach (var tp in previousPlan)
                                {
                                    var item = new PlanItem
                                    {
                                        PlanId = null, // новая запись для текущего визита
                                        ServiceId = tp.service_id,
                                        ServiceName = tp.service_name,
                                        ToothNumber = tp.tooth_number ?? "Общий",
                                        Price = tp.price,
                                        Notes = tp.notes ?? "",
                                        DoToday = false
                                    };
                                    item.PropertyChanged += (s, ev) =>
                                    {
                                        if (ev.PropertyName == nameof(PlanItem.DoToday)) UpdateTotal();
                                    };
                                    _plan.Add(item);
                                }

                                // Сразу сохраняем перенесённый план в БД для текущего визита
                                SavePlanToDB(db);
                            }
                        }
                    }
                }
            }
            UpdateTotal();
        }

        // Сохранить текущий план в БД без диалогов
        private void SavePlanToDB(Entities db)
        {
            var old = db.treatment_plans.Where(tp => tp.visit_id == _visitId).ToList();
            foreach (var o in old) db.treatment_plans.Remove(o);

            foreach (var item in _plan)
            {
                db.treatment_plans.Add(new treatment_plans
                {
                    visit_id = _visitId,
                    service_id = item.ServiceId,
                    service_name = item.ServiceName,
                    tooth_number = item.ToothNumber,
                    price = item.Price,
                    notes = item.Notes?.Trim(),
                    is_done = item.DoToday,
                    created_at = DateTime.Now
                });
            }
            db.SaveChanges();
        }

        // ── Добавить услугу ─────────────────────────────────────────
        private void AddService_Click(object sender, RoutedEventArgs e)
        {
            using (var db = new Entities())
            {
                var services = db.services.OrderBy(s => s.name).ToList();
                if (!services.Any())
                {
                    MessageBox.Warning("Прейскурант пуст! Добавьте услуги в разделе Прейскурант.", "Нет услуг");
                    return;
                }

                var picker = new ServicePickerWindow(services);
                picker.Owner = this;
                if (picker.ShowDialog() == true && picker.SelectedService != null)
                {
                    var item = new PlanItem
                    {
                        PlanId = null,   // ещё не сохранён в БД
                        ServiceId = picker.SelectedService.Id,
                        ServiceName = picker.SelectedService.name,
                        Price = picker.SelectedService.price,
                        ToothNumber = "Общий",
                        Notes = "",
                        DoToday = false
                    };
                    item.PropertyChanged += (s, ev) =>
                    {
                        if (ev.PropertyName == nameof(PlanItem.DoToday)) UpdateTotal();
                    };
                    _plan.Add(item);
                    UpdateTotal();
                }
            }
        }

        // ── Удалить выбранное из списка (только из памяти) ─────────────
        private void RemoveService_Click(object sender, RoutedEventArgs e)
        {
            if (dgPlan.SelectedItem is PlanItem selected)
                _plan.Remove(selected);
        }

        // ── Сохранить план в БД (перезапись) ──────────────────────────
        private void SavePlan_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                using (var db = new Entities())
                {
                    SavePlanToDB(db);
                }
                LoadPlan();
                MessageBox.Information("План лечения сохранён!", "Готово");
            }
            catch (Exception ex)
            {
                MessageBox.Error($"Ошибка сохранения плана:\n{ex.Message}", "Ошибка");
            }
        }

        // ── Очистить план (удалить всё из БД и из памяти) ─────────────
        private void ClearPlan_Click(object sender, RoutedEventArgs e)
        {
            var confirm = MessageBox.Show(
                "Удалить весь план лечения для этого приёма?",
                "Подтверждение", MessageBoxButton.YesNo);
            if (confirm != MessageBoxResult.Yes) return;

            try
            {
                using (var db = new Entities())
                {
                    var old = db.treatment_plans.Where(tp => tp.visit_id == _visitId).ToList();
                    foreach (var o in old) db.treatment_plans.Remove(o);
                    db.SaveChanges();
                }
                _plan.Clear();
                UpdateTotal();
                MessageBox.Information("План лечения очищен.", "Готово");
            }
            catch (Exception ex)
            {
                MessageBox.Error($"Ошибка:\n{ex.Message}", "Ошибка");
            }
        }

        // ── Итого ──────────────────────────────────────────────────────
        private void UpdateTotal()
        {
            decimal total = _plan.Where(p => p.DoToday).Sum(p => p.Price);
            txtTotal.Text = $"{total:N0} руб.";
        }

        // ── Протокол ───────────────────────────────────────────────────
        private void GenerateProtocol_Click(object sender, RoutedEventArgs e)
        {
            using (var db = new Entities())
            {
                var patient = db.patients.FirstOrDefault(p => p.id == _patientId);
                var doctor = db.doctors.FirstOrDefault(d => d.id == _doctorId);
                var card = db.medical_cards.FirstOrDefault(mc => mc.patient_id == _patientId);

                var problemTeeth = card != null
                    ? db.teeth.Where(t => t.medical_card_id == card.id &&
                                          t.status_ != "здоровый" &&
                                          t.status_ != "лечение завершено" &&
                                          t.status_ != null).ToList()
                    : new List<teeth>();

                string teethInfo = problemTeeth.Any()
                    ? string.Join(", ", problemTeeth.Select(t =>
                        $"зуб {t.tooth_number} ({t.status_}{(string.IsNullOrEmpty(t.diagnosis) ? "" : $", {t.diagnosis}")})"))
                    : "патологий не выявлено";

                var todayServices = _plan.Where(p => p.DoToday).ToList();
                string servicesInfo = todayServices.Any()
                    ? string.Join(", ", todayServices.Select(p => $"{p.ServiceName} (зуб {p.ToothNumber})"))
                    : "процедуры не назначены";

                decimal total = todayServices.Sum(p => p.Price);

                txtProtocol.Text =
                    $"ПРОТОКОЛ ПРИЁМА\n" +
                    $"Дата: {DateTime.Now:dd.MM.yyyy HH:mm}\n" +
                    $"Пациент: {patient?.name_ ?? "—"}\n" +
                    $"Врач: {doctor?.name_ ?? "—"} ({doctor?.speciality ?? "—"})\n\n" +
                    $"ОСМОТР:\nПри осмотре выявлено: {teethInfo}.\n\n" +
                    $"ВЫПОЛНЕННЫЕ ПРОЦЕДУРЫ:\n{servicesInfo}.\n\n" +
                    $"Общие заметки: {card?.notes ?? "—"}\n\n" +
                    $"ИТОГО К ОПЛАТЕ: {total:N0} руб.\n\n" +
                    $"Подпись врача: _______________________";
            }
        }

        // ── Завершить приём ────────────────────────────────────────────
        private void FinishAppointment_Click(object sender, RoutedEventArgs e)
        {
            var todayItems = _plan.Where(p => p.DoToday).ToList();
            if (!todayItems.Any())
            {
                var confirm = System.Windows.MessageBox.Show(
                    "Не выбрано ни одной процедуры. Всё равно завершить приём?",
                    "Подтверждение", MessageBoxButton.YesNo);
                if (confirm != MessageBoxResult.Yes) return;
            }

            try
            {
                using (var db = new Entities())
                {
                    SavePlanToDB(db);
                    var visit = db.visits.Find(_visitId);
                    if (visit == null) { MessageBox.Error("Визит не найден", "Ошибка"); return; }

                    var card = db.medical_cards.FirstOrDefault(mc => mc.patient_id == _patientId);
                    if (card == null) { MessageBox.Error("Медкарта не найдена", "Ошибка"); return; }

                    var allTeeth = db.teeth.Where(t => t.medical_card_id == card.id).ToList();

                    // Проверка необследованных зубов
                    var missingTeeth = todayItems
                        .Where(item => item.ToothNumber != "Общий")
                        .Where(item => !allTeeth.Any(t => t.tooth_number == item.ToothNumber))
                        .Select(item => $"• Зуб {item.ToothNumber}: услуга '{item.ServiceName}'")
                        .ToList();

                    if (missingTeeth.Any())
                    {
                        MessageBox.Error(
                            "❌ НЕВОЗМОЖНО ЗАВЕРШИТЬ ПРИЁМ!\n\n" +
                            "Следующие услуги назначены на необследованные зубы:\n\n" +
                            string.Join("\n", missingTeeth) + "\n\n" +
                            "═══ РЕШЕНИЕ ═══\n" +
                            "1. Нажмите на нужный зуб в зубной формуле\n" +
                            "2. Обследуйте его (выберите статус и диагноз)\n" +
                            "3. ИЛИ удалите эти услуги из плана лечения",
                            "Завершение приёма невозможно");
                        return;
                    }

                    // Обновляем is_done в treatment_plans
                    var planItems = db.treatment_plans
                        .Where(tp => tp.visit_id == _visitId)
                        .ToList();

                    foreach (var tp in planItems)
                    {
                        var memItem = _plan.FirstOrDefault(p => p.PlanId == tp.id);
                        if (memItem != null)
                            tp.is_done = memItem.DoToday;
                    }

                    // Treatments — как раньше (для счёта/истории)
                    var oldTreatments = db.treatments.Where(t => t.visit_id == _visitId).ToList();
                    foreach (var ot in oldTreatments) db.treatments.Remove(ot);

                    foreach (var item in todayItems)
                    {
                        int? toothId = null;
                        if (item.ToothNumber != "Общий")
                        {
                            var tooth = allTeeth.First(t => t.tooth_number == item.ToothNumber);
                            toothId = tooth.id;
                        }

                        db.treatments.Add(new treatments
                        {
                            visit_id = _visitId,
                            doctor_id = _doctorId,
                            tooth_id = toothId,
                            name_ = item.ServiceName,
                            price = item.Price,
                            notes = item.Notes?.Trim()
                        });
                    }

                    visit.status_ = "завершён";
                    visit.protocol = txtProtocol.Text;
                    visit.notes = txtVisitNotes.Text;

                    db.SaveChanges();
                }

                MessageBox.Information("Приём завершён! Счёт передан на кассу.", "Готово");
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Error($"Ошибка:\n{ex.Message}\n\n{ex.InnerException?.Message}", "Ошибка");
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e) => Close();

        private void GenerateBill_Click(object sender, RoutedEventArgs e)
        {
            var doneItems = _plan.Where(p => p.DoToday).ToList();
            if (!doneItems.Any())
            {
                MessageBox.Warning("Нет выполненных услуг для формирования счёта.", "Пусто");
                return;
            }

            string fullPath = "";

            try
            {
                using (var db = new Entities())
                {
                    var patient = db.patients.FirstOrDefault(p => p.id == _patientId);
                    var doctor = db.doctors.FirstOrDefault(d => d.id == _doctorId);
                    var visit = db.visits.Find(_visitId);

                    decimal total = doneItems.Sum(i => i.Price);

                    // ── Генерация docx ────────────────────────────────────
                    string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                    string fileName = $"Счёт_{patient?.name_?.Replace(" ", "_")}_{DateTime.Now:yyyy-MM-dd_HH-mm}.docx";
                    fullPath = System.IO.Path.Combine(desktopPath, fileName);

                    using (var wordDoc = DocumentFormat.OpenXml.Packaging.WordprocessingDocument.Create(
                        fullPath, DocumentFormat.OpenXml.WordprocessingDocumentType.Document))
                    {
                        var mainPart = wordDoc.AddMainDocumentPart();
                        mainPart.Document = new DocumentFormat.OpenXml.Wordprocessing.Document();
                        var body = mainPart.Document.AppendChild(
                            new DocumentFormat.OpenXml.Wordprocessing.Body());

                        AppendParagraph(body, "СЧЁТ НА ОПЛАТУ", 24, true, true);
                        AppendParagraph(body, $"Дата: {DateTime.Now:dd.MM.yyyy HH:mm}", 20, false, false);
                        AppendParagraph(body, $"Пациент: {patient?.name_ ?? "—"}", 20, false, false);
                        AppendParagraph(body, $"Врач: {doctor?.name_ ?? "—"} ({doctor?.speciality ?? "—"})", 20, false, false);
                        AppendParagraph(body, $"Дата приёма: {visit?.visit_datetime:dd.MM.yyyy HH:mm}", 20, false, false);
                        AppendParagraph(body, "", 20, false, false);

                        var table = new DocumentFormat.OpenXml.Wordprocessing.Table();
                        var headerRow = new DocumentFormat.OpenXml.Wordprocessing.TableRow();
                        AppendCell(headerRow, "Услуга", true);
                        AppendCell(headerRow, "Зуб", true);
                        AppendCell(headerRow, "Сумма", true);
                        table.Append(headerRow);

                        foreach (var item in doneItems)
                        {
                            var row = new DocumentFormat.OpenXml.Wordprocessing.TableRow();
                            AppendCell(row, item.ServiceName, false);
                            AppendCell(row, item.ToothNumber == "Общий" ? "—" : item.ToothNumber, false);
                            AppendCell(row, $"{item.Price:N0} руб.", false);
                            table.Append(row);
                        }

                        body.Append(table);
                        AppendParagraph(body, "", 20, false, false);
                        AppendParagraph(body, $"ИТОГО: {total:N0} руб.", 24, true, false);
                        AppendParagraph(body, "", 20, false, false);
                        AppendParagraph(body, "Подпись врача: _______________________", 20, false, false);
                    }

                    // ── Сериализуем услуги в JSON для отображения у регистратора ──
                    var itemsForJson = doneItems.Select(i => new
                    {
                        name = i.ServiceName,
                        tooth = i.ToothNumber == "Общий" ? "—" : i.ToothNumber,
                        price = i.Price
                    }).ToList();
                    string itemsJson = Newtonsoft.Json.JsonConvert.SerializeObject(itemsForJson);

                    // ── Проверяем: нет ли уже счёта для этого визита ────────────
                    var existingBill = db.bills.FirstOrDefault(b => b.visit_id == _visitId);
                    if (existingBill != null)
                    {
                        // Обновляем существующий
                        existingBill.total_amount = (int)total;
                        existingBill.items_json = itemsJson;
                        existingBill.file_path = fullPath;
                        existingBill.status_ = "новый"; // сбрасываем статус если был изменён
                        existingBill.created_at = DateTime.Now;
                        existingBill.paid_at = null;
                    }
                    else
                    {
                        // Создаём новый счёт
                        db.bills.Add(new bills
                        {
                            visit_id = _visitId,
                            patient_id = _patientId,
                            doctor_id = _doctorId,
                            total_amount = (int)total,
                            status_ = "новый",
                            items_json = itemsJson,
                            file_path = fullPath,
                            created_at = DateTime.Now
                        });
                    }

                    db.SaveChanges();
                }

                MessageBox.Information(
                    $"Счёт сформирован и передан регистратору.\n",
                    "Готово");
            }
            catch (Exception ex)
            {
                MessageBox.Error($"Ошибка генерации счёта:\n{ex.Message}\n\n{ex.InnerException?.Message}", "Ошибка");
            }
        }

        // ── Вспомогательные для docx ───────────────────────────────
        private void AppendParagraph(DocumentFormat.OpenXml.Wordprocessing.Body body,
            string text, int fontSize, bool bold, bool centered)
        {
            var para = new DocumentFormat.OpenXml.Wordprocessing.Paragraph();
            var run = new DocumentFormat.OpenXml.Wordprocessing.Run();
            var rPr = new DocumentFormat.OpenXml.Wordprocessing.RunProperties();

            if (bold)
                rPr.Append(new DocumentFormat.OpenXml.Wordprocessing.Bold());
            rPr.Append(new DocumentFormat.OpenXml.Wordprocessing.FontSize
            { Val = (fontSize * 2).ToString() });
            run.Append(rPr);
            run.Append(new DocumentFormat.OpenXml.Wordprocessing.Text(text));

            if (centered)
            {
                var pPr = new DocumentFormat.OpenXml.Wordprocessing.ParagraphProperties();
                pPr.Append(new DocumentFormat.OpenXml.Wordprocessing.Justification
                { Val = DocumentFormat.OpenXml.Wordprocessing.JustificationValues.Center });
                para.Append(pPr);
            }

            para.Append(run);
            body.Append(para);
        }

        private void AppendCell(DocumentFormat.OpenXml.Wordprocessing.TableRow row,
            string text, bool bold)
        {
            var cell = new DocumentFormat.OpenXml.Wordprocessing.TableCell();
            var para = new DocumentFormat.OpenXml.Wordprocessing.Paragraph();
            var run = new DocumentFormat.OpenXml.Wordprocessing.Run();

            if (bold)
            {
                var rPr = new DocumentFormat.OpenXml.Wordprocessing.RunProperties();
                rPr.Append(new DocumentFormat.OpenXml.Wordprocessing.Bold());
                run.Append(rPr);
            }

            run.Append(new DocumentFormat.OpenXml.Wordprocessing.Text(text));
            para.Append(run);
            cell.Append(para);
            row.Append(cell);
        }
    }

    public class PlanItem : System.ComponentModel.INotifyPropertyChanged
    {
        public int? PlanId { get; set; }      // id в treatment_plans (null если ещё не сохранён)
        public int? ServiceId { get; set; }   // id услуги из прейскуранта
        public string ServiceName { get; set; }
        public string ToothNumber { get; set; }
        public int Price { get; set; }
        public string Notes { get; set; }

        private bool _doToday;
        public bool DoToday
        {
            get => _doToday;
            set { _doToday = value; OnPropertyChanged(nameof(DoToday)); }
        }

        public event System.ComponentModel.PropertyChangedEventHandler PropertyChanged;
        protected void OnPropertyChanged(string name) =>
            PropertyChanged?.Invoke(this, new System.ComponentModel.PropertyChangedEventArgs(name));
    }
}
