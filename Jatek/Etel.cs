using System.Windows;

namespace SnakeTeacher.Jatek
{
    public class Etel
    {
        public Point Pozicio { get; private set; }

        public Etel(Point pozicio)
        {
            Pozicio = pozicio;
        }

        public void UjPozicio(Point ujPozicio)
        {
            Pozicio = ujPozicio;
        }
    }

}
