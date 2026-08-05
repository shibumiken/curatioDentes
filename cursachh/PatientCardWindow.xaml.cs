using Microsoft.Win32;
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
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using System.IO;
using MessageBox = Wpf.Ui.Violeta.Controls.MessageBox;

namespace cursachh
{
    /// <summary>
    /// Логика взаимодействия для PatientCardWindow.xaml
    /// </summary>
    public partial class PatientCardWindow : Window
    {
        int patientId;
        int doctorId;
        Entities db = new Entities();
        public PatientCardWindow(int patientId, int doctorId)
        {
            InitializeComponent();
            this.patientId = patientId;
            this.doctorId = doctorId;

            LoadPatientData();
            LoadTeeth();
            LoadVisits();
        }

        private void LoadPatientData()
        {
            var patient = db.patients.FirstOrDefault(p => p.id == patientId);
            if (patient == null)
            {
                MessageBox.Error("Пациент не найден!", "Ошибка");
                Close();
                return;
            }

            txtPatientName.Text = $"Пациент: {patient.name_}";
            txtBirthDate.Text = $"Дата рождения: {patient.birth_date.ToShortDateString() ?? "—"}";
            txtEmail.Text = $"Email: {db.users.FirstOrDefault(u => u.id == patient.user_id)?.email ?? "—"}";

            var card = db.medical_cards.FirstOrDefault(mc => mc.patient_id == patient.id);
            if (card != null)
            {
                var doctor = db.doctors.FirstOrDefault(d => d.id == card.doctor_id);
                txtDoctor.Text = $"Лечащий врач: {doctor?.name_ ?? "Не назначен"} ({doctor?.speciality ?? "—"})";
                txtGeneralNotes.Text = card.notes ?? "";
                try
                {
                    if (!string.IsNullOrEmpty(card.jaw_xray_image))
                    {
                        string projectPath = AppDomain.CurrentDomain.BaseDirectory;
                        string fullPath = System.IO.Path.Combine(projectPath, card.jaw_xray_image);
                        if (File.Exists(fullPath))
                        {
                            imgJawXray.Source = new BitmapImage(new Uri(fullPath));
                            imgJawXray.Visibility = Visibility.Visible;
                        }
                    }
                }
                catch
                {
                }
            }
        }

        private void LoadTeeth()
        {
            var teethButtons = new[]
            {
                btn18, btn17, btn16, btn15, btn14, btn13, btn12, btn11,
                btn21, btn22, btn23, btn24, btn25, btn26, btn27, btn28,
                btn48, btn47, btn46, btn45, btn44, btn43, btn42, btn41,
                btn31, btn32, btn33, btn34, btn35, btn36, btn37, btn38
            };

            // Получаем свежие данные — новый контекст каждый раз!
            using (var freshDb = new Entities())
            {
                var card = freshDb.medical_cards.FirstOrDefault(mc => mc.patient_id == patientId);
                var teethList = card != null
                    ? freshDb.teeth.Where(t => t.medical_card_id == card.id).ToList()
                    : new List<teeth>();

                foreach (var btn in teethButtons)
                {
                    string toothNumber = btn.Tag is string s ? s : (btn.Tag as teeth)?.tooth_number ?? btn.Content.ToString();

                    // Всегда храним номер зуба как строку в Tag
                    btn.Tag = toothNumber;

                    // Убираем старые обработчики чтобы не дублировались
                    btn.Click -= Tooth_Click;
                    btn.Click += Tooth_Click;

                    var tooth = teethList.FirstOrDefault(t => t.tooth_number == toothNumber);
                    btn.Background = tooth != null
                        ? GetColorByStatus(tooth.status_)
                        : GetColorByStatus(null); // серый для не обследованных
                }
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
                case "не обследован":
                default: return Brushes.SlateGray; // серый для null и неизвестных
            }
        }

