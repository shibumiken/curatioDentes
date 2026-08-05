using System;
using System.Collections.Generic;
using System.Data.SqlClient;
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
    /// <summary>
    /// Логика взаимодействия для EditUserWindow.xaml
    /// </summary>
    public partial class EditUserWindow : Window
    {
        private readonly int userId;
        private users currentUser;
        Entities db = new Entities();
        public EditUserWindow(int userId)
        {
            InitializeComponent(); 
            this.userId = userId;
            LoadUserData();
            LoadDoctors();
            cmbRole_SelectionChanged(null, null);
        }

        private void LoadDoctors()
        {
            var doctors = db.doctors
            .Select(d => new
            {
                Id = d.id,
                Display = d.name_ + " (" + (d.speciality ?? "без специальности") + ")"
            })
            .ToList();

            cmbDoctor.ItemsSource = doctors;
            cmbDoctor.DisplayMemberPath = "Display";
            cmbDoctor.SelectedValuePath = "Id";
        }
        private void LoadUserData()
        {
            currentUser = db.users.FirstOrDefault(u => u.id == userId);
            if (currentUser == null)
            {
                MessageBox.Error("Пользователь не найден!", "Ошибка");
                Close();
                return;
            }

            txtEmail.Text = currentUser.email;
            txtName.Text = currentUser.name_;

            // Выбираем нужный элемент по Tag (роли)
            cmbRole.SelectedItem = cmbRole.Items
                .Cast<ComboBoxItem>()
                .FirstOrDefault(item => item.Tag?.ToString() == currentUser.role_);

            var patient = db.patients.FirstOrDefault(p => p.user_id == userId);
            if (patient != null)
            {
                dpBirthDate.SelectedDate = patient.birth_date;
            }

            var doctor = db.doctors.FirstOrDefault(d => d.user_id == userId);
            if (doctor != null)
            {
                txtSpeciality.Text = doctor.speciality;
            }

            if (patient != null)
            {
                var card = db.medical_cards.FirstOrDefault(mc => mc.patient_id == patient.id);
                if (card != null)
                {
                    cmbDoctor.SelectedValue = card.doctor_id;
                }
            }
        }

        private void cmbRole_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (cmbRole.SelectedItem is ComboBoxItem item && item.Tag != null)
            {
                string role = item.Tag.ToString();

                bool isPatient = role == "user";
                bool isDoctor = role == "doctor";

                dpBirthDate.IsEnabled = isPatient;
                txtSpeciality.IsEnabled = isDoctor;
                cmbDoctor.IsEnabled = isPatient;

                dpBirthDate.Opacity = isPatient ? 1 : 0.6;
                txtSpeciality.Opacity = isDoctor ? 1 : 0.6;
                cmbDoctor.Opacity = isPatient ? 1 : 0.6;
            }
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Warning("ФИО не может быть пустым!", "Ошибка");
                return;
            }

            if (string.IsNullOrWhiteSpace(txtEmail.Text))
            {
                MessageBox.Warning("Email не может быть пустым!", "Ошибка");
                return;
            }

            if (!(cmbRole.SelectedItem is ComboBoxItem selectedItem) || selectedItem.Tag == null)
            {
                MessageBox.Warning("Выберите роль пользователя", "Ошибка");
                return;
            }

            string newRole = selectedItem.Tag.ToString();

            try
            {
                currentUser.email = txtEmail.Text.Trim();
                currentUser.name_ = txtName.Text.Trim();
                currentUser.role_ = newRole;

                db.SaveChanges();

                // Удаляем старые привязки
                var patient = db.patients.FirstOrDefault(p => p.user_id == userId);
                if (patient != null)
                {
                    var card = db.medical_cards.FirstOrDefault(mc => mc.patient_id == patient.id);
                    if (card != null) db.medical_cards.Remove(card);
                    db.patients.Remove(patient);
                }

                var doctor = db.doctors.FirstOrDefault(d => d.user_id == userId);
                if (doctor != null)
                    db.doctors.Remove(doctor);

                db.SaveChanges();

                // Создаём новые привязки только для нужных ролей
                if (newRole == "user")
                {
                    if (cmbDoctor.SelectedValue == null)
                    {
                        MessageBox.Warning("Для пациента нужно выбрать лечащего врача!", "Ошибка");
                        return;
                    }

                    var newPatient = new patients
                    {
                        user_id = userId,
                        name_ = currentUser.name_,
                        birth_date = dpBirthDate.SelectedDate.GetValueOrDefault()
                    };
                    db.patients.Add(newPatient);
                    db.SaveChanges();

                    var newCard = new medical_cards
                    {
                        patient_id = newPatient.id,
                        doctor_id = (int)cmbDoctor.SelectedValue,
                        notes = "",
                        created_at = DateTime.Now
                    };
                    db.medical_cards.Add(newCard);
                    db.SaveChanges();
                }
                else if (newRole == "doctor")
                {
                    if (string.IsNullOrWhiteSpace(txtSpeciality.Text))
                    {
                        MessageBox.Warning("Для врача обязательна специальность!", "Ошибка");
                        return;
                    }

                    var newDoctor = new doctors
                    {
                        user_id = userId,
                        name_ = currentUser.name_,
                        speciality = txtSpeciality.Text.Trim()
                    };
                    db.doctors.Add(newDoctor);
                    db.SaveChanges();
                }
                // Для admin, headdoc, registrar — дополнительных сущностей не создаём

                MessageBox.Information("Изменения успешно сохранены", "Готово");
                Close();
            }
            catch (Exception ex)
            {
                string fullError = ex.Message;
                Exception inner = ex.InnerException;
                while (inner != null)
                {
                    fullError += "\n\nВнутренняя ошибка: " + inner.Message;
                    inner = inner.InnerException;
                }
                fullError += "\n\nStackTrace: " + ex.StackTrace;

                MessageBox.Error(fullError, "Ошибка при сохранении");
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void Delete_Click(object sender, RoutedEventArgs e)
        {
            var result = MessageBox.Show($"Удалить пользователя и все связанные данные?\n\n", "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);

            if (result != MessageBoxResult.Yes)
                return;

            try
            {
                using (var db = new Entities())
                {
                    var user = db.users.FirstOrDefault(u => u.id == currentUser.id);
                    if (user == null)
                    {
                        MessageBox.Error("Пользователь уже удалён", "Ошибка");
                        Close();
                        return;
                    }

                    // удаляем привязанного пациента
                    var patient = db.patients.FirstOrDefault(p => p.user_id == user.id);
                    if (patient != null)
                    {
                        // удаляем все связанные мед карты
                        var card = db.medical_cards.FirstOrDefault(mc => mc.patient_id == patient.id);
                        if (card != null)
                        {
                            // удаляем зубы карты
                            db.Database.ExecuteSqlCommand(
                                "DELETE FROM teeth WHERE medical_card_id = @p0",
                                new SqlParameter("@p0", card.id)
                            );

                            db.medical_cards.Remove(card);
                        }

                        db.patients.Remove(patient);
                    }

                    // удаляем привязанного врача
                    var doctor = db.doctors.FirstOrDefault(d => d.user_id == user.id);
                    if (doctor != null)
                    {
                        db.doctors.Remove(doctor);
                    }

                    // удаляем самого пользователя
                    db.users.Remove(user);

                    db.SaveChanges();

                    MessageBox.Information("Пользователь и все связанные данные успешно удалены", "Готово");

                    Close();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Error($"Ошибка при удалении: {ex.Message}", "Критическая ошибка");
            }
        }
    }
}
