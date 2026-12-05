using System;
using System.Globalization;

namespace FlightLib
{
    public class FenomenoMeteo
    {
        string id;
        string tipo; // "TORMENTA", "TORNADO", "NIEBLA"
        Position posicion;
        double vx;
        double vy;
        double radioActual;
        double radioMaximo;
        double intensidad; // 0.0 a 1.0
        int cicloActual;
        int duracionTotalCiclos;
        string fase; // "FORMACION", "MADUREZ", "DISIPACION", "FINALIZADO"

        // Constructor completo para fenómenos generados aleatoriamente, cargados desde archivo o restaurados de simulación
        public FenomenoMeteo(string id, string tipo, double x, double y, double vx, double vy, double radioMaximo, int duracionTotalCiclos)
        {
            this.id = id;
            this.tipo = tipo.Trim().ToUpper();
            this.posicion = new Position(x, y);
            this.vx = vx;
            this.vy = vy;
            this.radioMaximo = radioMaximo;
            this.duracionTotalCiclos = (duracionTotalCiclos < 6) ? 6 : duracionTotalCiclos;
            this.cicloActual = 0;
            this.fase = "FORMACION";
            this.radioActual = this.radioMaximo * 0.25;
            this.intensidad = 0.30;
        }

        // Getters
        public string GetId() { return this.id; }
        public string GetTipo() { return this.tipo; }
        public Position GetPosicion() { return this.posicion; }
        public double GetVx() { return this.vx; }
        public double GetVy() { return this.vy; }
        public double GetRadioActual() { return this.radioActual; }
        public double GetRadioMaximo() { return this.radioMaximo; }
        public double GetIntensidad() { return this.intensidad; }
        public int GetCicloActual() { return this.cicloActual; }
        public int GetDuracionTotal() { return this.duracionTotalCiclos; }
        public string GetFase() { return this.fase; }

        // Restaura el estado interno exacto al cargar una simulación guardada
        public void RestaurarEstado(int cicloActual, double radioActual, double intensidad, string fase)
        {
            this.cicloActual = cicloActual;
            this.radioActual = radioActual;
            this.intensidad = intensidad;
            this.fase = fase;
        }

        // Indica si el fenómeno ya completó su disipación y debe eliminarse del espacio aéreo
        public bool EstaFinalizado()
        {
            return this.fase == "FINALIZADO";
        }

        // Devuelve el factor multiplicativo de penalización de velocidad si una aeronave penetra el núcleo del fenómeno
        public double ObtenerFactorPenalizacionVelocidad()
        {
            if (this.tipo == "TORNADO") return 0.45;
            if (this.tipo == "TORMENTA") return 0.65;
            return 0.80; // NIEBLA
        }

        // Indica si el fenómeno supone peligro convectivo severo prohibido para la navegación aérea (tormenta o tornado)
        public bool EsZonaProhibida()
        {
            return this.tipo == "TORMENTA" || this.tipo == "TORNADO";
        }

        // Evoluciona un ciclo de tiempo: desplaza el fenómeno con perturbación estocástica y actualiza su fase de crecimiento/madurez/disipación
        public void EvolucionarCiclo(double duracionCiclo, Random rng)
        {
            if (this.fase == "FINALIZADO")
            {
                return;
            }

            this.cicloActual++;
            if (this.cicloActual >= this.duracionTotalCiclos)
            {
                this.fase = "FINALIZADO";
                this.radioActual = 0.0;
                this.intensidad = 0.0;
                return;
            }

            // Perturbación estocástica suave en la dirección del viento (mayor erratismo en tornados)
            double amplitudGiro = (this.tipo == "TORNADO") ? 0.35 : 0.14;
            double angulo = Math.Atan2(this.vy, this.vx) + (rng.NextDouble() * 2.0 - 1.0) * amplitudGiro;
            double rapidez = Math.Sqrt(this.vx * this.vx + this.vy * this.vy);
            this.vx = rapidez * Math.Cos(angulo);
            this.vy = rapidez * Math.Sin(angulo);

            this.posicion.SetX(this.posicion.GetX() + this.vx * duracionCiclo);
            this.posicion.SetY(this.posicion.GetY() + this.vy * duracionCiclo);

            // Cálculo de progreso normalizado [0.0, 1.0] para determinar la fase de vida
            double progreso = (double)this.cicloActual / this.duracionTotalCiclos;

            if (progreso < 0.25)
            {
                // Fase 1: Formación y crecimiento progresivo (25% -> 100% del radio)
                this.fase = "FORMACION";
                double factorCrec = progreso / 0.25;
                this.radioActual = this.radioMaximo * (0.25 + 0.75 * factorCrec);
                this.intensidad = 0.30 + 0.70 * factorCrec;
            }
            else if (progreso < 0.72)
            {
                // Fase 2: Madurez plena con ligeras pulsaciones atmosféricas
                this.fase = "MADUREZ";
                double pulsacion = 0.96 + rng.NextDouble() * 0.08;
                this.radioActual = this.radioMaximo * pulsacion;
                this.intensidad = 1.0;
            }
            else
            {
                // Fase 3: Disipación gradual hasta desaparecer
                this.fase = "DISIPACION";
                double factorDisip = 1.0 - ((progreso - 0.72) / 0.28);
                this.radioActual = Math.Max(5.0, this.radioMaximo * factorDisip);
                this.intensidad = Math.Max(0.05, factorDisip);
            }
        }