        private void Tooth_Click(object sender, RoutedEventArgs e)
        {
            if (!(sender is Button btn)) return;

            string toothNumber = btn.Tag as string ?? btn.Content.ToString();

            using (var freshDb = new Entities())
            {
                var card = freshDb.medical_cards.FirstOrDefault(mc => mc.patient_id == patientId);
                if (card == null)
                {
                    MessageBox.Error("Медицинская карта не найдена", "Ошибка");
                    return;
                }

                var tooth = freshDb.teeth.FirstOrDefault(t => t.medical_card_id == card.id && t.tooth_number == toothNumber);

                if (tooth == null)
                {
                    tooth = new teeth
                    {
                        medical_card_id = card.id,
                        tooth_number = toothNumber,
                        status_ = null,
                        diagnosis = null,
                        notes = null,
                        xray_image = null,
                    };
                    freshDb.teeth.Add(tooth);
                    freshDb.SaveChanges();
                }

                int toothId = tooth.id;

                var toothWindow = new ToothEditWindow(toothId, patientId, doctorId);
                toothWindow.Owner = this;
                toothWindow.ShowDialog();
            }

            // После закрытия окна — перезагружаем с новым контекстом
            LoadTeeth();
        }

        private void LoadVisits()
        {
            using (var freshDb = new Entities())
            {
                var visits = freshDb.visits
                    .Where(v => v.patient_id == patientId)
                    .OrderByDescending(v => v.visit_datetime)
                    .ToList();

                var rows = new List<VisitHistoryRow>();

                foreach (var visit in visits)
                {
                    // Берём выполненные услуги из treatment_plans
                    var donePlans = freshDb.treatment_plans
                        .Where(tp => tp.visit_id == visit.id && tp.is_done)
                        .ToList();

                    string doneServices = donePlans.Any()
                        ? string.Join(",\n", donePlans.Select(tp =>
                            tp.tooth_number != null && tp.tooth_number != "Общий"
                                ? $"{tp.service_name} (зуб {tp.tooth_number})"
                                : tp.service_name))
                        : "—";

                    int total = donePlans.Sum(tp => tp.price);

                    rows.Add(new VisitHistoryRow
                    {
                        VisitId = visit.id,
                        VisitDate = visit.visit_datetime,
                        Status = visit.status_ ?? "запланирован",
                        DoneServices = doneServices,
                        TotalStr = donePlans.Any() ? $"{total:N0} руб." : "—"
                    });
                }

                dgVisits.ItemsSource = rows;
            }
        }

        private void AddVisit_Click(object sender, RoutedEventArgs e)
        {
            // Открываем окно добавления визита
            var addVisitWindow = new AddVisitWindow(patientId, doctorId);
            addVisitWindow.Owner = this;
            addVisitWindow.ShowDialog();

            LoadVisits(); // обновляем историю
        }

        private void dgVisits_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (dgVisits.SelectedItem is VisitHistoryRow selected)
            {
                // Открываем детали — только просмотр
                var detailsWindow = new VisitDetailsWindow(selected.VisitId);
                detailsWindow.Owner = this;
                detailsWindow.ShowDialog();

                dgVisits.SelectedItem = null;
            }
        }

        // Загрузка общего рентгена 
        private void LoadJawXray_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp",
                Title = "Выберите рентген челюсти"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    // Получаем/создаём медицинскую карту пациента
                    var card = db.medical_cards.FirstOrDefault(mc => mc.patient_id == patientId);
                    if (card == null)
                    {
                        card = new medical_cards
                        {
                            patient_id = patientId,
                            created_at = DateTime.Now,
                            doctor_id = doctorId
                        };
                        db.medical_cards.Add(card);
                        db.SaveChanges(); // чтобы получить card.id
                    }

                    // Копируем файл в папку проекта (например, Images/Jaw)
                    string projectPath = AppDomain.CurrentDomain.BaseDirectory;
                    string imagesFolder = System.IO.Path.Combine(projectPath, "Images", "Jaw");
                    Directory.CreateDirectory(imagesFolder);

                    string fileName = $"{card.id}_{Guid.NewGuid().ToString("N").Substring(0, 8)}{System.IO.Path.GetExtension(openFileDialog.FileName)}";
                    string fullPath = System.IO.Path.Combine(imagesFolder, fileName);

                    File.Copy(openFileDialog.FileName, fullPath, true);

                    // Сохраняем относительный путь в базе
                    card.jaw_xray_image = System.IO.Path.Combine("Images", "Jaw", fileName).Replace('\\', '/');

                    // Показываем в интерфейсе
                    imgJawXray.Source = new BitmapImage(new Uri(fullPath));
                    imgJawXray.Visibility = Visibility.Visible;

