using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlightLib
{
    public class Position
    {
        double x; // Coordenada X en el espacio aéreo 2D
        double y; // Coordenada Y en el espacio aéreo 2D

        // Construye una nueva posición bidimensional con sus coordenadas iniciales (parámetros: x, y; no devuelve nada)
        public Position(double x, double y)
        {
            this.x = x;
            this.y = y;
        }

        // Devuelve el valor actual de la coordenada X (sin parámetros; devuelve: double)
        public double GetX()
        {
            return x;
        }

        // Actualiza el valor de la coordenada X (parámetros: x; no devuelve nada)
        public void SetX(double x)
        {
            this.x = x;
        }

        // Devuelve el valor actual de la coordenada Y (sin parámetros; devuelve: double)
        public double GetY()
        {
            return y;
        }

        // Actualiza el valor de la coordenada Y (parámetros: y; no devuelve nada)
        public void SetY(double y)
        {
            this.y = y;
        }

        // Calcula la distancia euclídea entre esta posición y otra posición destino (parámetros: b; devuelve: double)
        public double Distancia(Position b)
        {
            double resultado = Math.Sqrt((x - b.x) * (x - b.x) + (y - b.y) * (y - b.y));
            return resultado;
        }
    }
}