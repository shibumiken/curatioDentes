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
    /// <summary>
    /// Логика взаимодействия для AddUserWindow.xaml
    /// </summary>
    public partial class AddUserWindow : Window
    {
        Entities entities = new Entities();
        public AddUserWindow()
        {
            InitializeComponent();
            LoadDoctors();
            UpdateFieldsByRole();
            cmbRole.SelectionChanged += (s, ev) => UpdateFieldsByRole();
        }

        private void LoadDoctors()
        {
            var doctors = entities.doctors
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

        private void UpdateFieldsByRole()
        {
            if (cmbRole.SelectedItem is ComboBoxItem item && item.Tag != null)
            {
                string role = item.Tag.ToString();
                dpBirthDate.IsEnabled = role == "user";
                txtSpeciality.IsEnabled = role == "doctor";
                cmbDoctor.IsEnabled = role == "user";
                dpBirthDate.Opacity = role == "user" ? 1.0 : 0.5;
                txtSpeciality.Opacity = role == "doctor" ? 1.0 : 0.5;
                cmbDoctor.Opacity = role == "user" ? 1.0 : 0.5;
            }
        }

        private void Add_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtEmail.Text))
            {
                MessageBox.Warning("Email не может быть пустым!", "Ошибка");
                return;
            }

            if (string.IsNullOrWhiteSpace(txtName.Text))
            {
                MessageBox.Warning("ФИО не может быть пустым!", "Ошибка");
                return;
            }

            if (string.IsNullOrWhiteSpace(txtPassword.Password))
            {
                MessageBox.Warning("Пароль не может быть пустым!", "Ошибка");
                return;
            }

            string newRole = (cmbRole.SelectedItem as ComboBoxItem)?.Tag?.ToString();
            if (string.IsNullOrEmpty(newRole))
            {
                MessageBox.Warning("Выберите роль пользователя", "Ошибка");
                return;
            }

            // Уникальность email
            if (entities.users.Any(u => u.email.Trim().ToLower() == txtEmail.Text.Trim().ToLower()))
            {
                MessageBox.Warning("Пользователь с таким email уже существует!", "Ошибка");
                return;
            }

            if (newRole == "user")
            {
                if (dpBirthDate.SelectedDate == null)
                {
                    MessageBox.Warning("Для пациента обязательна дата рождения!", "Ошибка");
                    return;
                }
                if (cmbDoctor.SelectedValue == null)
                {
                    MessageBox.Warning("Для пациента нужно выбрать лечащего врача!", "Ошибка");
                    return;
                }
            }
            else if (newRole == "doctor")
            {
                if (string.IsNullOrWhiteSpace(txtSpeciality.Text))
                {
                    MessageBox.Warning("Для врача обязательна специальность!", "Ошибка");
                    return;
                }
            }

            try
            {
                var newUser = new users
                {
                    email = txtEmail.Text.Trim(),
                    name_ = txtName.Text.Trim(),
                    password_ = PasswordHelper.HashPassword(txtPassword.Password),
                    role_ = newRole
                };

                entities.users.Add(newUser);
                entities.SaveChanges();

                if (newRole == "user")
                {
                    var newPatient = new patients
                    {
                        user_id = newUser.id,
                        name_ = newUser.name_,
                        birth_date = dpBirthDate.SelectedDate.Value
                    };
                    entities.patients.Add(newPatient);
                    entities.SaveChanges();

                    var newCard = new medical_cards
                    {
                        patient_id = newPatient.id,
                        doctor_id = (int)cmbDoctor.SelectedValue,
                        notes = "",
                        created_at = DateTime.Now
                    };
                    entities.medical_cards.Add(newCard);
                    entities.SaveChanges();
                }
                else if (newRole == "doctor")
                {
                    var newDoctor = new doctors
                    {
                        user_id = newUser.id,
                        name_ = newUser.name_,
                        speciality = txtSpeciality.Text.Trim()
                    };
                    entities.doctors.Add(newDoctor);
                    entities.SaveChanges();
                }

                // Для headdoc, registrar, admin — ничего не создаём

               
                Close();
            }
            catch (Exception ex)
            {
                string error = ex.Message;
                if (ex.InnerException != null)
                    error += "\n\nВнутренняя ошибка: " + ex.InnerException.Message;

                MessageBox.Error(error, "Ошибка при добавлении");
            }
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