                    db.SaveChanges();

                    MessageBox.Information("Рентген сохранён", "Готово");
                }
                catch (Exception ex)
                {
                    MessageBox.Error($"Ошибка:\n{ex.Message}", "Ошибка");
                }
            }
        }



        //генерация дока

        private void GeneratePlan_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                var patient = db.patients.FirstOrDefault(p => p.id == patientId);
                if (patient == null)
                {
                    MessageBox.Show("Пациент не найден", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var card = db.medical_cards.FirstOrDefault(mc => mc.patient_id == patientId);
                if (card == null)
                {
                    MessageBox.Show("Медицинская карта не найдена", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }

                var doctor = db.doctors.FirstOrDefault(d => d.id == doctorId);
                if (doctor == null)
                {
                    MessageBox.Show("Врач не найден", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                    return;
                }
                var problemTeeth = db.teeth
                    .Where(t => t.medical_card_id == card.id &&
                                t.status_ != "здоровый" &&
                                t.status_ != "лечение завершено")
                    .OrderBy(t => t.tooth_number)
                    .ToList();
                if (!problemTeeth.Any())
                {
                    MessageBox.Show("Нет зубов, требующих лечения", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }
                var toothData = problemTeeth.Select(tooth => new
                {
                    Tooth = tooth,
                    Treatments = db.treatments
                        .Where(tr => tr.tooth_id == tooth.id)
                        .ToList(),
                    SumPerTooth = db.treatments
                        .Where(tr => tr.tooth_id == tooth.id)
                        .Sum(tr => (int?)tr.price) ?? 0
                }).ToList();
                var totalSum = toothData.Sum(td => td.SumPerTooth);
                string desktopPath = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
                string safePatientName = string.IsNullOrWhiteSpace(patient.name_)
                    ? $"Пациент_{patientId}"
                    : patient.name_.Replace(" ", "_").Replace(".", "").Replace(",", "")
                        .Replace(":", "").Replace("/", "").Replace("\\", "");
                string fileName = $"План_лечения_{safePatientName}_{DateTime.Now:yyyy-MM-dd_HH-mm-ss}.docx";
                string fullFilePath = System.IO.Path.Combine(desktopPath, fileName);
                using (WordprocessingDocument wordDoc = WordprocessingDocument.Create(fullFilePath, WordprocessingDocumentType.Document))
                {
                    MainDocumentPart mainPart = wordDoc.AddMainDocumentPart();
                    mainPart.Document = new Document();
                    Body body = mainPart.Document.AppendChild(new Body());
                    AppendCenteredParagraph(body, $"План лечения для пациента: {patient.name_}", 28, true);
                    AppendCenteredParagraph(body, $"Дата: {DateTime.Now:dd.MM.yyyy HH:mm}", 20);
                    AppendCenteredParagraph(body, $"Лечащий врач: {doctor.name_} ({doctor.speciality})", 20);
                    AppendEmptyLine(body);
                    DocumentFormat.OpenXml.Wordprocessing.Table table = new DocumentFormat.OpenXml.Wordprocessing.Table();
                    TableProperties tblProp = new TableProperties(
                        new TableWidth { Width = "5000", Type = TableWidthUnitValues.Auto }
                    );
                    table.AppendChild(tblProp);
                    AppendTableRow(table,
                        new[] { "Зуб №", "Статус", "Процедуры", "Сумма (руб.)" },
                        isHeader: true);
                    foreach (var td in toothData)
                    {
                        string proceduresText = td.Treatments.Any()
                            ? string.Join("\n", td.Treatments.Select(tr =>
                                $"{tr.name_} ({tr.status_ ?? "запланировано"}): {tr.price} руб."))
                            : "Нет процедур";
                        AppendTableRow(table,
                            new[] {
                            td.Tooth.tooth_number ?? "—",
                            td.Tooth.status_ ?? "—",
                            proceduresText,
                            td.SumPerTooth.ToString("N0")
                            });
                    }
                    AppendTableRow(table,
                        new[] { "Итого", "", "", totalSum.ToString("N0") },
                        mergeFirstThreeCells: true,
                        isBold: true);
                    body.Append(table);
                    AppendEmptyLine(body);
                    // Подпись
                    AppendRightAlignedParagraph(body, "Подпись врача: _______________________", 20);
                }
                MessageBox.Information(
                    $"План лечения сохранён на рабочий стол:\n{fileName}",
                    "Готово"
                );

                try
                {
                    System.Diagnostics.Process.Start(fullFilePath);
                }
                catch { /* если не открылось — игнорируем */ }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка генерации плана:\n{ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        // Вспомогательные методы 

        private void AppendCenteredParagraph(
            DocumentFormat.OpenXml.Wordprocessing.Body body,
            string text,
            int fontSizeInHalfPoints = 24,
            bool bold = false)
        {
            DocumentFormat.OpenXml.Wordprocessing.Paragraph para = new DocumentFormat.OpenXml.Wordprocessing.Paragraph();
            ParagraphProperties paraProps = new ParagraphProperties(
                new Justification { Val = JustificationValues.Center }
            );
            para.Append(paraProps);

            DocumentFormat.OpenXml.Wordprocessing.Run run = new DocumentFormat.OpenXml.Wordprocessing.Run();
            DocumentFormat.OpenXml.Wordprocessing.RunProperties runProps = new DocumentFormat.OpenXml.Wordprocessing.RunProperties();
            if (bold) runProps.Append(new DocumentFormat.OpenXml.Wordprocessing.Bold());
            runProps.Append(new FontSize { Val = fontSizeInHalfPoints.ToString() });
            run.Append(runProps);
            run.Append(new Text(text));

            para.Append(run);
            body.Append(para);
        }

        private void AppendRightAlignedParagraph(
            DocumentFormat.OpenXml.Wordprocessing.Body body,
            string text,
            int fontSizeInHalfPoints = 24)
        {
            DocumentFormat.OpenXml.Wordprocessing.Paragraph para = new DocumentFormat.OpenXml.Wordprocessing.Paragraph();
            ParagraphProperties paraProps = new ParagraphProperties(
                new Justification { Val = JustificationValues.Right }
            );
            para.Append(paraProps);

            DocumentFormat.OpenXml.Wordprocessing.Run run = new DocumentFormat.OpenXml.Wordprocessing.Run(new Text(text));
            para.Append(run);
            body.Append(para);
        }

        private void AppendEmptyLine(DocumentFormat.OpenXml.Wordprocessing.Body body)
        {
            body.Append(new DocumentFormat.OpenXml.Wordprocessing.Paragraph(new DocumentFormat.OpenXml.Wordprocessing.Run(new Text(""))));
        }

        private void AppendTableRow(
            DocumentFormat.OpenXml.Wordprocessing.Table table,
            string[] cellsText,
            bool isHeader = false,
            bool mergeFirstThreeCells = false,
            bool isBold = false)
        {
            DocumentFormat.OpenXml.Wordprocessing.TableRow row = new DocumentFormat.OpenXml.Wordprocessing.TableRow();

            for (int i = 0; i < cellsText.Length; i++)
            {
                DocumentFormat.OpenXml.Wordprocessing.TableCell cell = new DocumentFormat.OpenXml.Wordprocessing.TableCell();
                DocumentFormat.OpenXml.Wordprocessing.Paragraph para = new DocumentFormat.OpenXml.Wordprocessing.Paragraph();
                DocumentFormat.OpenXml.Wordprocessing.Run run = new DocumentFormat.OpenXml.Wordprocessing.Run();
                DocumentFormat.OpenXml.Wordprocessing.RunProperties runProps = new DocumentFormat.OpenXml.Wordprocessing.RunProperties();

                if (isHeader || (isBold && i == cellsText.Length - 1))
                    runProps.Append(new DocumentFormat.OpenXml.Wordprocessing.Bold());

                run.Append(runProps);
                run.Append(new Text(cellsText[i]));

                para.Append(run);
                cell.Append(para);

                if (mergeFirstThreeCells && i == 0)
                {
                    cell.Append(new TableCellProperties(
                        new GridSpan { Val = 3 }
                    ));
                }

                row.Append(cell);
            }

            table.Append(row);
        }
    }
    public class VisitHistoryRow
    {
        public int VisitId { get; set; }
        public DateTime VisitDate { get; set; }
        public string Status { get; set; }
        public string DoneServices { get; set; }
        public string TotalStr { get; set; }
    }
}