        // Proyecta la posición estimada del centro del fenómeno dentro de 't' minutos
        public Position PosicionFutura(double t)
        {
            return new Position(this.posicion.GetX() + this.vx * t, this.posicion.GetY() + this.vy * t);
        }

        // Proyecta el radio estimado del fenómeno dentro de 't' minutos según su curva de crecimiento/disipación
        public double RadioFuturo(double t, double duracionCiclo)
        {
            if (duracionCiclo <= 0) return this.radioActual;
            double ciclosAdelante = t / duracionCiclo;
            double cicloProyectado = this.cicloActual + ciclosAdelante;
            if (cicloProyectado >= this.duracionTotalCiclos)
            {
                return 0.0;
            }

            double progreso = cicloProyectado / this.duracionTotalCiclos;
            if (progreso < 0.25)
            {
                return this.radioMaximo * (0.25 + 0.75 * (progreso / 0.25));
            }
            if (progreso < 0.72)
            {
                return this.radioMaximo;
            }
            double factorDisip = 1.0 - ((progreso - 0.72) / 0.28);
            return Math.Max(0.0, this.radioMaximo * factorDisip);
        }

        // Comprueba si un segmento rectilíneo entre 'p1' y 'p2' intersecta con el área de exclusión del fenómeno
        public bool SegmentoIntersecta(Position p1, Position p2, double margenExtra)
        {
            if (this.fase == "FINALIZADO") return false;

            double dx = p2.GetX() - p1.GetX();
            double dy = p2.GetY() - p1.GetY();
            double lenCuad = dx * dx + dy * dy;

            double t = 0.0;
            if (lenCuad > 0)
            {
                t = ((this.posicion.GetX() - p1.GetX()) * dx + (this.posicion.GetY() - p1.GetY()) * dy) / lenCuad;
                t = Math.Max(0.0, Math.Min(1.0, t));
            }

            Position puntoMasCercano = new Position(p1.GetX() + t * dx, p1.GetY() + t * dy);
            double dist = puntoMasCercano.Distancia(this.posicion);
            return dist < (this.radioActual + margenExtra);
        }

        // Serializa el estado completo del fenómeno en una línea de texto para guardar simulaciones
        public string Serializar()
        {
            return string.Format(CultureInfo.InvariantCulture,
                "{0};{1};{2};{3};{4};{5};{6};{7};{8};{9};{10};{11}",
                this.id, this.tipo, this.posicion.GetX(), this.posicion.GetY(),
                this.vx, this.vy, this.radioActual, this.radioMaximo,
                this.intensidad, this.cicloActual, this.duracionTotalCiclos, this.fase);
        }

        // Crea una copia exacta del fenómeno meteorológico en su instante actual para la pila de historial Undo
        public FenomenoMeteo Clonar()
        {
            FenomenoMeteo copia = new FenomenoMeteo(this.id, this.tipo,
                this.posicion.GetX(), this.posicion.GetY(),
                this.vx, this.vy, this.radioMaximo, this.duracionTotalCiclos);
            copia.RestaurarEstado(this.cicloActual, this.radioActual, this.intensidad, this.fase);
            return copia;
        }
    }
}