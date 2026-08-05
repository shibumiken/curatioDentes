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

namespace cursachh
{
    /// <summary>
    /// Логика взаимодействия для VisitDetailsWindow.xaml
    /// </summary>
    public partial class VisitDetailsWindow : Window
    {
        Entities entities = new Entities();
        private readonly int visitId;
        public VisitDetailsWindow(int visitId)
        {
            InitializeComponent();
            this.visitId = visitId;
            LoadVisitDetails();
        }

        private void LoadVisitDetails()
        {
            using (var entities = new Entities())
            {
                var visit = entities.visits.FirstOrDefault(v => v.id == visitId);
                if (visit == null)
                {
                    MessageBox.Show("Приём не найден!", "Ошибка");
                    Close();
                    return;
                }

                var doctor = entities.doctors.FirstOrDefault(d => d.id == visit.doctor_id);

                txtDate.Text = $"Дата: {(visit.visit_datetime != default ? visit.visit_datetime.ToString("dd.MM.yyyy HH:mm") : "—")}";
                txtDoctor.Text = $"Врач: {doctor?.name_ ?? "—"}";
                txtNotes.Text = visit.notes ?? "Нет примечаний";

                var procedures = entities.treatment_plans
                    .Where(tp => tp.visit_id == visitId && tp.is_done)
                    .Select(tp => new
                    {
                        Name = tp.tooth_number != null && tp.tooth_number != "Общий"
                                    ? tp.service_name + " (зуб " + tp.tooth_number + ")"
                                    : tp.service_name,
                        Price = tp.price,
                        Notes = tp.notes ?? "—"
                    })
                    .ToList();

                dgProcedures.ItemsSource = procedures;
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }
    }
}
