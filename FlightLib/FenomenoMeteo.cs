using System;
using System.Collections.Generic;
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

        public struct CirculoEnvolvente
        {
            public double X;
            public double Y;
            public double Radio;
            public double TiempoPaso;

            // Construye un círculo de cobertura de la envolvente meteorológica (parámetros: x, y, radio, tiempoPaso; no devuelve nada)
            public CirculoEnvolvente(double x, double y, double radio, double tiempoPaso)
            {
                this.X = x;
                this.Y = y;
                this.Radio = radio;
                this.TiempoPaso = tiempoPaso;
            }
        }

        // Construye un fenómeno meteorológico dinámico con posición, vector de viento, radio máximo y ciclo de vida (parámetros: id, tipo, x, y, vx, vy, radioMaximo, duracionTotalCiclos; no devuelve nada)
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

        // Devuelve el identificador único del fenómeno meteorológico (sin parámetros; devuelve: string)
        public string GetId() { return this.id; }

        // Devuelve el tipo de fenómeno: TORMENTA, TORNADO o NIEBLA (sin parámetros; devuelve: string)
        public string GetTipo() { return this.tipo; }

        // Devuelve la posición actual del centro del fenómeno (sin parámetros; devuelve: Position)
        public Position GetPosicion() { return this.posicion; }

        // Devuelve la componente X de la velocidad de desplazamiento del fenómeno (sin parámetros; devuelve: double)
        public double GetVx() { return this.vx; }

        // Devuelve la componente Y de la velocidad de desplazamiento del fenómeno (sin parámetros; devuelve: double)
        public double GetVy() { return this.vy; }

        // Devuelve el radio efectivo actual del fenómeno (sin parámetros; devuelve: double)
        public double GetRadioActual() { return this.radioActual; }

        // Devuelve el radio máximo que puede alcanzar en fase de madurez (sin parámetros; devuelve: double)
        public double GetRadioMaximo() { return this.radioMaximo; }

        // Devuelve la intensidad normalizada entre 0.0 y 1.0 (sin parámetros; devuelve: double)
        public double GetIntensidad() { return this.intensidad; }

        // Devuelve el número de ciclos transcurridos desde su aparición (sin parámetros; devuelve: int)
        public int GetCicloActual() { return this.cicloActual; }

        // Devuelve la duración total de vida del fenómeno en ciclos (sin parámetros; devuelve: int)
        public int GetDuracionTotal() { return this.duracionTotalCiclos; }

        // Devuelve la fase evolutiva actual: FORMACION, MADUREZ, DISIPACION o FINALIZADO (sin parámetros; devuelve: string)
        public string GetFase() { return this.fase; }

        // Restaura manualmente el estado evolutivo interno del fenómeno al cargar una simulación (parámetros: cicloActual, radioActual, intensidad, fase; no devuelve nada)
        public void RestaurarEstado(int cicloActual, double radioActual, double intensidad, string fase)
        {
            this.cicloActual = cicloActual;
            this.radioActual = radioActual;
            this.intensidad = intensidad;
            this.fase = fase;
        }

        // Indica si el fenómeno ya ha completado su ciclo de vida (sin parámetros; devuelve: bool)
        public bool EstaFinalizado()
        {
            return this.fase == "FINALIZADO";
        }

        // Devuelve el factor de reducción de velocidad que aplica el fenómeno si se atraviesa (sin parámetros; devuelve: double)
        public double ObtenerFactorPenalizacionVelocidad()
        {
            if (this.tipo == "TORNADO") return 0.45;
            if (this.tipo == "TORMENTA") return 0.65;
            return 0.80; // NIEBLA
        }

        // Indica si el fenómeno constituye una zona estrictamente prohibida para el vuelo (sin parámetros; devuelve: bool)
        public bool EsZonaProhibida()
        {
            return this.tipo == "TORMENTA" || this.tipo == "TORNADO";
        }

        // Indica si el fenómeno es evitable de forma opcional según el coste de desvío (sin parámetros; devuelve: bool)
        public bool EsEvitableOpcional()
        {
            return this.tipo == "NIEBLA";
        }

        // Avanza un ciclo la posición, deriva del viento, radio e intensidad del fenómeno (parámetros: duracionCiclo, rng; no devuelve nada)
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

            double amplitudGiro = (this.tipo == "TORNADO") ? 0.35 : 0.14;
            double angulo = Math.Atan2(this.vy, this.vx) + (rng.NextDouble() * 2.0 - 1.0) * amplitudGiro;
            double rapidez = Math.Sqrt(this.vx * this.vx + this.vy * this.vy);
            this.vx = rapidez * Math.Cos(angulo);
            this.vy = rapidez * Math.Sin(angulo);

            this.posicion.SetX(this.posicion.GetX() + this.vx * duracionCiclo);
            this.posicion.SetY(this.posicion.GetY() + this.vy * duracionCiclo);

            double progreso = (double)this.cicloActual / this.duracionTotalCiclos;

            if (progreso < 0.25)
            {
                this.fase = "FORMACION";
                double factorCrec = progreso / 0.25;
                this.radioActual = this.radioMaximo * (0.25 + 0.75 * factorCrec);
                this.intensidad = 0.30 + 0.70 * factorCrec;
            }
            else if (progreso < 0.72)
            {
                this.fase = "MADUREZ";
                double pulsacion = 0.96 + rng.NextDouble() * 0.08;
                this.radioActual = this.radioMaximo * pulsacion;
                this.intensidad = 1.0;
            }
            else
            {
                this.fase = "DISIPACION";
                double factorDisip = 1.0 - ((progreso - 0.72) / 0.28);
                this.radioActual = Math.Max(5.0, this.radioMaximo * factorDisip);
                this.intensidad = Math.Max(0.05, factorDisip);
            }
        }

        // Estima la posición futura del centro del fenómeno transcurrido un tiempo t (parámetros: t; devuelve: Position)
        public Position PosicionFutura(double t)
        {
            return new Position(this.posicion.GetX() + this.vx * t, this.posicion.GetY() + this.vy * t);
        }

        // Estima el radio futuro del fenómeno tras un intervalo t según su fase evolutiva (parámetros: t, duracionCiclo; devuelve: double)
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

        // Comprueba si el segmento rectilíneo entre p1 y p2 invade el área actual del fenómeno más un margen (parámetros: p1, p2, margenExtra; devuelve: bool)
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

        // Precalcula la envolvente de alcance máximo en kPasos pasos de reloj considerando deriva y giro máximo (parámetros: kPasos, duracionCiclo; devuelve: List<CirculoEnvolvente>)
        public List<CirculoEnvolvente> CalcularEnvolventePeorCaso(int kPasos, double duracionCiclo)
        {
            List<CirculoEnvolvente> envolvente = new List<CirculoEnvolvente>();
            if (this.fase == "FINALIZADO")
            {
                return envolvente;
            }

            double amplitudGiro = (this.tipo == "TORNADO") ? 0.35 : 0.14;
            double rapidez = Math.Sqrt(this.vx * this.vx + this.vy * this.vy);
            double desplazamientoPaso = rapidez * duracionCiclo;
            double dispersionAcumulada = 0.0;

            for (int k = 0; k <= kPasos; k++)
            {
                double t = k * duracionCiclo;
                if (this.cicloActual + k >= this.duracionTotalCiclos && k > 0)
                {
                    break;
                }

                Position ck = PosicionFutura(t);
                double rk = (k == 0) ? this.radioActual : RadioFuturo(t, duracionCiclo);
                if (this.fase == "DISIPACION")
                {
                    rk = Math.Max(rk, this.radioActual);
                }

                if (k > 0)
                {
                    double anguloMaxPaso = Math.Min(Math.PI * 0.5, k * amplitudGiro);
                    dispersionAcumulada += desplazamientoPaso * Math.Sin(anguloMaxPaso) * 0.65;
                }

                envolvente.Add(new CirculoEnvolvente(ck.GetX(), ck.GetY(), rk + dispersionAcumulada, t));
            }

            return envolvente;
        }

        // Serializa todos los atributos del fenómeno en una línea separada por punto y coma (sin parámetros; devuelve: string)
        public string Serializar()
        {
            return string.Format(CultureInfo.InvariantCulture,
                "{0};{1};{2};{3};{4};{5};{6};{7};{8};{9};{10};{11}",
                this.id, this.tipo, this.posicion.GetX(), this.posicion.GetY(),
                this.vx, this.vy, this.radioActual, this.radioMaximo,
                this.intensidad, this.cicloActual, this.duracionTotalCiclos, this.fase);
        }

        // Crea una copia independiente exacta del fenómeno meteorológico (sin parámetros; devuelve: FenomenoMeteo)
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