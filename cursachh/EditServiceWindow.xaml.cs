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
    public partial class EditServiceWindow : Window
    {
        private readonly services _service;
        private readonly Entities _db;

        public EditServiceWindow(services service)
        {
            InitializeComponent();
            _db = new Entities();

            // Загружаем актуальный объект из контекста
            _service = _db.services.Find(service.Id);

            // Заполняем поля
            txtName.Text = _service.name;
            txtPrice.Text = _service.price.ToString();
            txtCategory.Text = _service.category ?? "";
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            // Валидация
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Warning("Введите название услуги!", "Ошибка");
                return;
            }

            if (!int.TryParse(txtPrice.Text.Trim(), out int price) || price < 0)
            {
                MessageBox.Warning("Введите корректную цену!", "Ошибка");
                return;
            }

            try
            {
                _service.name = txtName.Text.Trim();
                _service.price = price;
                _service.category = string.IsNullOrWhiteSpace(txtCategory.Text) ? null : txtCategory.Text.Trim();

                _db.SaveChanges();

                MessageBox.Information("Услуга обновлена!", "Готово");
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Error($"Ошибка сохранения:\n{ex.Message}", "Ошибка");
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}