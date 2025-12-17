using System.Windows;

namespace SnakeTeacher.Jatek
{
    // A kigyo a testpontok listaja.
    // Az elso elem a fej.
    public class Kigyo
    {
        // Test pontok (fej az index 0)
        public List<Point> TestPontok { get; private set; }
        // Irany vektor (csak 4 irany)
        public Vector Irany { get; private set; }

        // Mennyi legyen a cel hossz (noveledeshez)
        public int CelHossz { get; private set; }

        public Kigyo(Point kezdoPozicio, int kezdoHossz, Vector kezdoIrany)
        {
            TestPontok = new List<Point>();

            // Kezdo test: a fej moge rajzoljuk a pontokat
            // Pl. jobbra indul: a test balra nyulik
            Irany = kezdoIrany;
            CelHossz = kezdoHossz;

            TestPontok.Add(kezdoPozicio);

            for (int i = 1; i < kezdoHossz; i++)
            {
                // A test pontok egymas mogott legyenek
                var pont = new Point(
                    kezdoPozicio.X - kezdoIrany.X * i,
                    kezdoPozicio.Y - kezdoIrany.Y * i
                );
                TestPontok.Add(pont);
            }
        }

        public void IranyValtas(Vector ujIrany)
        {
            // Ne lehessen 180 fokban visszafordulni (onnan jottel)
            // Ha ujIrany pont az ellenkezoje, akkor ignor.
            if (ujIrany.X == -Irany.X && ujIrany.Y == -Irany.Y)
            {
                // Nem fordulhat vissza
            }
            else
            {
                Irany = ujIrany;
            }
        }

        public void Lepes(double sebesseg)
        {
            // Uj fej pozicioja
            Point regiFej = TestPontok[0];
            Point ujFej = new Point(
                regiFej.X + Irany.X * sebesseg,
                regiFej.Y + Irany.Y * sebesseg
            );

            // Elore beszurjuk az uj fejet
            TestPontok.Insert(0, ujFej);

            // Ha a kigyo hosszabb lett, mint a cel, akkor a veget levagjuk
            while (TestPontok.Count > CelHossz)
            {
                TestPontok.RemoveAt(TestPontok.Count - 1);
            }
        }

        public void Noveles(int pluszHossz)
        {
            CelHossz += pluszHossz;
        }

        public Point Fej()
        {
            return TestPontok[0];
        }
    }
}