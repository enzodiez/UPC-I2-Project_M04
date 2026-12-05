using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace FlightLib
{
    public class GestorMeteorologico
    {
        List<FenomenoMeteo> fenomenosActivos;
        List<string> historialEventosMeteo;
        Random rng;
        int contadorIds;
        bool generacionAleatoriaActiva;
        double probabilidadAparicionCiclo;
        int maximoFenomenosSimultaneos;
        int totalFenomenosGenerados;

        // Inicializa el gestor meteorológico con parámetros estocásticos por defecto para un sector de 1500x1000
        public GestorMeteorologico()
        {
            this.fenomenosActivos = new List<FenomenoMeteo>();
            this.historialEventosMeteo = new List<string>();
            this.rng = new Random();
            this.contadorIds = 1;
            this.generacionAleatoriaActiva = true;
            this.probabilidadAparicionCiclo = 0.12; // 12% por ciclo si el cielo está despejado
            this.maximoFenomenosSimultaneos = 4;
            this.totalFenomenosGenerados = 0;
        }

        // Getters y configuración
        public List<FenomenoMeteo> GetFenomenosActivos() { return this.fenomenosActivos; }
        public List<string> GetHistorialEventos() { return this.historialEventosMeteo; }
        public int GetTotalGenerados() { return this.totalFenomenosGenerados; }
        public bool EsGeneracionAleatoriaActiva() { return this.generacionAleatoriaActiva; }

        // Activa o desactiva la aparición espontánea de fenómenos meteorológicos durante la simulación
        public void SetGeneracionAleatoria(bool activa)
        {
            this.generacionAleatoriaActiva = activa;
        }

        // Elimina todos los fenómenos activos y reinicia el historial atmosférico
        public void LimpiarTodo()
        {
            this.fenomenosActivos.Clear();
            this.historialEventosMeteo.Clear();
            this.contadorIds = 1;
            this.totalFenomenosGenerados = 0;
        }

        // Añade manualmente o desde fichero un fenómeno meteorológico al espacio aéreo
        public void AgregarFenomeno(FenomenoMeteo fenomeno)
        {
            if (fenomeno != null)
            {
                this.fenomenosActivos.Add(fenomeno);
                this.totalFenomenosGenerados++;
                this.historialEventosMeteo.Add("Alta fenómeno " + fenomeno.GetId() + " (" + fenomeno.GetTipo() + ") en (" +
                    Math.Round(fenomeno.GetPosicion().GetX(), 0) + ", " + Math.Round(fenomeno.GetPosicion().GetY(), 0) + ")");
            }
        }

        // Genera inmediatamente un fenómeno aleatorio realista (Tormenta, Tornado o Niebla) dentro de los límites del radar
        public FenomenoMeteo GenerarFenomenoAleatorio(double anchoMapa, double altoMapa)
        {
            double tiro = this.rng.NextDouble();
            string tipo = "TORMENTA";
            double radioMax = this.rng.Next(85, 135);
            double rapidez = 1.5 + this.rng.NextDouble() * 2.5;
            int duracion = this.rng.Next(28, 52);

            if (tiro < 0.25)
            {
                tipo = "TORNADO";
                radioMax = this.rng.Next(35, 55);
                rapidez = 4.5 + this.rng.NextDouble() * 4.0;
                duracion = this.rng.Next(18, 32);
            }
            else if (tiro > 0.72)
            {
                tipo = "NIEBLA";
                radioMax = this.rng.Next(100, 155);
                rapidez = 0.6 + this.rng.NextDouble() * 1.4;
                duracion = this.rng.Next(35, 65);
            }

            double x = this.rng.Next(180, (int)Math.Max(250, anchoMapa - 180));
            double y = this.rng.Next(150, (int)Math.Max(220, altoMapa - 150));
            double angulo = this.rng.NextDouble() * 2.0 * Math.PI;
            double vx = rapidez * Math.Cos(angulo);
            double vy = rapidez * Math.Sin(angulo);

            string id = tipo.Substring(0, 3) + "-" + this.contadorIds;
            this.contadorIds++;

            FenomenoMeteo nuevo = new FenomenoMeteo(id, tipo, x, y, vx, vy, radioMax, duracion);
            AgregarFenomeno(nuevo);
            return nuevo;
        }

        // Evoluciona un ciclo todos los fenómenos activos, elimina los disipados y genera nuevos fenómenos aleatorios si procede
        public bool ActualizarCiclo(double duracionCiclo, double anchoMapa, double altoMapa)
        {
            bool huboCambiosImportantes = false;

            for (int i = this.fenomenosActivos.Count - 1; i >= 0; i--)
            {
                FenomenoMeteo f = this.fenomenosActivos[i];
                string faseAnterior = f.GetFase();
                f.EvolucionarCiclo(duracionCiclo, this.rng);

                if (f.GetFase() != faseAnterior)
                {
                    huboCambiosImportantes = true;
                    this.historialEventosMeteo.Add(f.GetId() + " cambia de fase: " + faseAnterior + " -> " + f.GetFase());
                }

                // Si sale completamente del espacio aéreo o finaliza su disipación, se retira
                double px = f.GetPosicion().GetX();
                double py = f.GetPosicion().GetY();
                if (f.EstaFinalizado() || px < -100 || px > anchoMapa + 100 || py < -100 || py > altoMapa + 100)
                {
                    this.historialEventosMeteo.Add(f.GetId() + " (" + f.GetTipo() + ") disipado/salido del sector.");
                    this.fenomenosActivos.RemoveAt(i);
                    huboCambiosImportantes = true;
                }
            }

            // Proceso estocástico de nacimiento de nuevos fenómenos
            if (this.generacionAleatoriaActiva && this.fenomenosActivos.Count < this.maximoFenomenosSimultaneos)
            {
                // Si no hay ningún fenómeno activo aumentamos la probabilidad inicial para garantizar dinamismo temprano
                double probEfectiva = (this.fenomenosActivos.Count == 0) ? 0.35 : this.probabilidadAparicionCiclo;
                if (this.rng.NextDouble() < probEfectiva)
                {
                    GenerarFenomenoAleatorio(anchoMapa, altoMapa);
                    huboCambiosImportantes = true;
                }
            }

            return huboCambiosImportantes;
        }

        // Valida y carga una única línea de un fichero meteorológico (formato: TIPO,X,Y,VX,VY,RADIO_MAX,DURACION)
        public bool CargarUnaLineaMeteo(string linea)
        {
            if (string.IsNullOrWhiteSpace(linea) || linea.Trim().StartsWith("#"))
            {
                return false;
            }

            try
            {
                string[] datos = linea.Split(',');
                if (datos.Length != 7)
                {
                    return false;
                }

                string tipo = datos[0].Trim().ToUpper();
                if (tipo != "TORMENTA" && tipo != "TORNADO" && tipo != "NIEBLA")
                {
                    return false;
                }

                double x = Convert.ToDouble(datos[1].Trim(), CultureInfo.InvariantCulture);
                double y = Convert.ToDouble(datos[2].Trim(), CultureInfo.InvariantCulture);
                double vx = Convert.ToDouble(datos[3].Trim(), CultureInfo.InvariantCulture);
                double vy = Convert.ToDouble(datos[4].Trim(), CultureInfo.InvariantCulture);
                double radioMax = Convert.ToDouble(datos[5].Trim(), CultureInfo.InvariantCulture);
                int duracion = Convert.ToInt32(datos[6].Trim(), CultureInfo.InvariantCulture);

                if (x < 0 || y < 0 || radioMax <= 5 || duracion < 6)
                {
                    return false;
                }

                string id = tipo.Substring(0, 3) + "-" + this.contadorIds;
                this.contadorIds++;
                AgregarFenomeno(new FenomenoMeteo(id, tipo, x, y, vx, vy, radioMax, duracion));
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Reconstruye un fenómeno meteorológico completo desde una línea serializada de guardar simulación
        public bool RestaurarFenomenoDesdeLinea(string lineaSerializada)
        {
            try
            {
                string[] d = lineaSerializada.Split(';');
                if (d.Length != 12)
                {
                    return false;
                }

                string id = d[0].Trim();
                string tipo = d[1].Trim();
                double x = Convert.ToDouble(d[2], CultureInfo.InvariantCulture);
                double y = Convert.ToDouble(d[3], CultureInfo.InvariantCulture);
                double vx = Convert.ToDouble(d[4], CultureInfo.InvariantCulture);
                double vy = Convert.ToDouble(d[5], CultureInfo.InvariantCulture);
                double radioAct = Convert.ToDouble(d[6], CultureInfo.InvariantCulture);
                double radioMax = Convert.ToDouble(d[7], CultureInfo.InvariantCulture);
                double intensidad = Convert.ToDouble(d[8], CultureInfo.InvariantCulture);
                int cicloAct = Convert.ToInt32(d[9], CultureInfo.InvariantCulture);
                int durTotal = Convert.ToInt32(d[10], CultureInfo.InvariantCulture);
                string fase = d[11].Trim();

                FenomenoMeteo f = new FenomenoMeteo(id, tipo, x, y, vx, vy, radioMax, durTotal);
                f.RestaurarEstado(cicloAct, radioAct, intensidad, fase);
                this.fenomenosActivos.Add(f);
                this.contadorIds++;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}