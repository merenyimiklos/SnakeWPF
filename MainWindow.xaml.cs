using SnakeTeacher.Jatek;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace SnakeTeacher
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private JatekMotor motor;
        public MainWindow()
        {
            InitializeComponent();

            // Motor letrehozasa: megkapja a Canvast, es ket callbacket a feliratokra
            motor = new JatekMotor(
                JatekVaszon,
                UjFeliratBeallitasa,
                UjPontBeallitasa
            );

            // Indulas
            motor.UjJatekInditasa();
        }

        private void UjFeliratBeallitasa(string szoveg)
        {
            FeliratTextBlock.Text = szoveg;
        }

        private void UjPontBeallitasa(int pont)
        {
            PontTextBlock.Text = "Pont: " + pont;
        }

        private void Window_KeyDown(object sender, KeyEventArgs e)
        {
            motor.BillentyuLenyomas(e.Key);
        }
    }
}