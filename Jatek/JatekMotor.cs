using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace SnakeTeacher.Jatek
{
    // A jatek teljes vezerlese: ido, rajzolas, utesek, pont.
    public class JatekMotor
    {
        private Canvas vaszon;
        private Action<string> feliratCallback;
        private Action<int> pontCallback;
        private DispatcherTimer timer;
        private DateTime elozoIdo;

        // Jatek ter beallitasok (pixel alapu, folytonos mozgas)
        private int vaszonSzelesseg;
        private int vaszonMagassag;

        // Kigyo es etel
        private Kigyo kigyo;
        private Etel etel;

        // Jatek allapot
        private bool jatekVege;
        private int pont;

        // Mozgas parameterek
        private double sebesseg;           // px / tick aranyosan
        private double sebessegNovekedes;  // pontonként gyorsul
        private double fejSugar;           // fej megjelenites meret
        private double etelSugar;          // etel meret

        // Utkuzeshez seged
        private double utesTav; // ha fej kozel van az etelhez, megeszi

        // Neon hatas: egyszeru pulzalas az etelre
        private double pulzus;
        private bool pulzusNovekedik;

        private Random veletlen;

        public JatekMotor(Canvas vaszon, Action<string> feliratCallback, Action<int> pontCallback)
        {
            this.vaszon = vaszon;
            this.feliratCallback = feliratCallback;
            this.pontCallback = pontCallback;

            veletlen = new Random();

            timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromMilliseconds(16); // kb 60 FPS
            timer.Tick += Timer_Tick;

            // Alap parameterek
            sebesseg = 3.2;
            sebessegNovekedes = 0.08;

            fejSugar = 10;
            etelSugar = 8;

            utesTav = 18;

            pulzus = 1.0;
            pulzusNovekedik = true;
        }

        public void UjJatekInditasa()
        {
            // Allapot nullazas
            jatekVege = false;
            pont = 0;
            pontCallback(pont);

            // Canvas merete: a Border fogja skinalni, de a Canvasnak is adunk alap meretet
            // (Ha szeretned, lehet dinamikus meretet is, de orara ez igy egyszeru.)
            vaszonSzelesseg = 820;
            vaszonMagassag = 560;
            vaszon.Width = vaszonSzelesseg;
            vaszon.Height = vaszonMagassag;

            // Kigyo kezdo pozicio kozepen, balrol jobbra
            var kezdoPozicio = new Point(vaszonSzelesseg / 2.0, vaszonMagassag / 2.0);
            var kezdoIrany = new Vector(1, 0);

            // Kezdo hossz 18 pont
            kigyo = new Kigyo(kezdoPozicio, 18, kezdoIrany);

            // Etel random
            etel = new Etel(RandomEtelPozicio());

            // Felirat
            feliratCallback("Nyilak: iranyitas. Enter: uj jatek. Cel: egyel minel tobbet.");

            // Timer indul
            elozoIdo = DateTime.Now;
            timer.Start();

            // Elso rajz
            Rajzolas();
        }

        public void BillentyuLenyomas(Key billentyu)
        {
            if (jatekVege)
            {
                if (billentyu == Key.Enter)
                {
                    UjJatekInditasa();
                }
                return;
            }

            // Irany valtas: 4 irany
            // Itt direkt nem hasznalunk fancy input rendszert, orara egyszeru.
            switch (billentyu)
            {
                case Key.Up:
                case Key.W:
                    kigyo.IranyValtas(new Vector(0, -1));
                    break;

                case Key.Down:
                case Key.S:
                    kigyo.IranyValtas(new Vector(0, 1));
                    break;

                case Key.Left:
                case Key.A:
                    kigyo.IranyValtas(new Vector(-1, 0));
                    break;

                case Key.Right:
                case Key.D:
                    kigyo.IranyValtas(new Vector(1, 0));
                    break;

                default:
                    break;
            }
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            // Eltelt ido szamitas (most nem kell fizikailag pontos, de jo szokas)
            var most = DateTime.Now;
            var elteltMs = (most - elozoIdo).TotalMilliseconds;
            elozoIdo = most;

            // Pulzalas (etel neon)
            PulzusFrissites();

            // Mozgas
            kigyo.Lepes(sebesseg);

            // Utkuzes falakkal
            if (FalUtkuzes())
            {
                JatekVegeBeallitas("Game Over: fal. Enter: uj jatek.");
            }

            // Utkuzes sajat testtel
            if (!jatekVege)
            {
                if (TestUtkuzes())
                {
                    JatekVegeBeallitas("Game Over: sajat test. Enter: uj jatek.");
                }
            }

            // Etel megevese
            if (!jatekVege)
            {
                if (EtelMegevese())
                {
                    pont++;
                    pontCallback(pont);

                    // Kigyo no (plusz 8 hossz pont)
                    kigyo.Noveles(8);

                    // Sebesseg kicsit no
                    sebesseg += sebessegNovekedes;

                    // Uj etel
                    etel.UjPozicio(RandomEtelPozicio());
                }
            }

            // Rajzolas minden tickben
            Rajzolas();
        }

        private void PulzusFrissites()
        {
            // 0.85 - 1.25 kozott pulzal
            if (pulzusNovekedik)
            {
                pulzus += 0.015;
                if (pulzus >= 1.25)
                {
                    pulzusNovekedik = false;
                }
            }
            else
            {
                pulzus -= 0.015;
                if (pulzus <= 0.85)
                {
                    pulzusNovekedik = true;
                }
            }
        }

        private bool FalUtkuzes()
        {
            var fej = kigyo.Fej();

            // Fal: a fej sugarat is figyelembe vesszuk
            if (fej.X < fejSugar) return true;
            if (fej.Y < fejSugar) return true;
            if (fej.X > vaszonSzelesseg - fejSugar) return true;
            if (fej.Y > vaszonMagassag - fejSugar) return true;

            return false;
        }

        private bool TestUtkuzes()
        {
            // A fej ne utkozzon a kozvetlen 6-8 szegmenssel, mert folytonos mozgásnal hamisan jelezhet.
            // Ez egy ora-barat trukk: a fejet osszevetjuk a test tavolabbi pontjaival.
            var fej = kigyo.Fej();

            // Ha a test rovid, nincs mit nezni
            if (kigyo.TestPontok.Count < 25)
            {
                return false;
            }

            // A fej tavolsagat ellenorizzuk a test “hatso” reszehez
            for (int i = 12; i < kigyo.TestPontok.Count; i++)
            {
                var p = kigyo.TestPontok[i];
                double tav = Tavolsag(fej, p);

                // Ha tul kozel, akkor utes
                if (tav < fejSugar * 1.1)
                {
                    return true;
                }
            }

            return false;
        }

        private bool EtelMegevese()
        {
            var fej = kigyo.Fej();
            var etelPont = etel.Pozicio;

            double tav = Tavolsag(fej, etelPont);

            // Ha kozel van az etelhez, akkor “megeszi”
            if (tav < utesTav)
            {
                return true;
            }

            return false;
        }

        private double Tavolsag(Point a, Point b)
        {
            double dx = a.X - b.X;
            double dy = a.Y - b.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        private void JatekVegeBeallitas(string szoveg)
        {
            jatekVege = true;
            timer.Stop();
            feliratCallback(szoveg);
        }

        private Point RandomEtelPozicio()
        {
            // Etel ne a falra keruljon, legyen beljebb
            double szel = 40;
            double mag = 40;

            // Probalkozunk nehanyszor, hogy ne a kigyo testere essen
            for (int probalkozas = 0; probalkozas < 200; probalkozas++)
            {
                double x = veletlen.NextDouble() * (vaszonSzelesseg - 2 * szel) + szel;
                double y = veletlen.NextDouble() * (vaszonMagassag - 2 * mag) + mag;

                var jelolt = new Point(x, y);

                bool tulKozeleben = kigyo.TestPontok.Any(p => Tavolsag(p, jelolt) < 22);
                if (!tulKozeleben)
                {
                    return jelolt;
                }
            }

            // Ha nem talaltunk idealisat, visszaadunk egy randomot
            double rx = veletlen.NextDouble() * (vaszonSzelesseg - 80) + 40;
            double ry = veletlen.NextDouble() * (vaszonMagassag - 80) + 40;
            return new Point(rx, ry);
        }

        private void Rajzolas()
        {
            vaszon.Children.Clear();

            // Hatter diszkret “keret” neon vonallal
            RajzKeretesGlow();

            // Etel rajzolas (pulzalo)
            RajzEtel(etel.Pozicio);

            // Kigyo rajzolas: fej nagyobb, test “fade”
            RajzKigyo();

            // Ha vege, rajzolunk egy nagy feliratot a canvasra is
            if (jatekVege)
            {
                RajzGameOverSzoveg();
            }
        }

        private void RajzKeretesGlow()
        {
            // Kulso keret
            var keret = new Rectangle();
            keret.Width = vaszonSzelesseg;
            keret.Height = vaszonMagassag;
            keret.StrokeThickness = 2;
            keret.Stroke = new SolidColorBrush(Color.FromRgb(40, 180, 220));
            keret.Opacity = 0.30;

            Canvas.SetLeft(keret, 0);
            Canvas.SetTop(keret, 0);
            vaszon.Children.Add(keret);

            // Belso halvany vonal, hogy “neon” legyen
            var keret2 = new Rectangle();
            keret2.Width = vaszonSzelesseg - 6;
            keret2.Height = vaszonMagassag - 6;
            keret2.StrokeThickness = 1;
            keret2.Stroke = new SolidColorBrush(Color.FromRgb(140, 240, 255));
            keret2.Opacity = 0.18;

            Canvas.SetLeft(keret2, 3);
            Canvas.SetTop(keret2, 3);
            vaszon.Children.Add(keret2);
        }

        private void RajzEtel(Point pozicio)
        {
            // “Glow” kor nagyobb, atlatszo
            double glowSugar = etelSugar * 3.2 * pulzus;

            var glow = new Ellipse();
            glow.Width = glowSugar * 2;
            glow.Height = glowSugar * 2;
            glow.Fill = new SolidColorBrush(Color.FromRgb(255, 80, 220));
            glow.Opacity = 0.10;

            Canvas.SetLeft(glow, pozicio.X - glowSugar);
            Canvas.SetTop(glow, pozicio.Y - glowSugar);
            vaszon.Children.Add(glow);

            // Etel kor
            double sugar = etelSugar * pulzus;

            var e = new Ellipse();
            e.Width = sugar * 2;
            e.Height = sugar * 2;
            e.Fill = new SolidColorBrush(Color.FromRgb(255, 80, 220));
            e.Opacity = 0.95;

            Canvas.SetLeft(e, pozicio.X - sugar);
            Canvas.SetTop(e, pozicio.Y - sugar);
            vaszon.Children.Add(e);
        }

        private void RajzKigyo()
        {
            // Test pontok
            // A lista eleje a fej, a vege a farok.
            for (int i = 0; i < kigyo.TestPontok.Count; i++)
            {
                var p = kigyo.TestPontok[i];

                bool fejE = (i == 0);

                // Fade: minel hatrebb, annal atlatszobb
                double arany = 1.0 - (i / (double)kigyo.TestPontok.Count);
                double opacity = 0.18 + arany * 0.82;

                // Meret: fej nagyobb, test kisebb
                double sugar = fejE ? fejSugar : fejSugar * 0.72;

                // Fej kap extra glow-t
                if (fejE)
                {
                    RajzFejGlow(p, sugar);
                }

                var kor = new Ellipse();
                kor.Width = sugar * 2;
                kor.Height = sugar * 2;

                // Neon kék
                kor.Fill = new SolidColorBrush(Color.FromRgb(80, 210, 255));
                kor.Opacity = opacity;

                Canvas.SetLeft(kor, p.X - sugar);
                Canvas.SetTop(kor, p.Y - sugar);
                vaszon.Children.Add(kor);
            }
        }

        private void RajzFejGlow(Point p, double sugar)
        {
            // Fej glow: nagyobb kor, atlatszo
            double glowSugar = sugar * 2.8;

            var glow = new Ellipse();
            glow.Width = glowSugar * 2;
            glow.Height = glowSugar * 2;
            glow.Fill = new SolidColorBrush(Color.FromRgb(80, 210, 255));
            glow.Opacity = 0.10;

            Canvas.SetLeft(glow, p.X - glowSugar);
            Canvas.SetTop(glow, p.Y - glowSugar);
            vaszon.Children.Add(glow);
        }

        private void RajzGameOverSzoveg()
        {
            var t = new TextBlock();
            t.Text = "GAME OVER";
            t.FontSize = 52;
            t.FontWeight = FontWeights.Bold;
            t.Foreground = new SolidColorBrush(Color.FromRgb(255, 90, 90));
            t.Opacity = 0.90;

            // Kozepre
            Canvas.SetLeft(t, vaszonSzelesseg / 2.0 - 160);
            Canvas.SetTop(t, vaszonMagassag / 2.0 - 60);
            vaszon.Children.Add(t);

            var t2 = new TextBlock();
            t2.Text = "Enter: uj jatek";
            t2.FontSize = 18;
            t2.Foreground = new SolidColorBrush(Color.FromRgb(230, 230, 230));
            t2.Opacity = 0.85;

            Canvas.SetLeft(t2, vaszonSzelesseg / 2.0 - 70);
            Canvas.SetTop(t2, vaszonMagassag / 2.0 + 5);
            vaszon.Children.Add(t2);
        }
    }
}
