using System;
using System.Globalization;

namespace FlightLib
{
    public class WaypointTactico
    {
        Position punto;
        double velocidadTramo;

        // Construye un punto de paso táctico con la velocidad asignada para alcanzarlo (parámetros: x, y, velocidadTramo; no devuelve nada)
        public WaypointTactico(double x, double y, double velocidadTramo)
        {
            this.punto = new Position(x, y);
            this.velocidadTramo = velocidadTramo;
        }

        // Devuelve las coordenadas 2D del waypoint táctico (sin parámetros; devuelve: Position)
        public Position GetPunto()
        {
            return this.punto;
        }

        // Devuelve la velocidad asignada para volar hacia este waypoint (sin parámetros; devuelve: double)
        public double GetVelocidadTramo()
        {
            return this.velocidadTramo;
        }

        // Serializa el waypoint en formato X:Y:VEL para guardar simulaciones (sin parámetros; devuelve: string)
        public string Serializar()
        {
            return string.Format(CultureInfo.InvariantCulture, "{0}:{1}:{2}",
                this.punto.GetX(), this.punto.GetY(), this.velocidadTramo);
        }

        // Reconstruye un waypoint táctico a partir de su representación serializada X:Y:VEL (parámetros: texto; devuelve: WaypointTactico)
        public static WaypointTactico Deserializar(string texto)
        {
            try
            {
                string[] partes = texto.Split(':');
                if (partes.Length != 3)
                {
                    return null;
                }
                double x = Convert.ToDouble(partes[0], CultureInfo.InvariantCulture);
                double y = Convert.ToDouble(partes[1], CultureInfo.InvariantCulture);
                double vel = Convert.ToDouble(partes[2], CultureInfo.InvariantCulture);
                return new WaypointTactico(x, y, vel);
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}