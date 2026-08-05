using System;
using System.Collections.Generic;
using System.Globalization;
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
    public partial class AddServiceWindow : Window
    {
        Entities entities = new Entities();

        public AddServiceWindow()
        {
            InitializeComponent();
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Warning("Введите название услуги!", "Ошибка");
                return;
            }

            if (string.IsNullOrWhiteSpace(txtPrice.Text))
            {
                MessageBox.Warning("Введите цену!", "Ошибка");
                return;
            }

            if (!int.TryParse(txtPrice.Text.Replace(',', '.'),
                NumberStyles.Any, CultureInfo.InvariantCulture, out int price))
            {
                MessageBox.Warning("Неверный формат цены!", "Ошибка");
                return;
            }

            if (price <= 0)
            {
                MessageBox.Warning("Цена должна быть больше нуля!", "Ошибка");
                return;
            }

            string category = cmbCategory.Text;
            if (string.IsNullOrWhiteSpace(category))
            {
                category = "Прочее";
            }

            try
            {
                var newService = new services
                {
                    name = txtName.Text.Trim(),
                    price = price,
                    category = category,
                    created_at = DateTime.Now
                };

                entities.services.Add(newService);
                entities.SaveChanges();

                MessageBox.Information("Услуга добавлена!", "Готово");
                DialogResult = true;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Error($"Ошибка:\n{ex.Message}", "Ошибка");
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
