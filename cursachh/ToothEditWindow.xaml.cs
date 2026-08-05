using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.IO;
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
using IOPath = System.IO.Path;

namespace cursachh
{
    /// <summary>
    /// Логика взаимодействия для ToothEditWindow.xaml
    /// </summary>
    public partial class ToothEditWindow : Window
    {
        int toothId;
        int patientId;
        int doctorId;
        Entities db = new Entities();
        teeth currentTooth;
        public ToothEditWindow(int toothId, int patientId, int doctorId)
        {
            InitializeComponent();
            this.toothId = toothId;
            this.patientId = patientId;
            this.doctorId = doctorId;

            LoadToothData();
        }

        private void LoadToothData()
        {
            currentTooth = db.teeth.FirstOrDefault(t => t.id == toothId);
            if (currentTooth == null)
            {
                MessageBox.Error("Зуб не найден!", "Ошибка");
                Close();
                return;
            }

            txtToothNumber.Text = currentTooth.tooth_number;
            txtDiagnosis.Text = currentTooth.diagnosis ?? "";
            txtNotes.Text = currentTooth.notes ?? "";

            // Выбор статуса
            cmbStatus.SelectedItem = cmbStatus.Items
                .Cast<ComboBoxItem>()
                .FirstOrDefault(item => item.Content.ToString() == currentTooth.status_);

            // Загрузка рентгена, если есть
            if (!string.IsNullOrEmpty(currentTooth.xray_image))
            {
                try
                {
                    string projectPath = AppDomain.CurrentDomain.BaseDirectory;
                    string fullImagePath = System.IO.Path.Combine(projectPath, currentTooth.xray_image);

                    if (File.Exists(fullImagePath))
                    {
                        var bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.UriSource = new Uri(fullImagePath, UriKind.Absolute);
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.EndInit();
                        imgToothXray.Source = bitmap;
                        imgToothXray.Visibility = Visibility.Visible;
                    }
                    else
                    {
                        MessageBox.Warning("Файл рентгена не найден на диске", "Предупреждение");
                    }
                }
                catch { /* игнорируем битые изображения */ }
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (cmbStatus.SelectedItem == null)
            {
                MessageBox.Warning("Выберите статус зуба!", "Ошибка");
                return;
            }

            try
            {
                currentTooth.status_ = (cmbStatus.SelectedItem as ComboBoxItem)?.Content?.ToString();
                currentTooth.diagnosis = txtDiagnosis.Text.Trim();
                currentTooth.notes = txtNotes.Text.Trim();

                db.SaveChanges();

                MessageBox.Information("Изменения по зубу сохранены", "Готово");
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Error($"Ошибка сохранения:\n{ex.Message}", "Ошибка");
            }
        }

        private void LoadXray_Click(object sender, RoutedEventArgs e)
        {
            var openFileDialog = new OpenFileDialog
            {
                Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp",
                Title = "Выберите рентген зуба"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    // Копируем файл в папку проекта (например, Images/Teeth)
                    string projectPath = AppDomain.CurrentDomain.BaseDirectory;
                    string imagesFolder = IOPath.Combine(projectPath, "Images", "Teeth");
                    Directory.CreateDirectory(imagesFolder);

                    string fileName = $"{toothId}_{Guid.NewGuid().ToString("N").Substring(0, 8)}{IOPath.GetExtension(openFileDialog.FileName)}";
                    string fullPath = IOPath.Combine(imagesFolder, fileName);

                    File.Copy(openFileDialog.FileName, fullPath, true);

                    // Сохраняем путь
                    currentTooth.xray_image = $"Images/Teeth/{fileName}";

                    // Показываем
                    var bitmap = new BitmapImage(new Uri(fullPath));
                    imgToothXray.Source = bitmap;
                    imgToothXray.Visibility = Visibility.Visible;

                    db.SaveChanges();

                    MessageBox.Information("Рентген сохранён", "Готово");
                }
                catch (Exception ex)
                {
                    MessageBox.Error($"Ошибка:\n{ex.Message}", "Ошибка");
                }
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
