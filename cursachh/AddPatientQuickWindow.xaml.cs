using DocumentFormat.OpenXml.Wordprocessing;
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
    public partial class AddPatientQuickWindow : Window
    {
        public AddPatientQuickWindow()
        {
            InitializeComponent();
            LoadDoctors();
        }

        private void LoadDoctors()
        {
            try
            {
                using (var db = new Entities())
                {
                    var doctors = db.doctors
                        .ToList()
                        .Select(d => new DoctorItem
                        {
                            Id = d.id,
                            DisplayName = $"{d.name_} — {d.speciality}"
                        })
                        .ToList();

                    cbDoctor.ItemsSource = doctors;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Error($"Ошибка загрузки врачей: {ex.Message}", "Ошибка");
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            string email = txtEmail.Text.Trim();
            string name = txtName.Text.Trim();

            // Валидация полей
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Warning("Введите ФИО пациента!", "Ошибка");
                return;
            }

            if (cbDoctor.SelectedValue == null)
            {
                MessageBox.Warning("Выберите врача из списка!", "Ошибка");
                return;
            }

            if (dpBirthDate.SelectedDate == null)
            {
                MessageBox.Warning("Выберите дату рождения!", "Ошибка");
                return;
            }

            try
            {
                using (var db = new Entities())
                {
                    // Сначала ПРОВЕРЯЕМ email в базе, только потом создаем 
                    if (!string.IsNullOrWhiteSpace(email) && db.users.Any(u => u.email == email))
                    {
                        MessageBox.Error("Пользователь с такой почтой уже существует", "Ошибка");
                        return;
                    }

                    // Создаем учетную запись пользователя
                    var user = new users
                    {
                        email = email,
                        // Используем хэширование
                        password_ = PasswordHelper.HashPassword("1"),
                        role_ = "user", 
                        name_ = name
                    };
                    db.users.Add(user);
                    db.SaveChanges(); // Сохраняем, чтобы сгенерировался user.id

                    // Создаем пациента и связываем его с созданным user
                    var patient = new patients
                    {
                        user_id = user.id, // Привязка к созданному пользователю
                        name_ = name,
                        birth_date = dpBirthDate.SelectedDate.Value,
                        notes = txtNotes.Text.Trim()
                    };
                    db.patients.Add(patient);
                    db.SaveChanges(); // Сохраняем, чтобы сгенерировался patient.id

                    //  Получаем ID выбранного врача из ComboBox
                    int doctorId = (int)cbDoctor.SelectedValue;

                    // Создаем медицинскую карту, привязывая и пациента, и выбранного доктора
                    var card = new medical_cards
                    {
                        patient_id = patient.id,
                        doctor_id = doctorId, 
                        notes = ""
                    };
                    db.medical_cards.Add(card);
                    db.SaveChanges();
                }

                MessageBox.Information("Пациент успешно добавлен и привязан к врачу!", "Готово");

                DialogResult = true; 
                Close();
            }
            catch (Exception ex)
            {
                var realException = ex;
                while (realException.InnerException != null)
                {
                    realException = realException.InnerException;
                }
                MessageBox.Error($"Ошибка:\n{realException.Message}", "Ошибка");
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }

        private void CbDoctor_SelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
        {
        }
    }
}
