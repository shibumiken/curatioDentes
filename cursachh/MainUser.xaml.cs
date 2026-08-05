using cursachh.Pages;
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
using Wpf.Ui.Controls;

namespace cursachh
{
    /// <summary>
    /// Логика взаимодействия для MainUser.xaml
    /// </summary>
    public partial class MainUser : Window
    {
        public MainUser()
        {
            InitializeComponent();

            if (App.LoggedInUser != null)
                nameUser.Text = App.LoggedInUser.name_;

        }

        private void Exit_Click(object sender, RoutedEventArgs e)
        {
            App.LoggedInUser = null;
            new MainWindow().Show();
            this.Close();
        }

    }
}
