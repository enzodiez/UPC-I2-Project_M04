using System;
using System.Collections.Generic;
using System.Globalization;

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
        double factorAleatoriedad;
        int maximoFenomenosSimultaneos;
        int totalFenomenosGenerados;

        // Inicializa el gestor meteorológico con parámetros estocásticos por defecto (sin parámetros; no devuelve nada)
        public GestorMeteorologico()
        {
            this.fenomenosActivos = new List<FenomenoMeteo>();
            this.historialEventosMeteo = new List<string>();
            this.rng = new Random();
            this.contadorIds = 1;
            this.generacionAleatoriaActiva = true;
            this.probabilidadAparicionCiclo = 0.30;
            this.factorAleatoriedad = 1.0;
            this.maximoFenomenosSimultaneos = 6;
            this.totalFenomenosGenerados = 0;
        }

        // Devuelve la lista de fenómenos meteorológicos actualmente activos en el sector (sin parámetros; devuelve: List<FenomenoMeteo>)
        public List<FenomenoMeteo> GetFenomenosActivos() { return this.fenomenosActivos; }

        // Devuelve la bitácora cronológica de altas, cambios de fase y disipaciones meteorológicas (sin parámetros; devuelve: List<string>)
        public List<string> GetHistorialEventos() { return this.historialEventosMeteo; }

        // Devuelve el contador histórico de fenómenos generados durante la sesión (sin parámetros; devuelve: int)
        public int GetTotalGenerados() { return this.totalFenomenosGenerados; }

        // Indica si la generación automática aleatoria de fenómenos está habilitada (sin parámetros; devuelve: bool)
        public bool EsGeneracionAleatoriaActiva() { return this.generacionAleatoriaActiva; }

        // Activa o desactiva la aparición automática aleatoria de fenómenos (parámetros: activa; no devuelve nada)
        public void SetGeneracionAleatoria(bool activa)
        {
            this.generacionAleatoriaActiva = activa;
        }

        // Devuelve el factor multiplicador de frecuencia meteorológica (sin parámetros; devuelve: double)
        public double GetFactorAleatoriedad() { return this.factorAleatoriedad; }

        // Establece el factor de frecuencia meteorológica acotado entre 0.0 y 2.5 (parámetros: factor; no devuelve nada)
        public void SetFactorAleatoriedad(double factor)
        {
            this.factorAleatoriedad = Math.Max(0.0, Math.Min(2.5, factor));
        }

        // Genera un fenómeno concreto en las coordenadas especificadas mediante clic manual en el radar (parámetros: tipo, x, y; devuelve: FenomenoMeteo)
        public FenomenoMeteo GenerarFenomenoEnPosicion(string tipo, double x, double y)
        {
            if (string.IsNullOrWhiteSpace(tipo)) return null;
            string tipoNorm = tipo.Trim().ToUpper();
            if (tipoNorm != "TORMENTA" && tipoNorm != "TORNADO" && tipoNorm != "NIEBLA") return null;

            double radioMax = this.rng.Next(55, 88);
            double rapidez = 1.0 + this.rng.NextDouble() * 1.8;
            int duracion = this.rng.Next(26, 44);

            if (tipoNorm == "TORNADO")
            {
                radioMax = this.rng.Next(28, 42);
                rapidez = 2.5 + this.rng.NextDouble() * 2.2;
                duracion = this.rng.Next(18, 28);
            }
            else if (tipoNorm == "NIEBLA")
            {
                radioMax = this.rng.Next(75, 110);
                rapidez = 0.5 + this.rng.NextDouble() * 1.0;
                duracion = this.rng.Next(32, 55);
            }

            double angulo = this.rng.NextDouble() * 2.0 * Math.PI;
            double vx = rapidez * Math.Cos(angulo);
            double vy = rapidez * Math.Sin(angulo);

            string id = tipoNorm.Substring(0, 3) + "-" + this.contadorIds;
            this.contadorIds++;

            FenomenoMeteo nuevo = new FenomenoMeteo(id, tipoNorm, x, y, vx, vy, radioMax, duracion);
            AgregarFenomeno(nuevo);
            return nuevo;
        }

        // Elimina todos los fenómenos activos, reinicia contadores y limpia la bitácora meteorológica (sin parámetros; no devuelve nada)
        public void LimpiarTodo()
        {
            this.fenomenosActivos.Clear();
            this.historialEventosMeteo.Clear();
            this.contadorIds = 1;
            this.totalFenomenosGenerados = 0;
        }

        // Registra un fenómeno meteorológico en la lista activa y anota su alta en el historial (parámetros: fenomeno; no devuelve nada)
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

        // Crea un fenómeno meteorológico aleatorio evitando aparecer encima de aeronaves activas (parámetros: anchoMapa, altoMapa, vuelosActivos; devuelve: FenomenoMeteo)
        public FenomenoMeteo GenerarFenomenoAleatorio(double anchoMapa, double altoMapa, List<FlightPlan> vuelosActivos)
        {
            double tiro = this.rng.NextDouble();
            string tipo = "TORMENTA";
            double radioMax = this.rng.Next(55, 88);
            double rapidez = 1.0 + this.rng.NextDouble() * 1.8;
            int duracion = this.rng.Next(26, 44);

            if (tiro < 0.28)
            {
                tipo = "TORNADO";
                radioMax = this.rng.Next(28, 42);
                rapidez = 2.5 + this.rng.NextDouble() * 2.2;
                duracion = this.rng.Next(18, 28);
            }
            else if (tiro > 0.72)
            {
                tipo = "NIEBLA";
                radioMax = this.rng.Next(75, 110);
                rapidez = 0.5 + this.rng.NextDouble() * 1.0;
                duracion = this.rng.Next(32, 55);
            }

            double x = this.rng.Next(150, (int)Math.Max(220, anchoMapa - 150));
            double y = this.rng.Next(120, (int)Math.Max(180, altoMapa - 120));

            if (vuelosActivos != null && vuelosActivos.Count > 0)
            {
                double radioInicial = radioMax * 0.25;
                double distanciaMinima = radioInicial + 105.0;

                for (int intento = 0; intento < 80; intento++)
                {
                    double candX = this.rng.Next(150, (int)Math.Max(220, anchoMapa - 150));
                    double candY = this.rng.Next(120, (int)Math.Max(180, altoMapa - 120));
                    Position candPos = new Position(candX, candY);

                    bool cercaDeAvion = false;
                    for (int i = 0; i < vuelosActivos.Count; i++)
                    {
                        FlightPlan av = vuelosActivos[i];
                        if (av.EnDestino()) continue;

                        if (candPos.Distancia(av.GetCurrentPosition()) < distanciaMinima ||
                            candPos.Distancia(av.PosicionEnTiempo(1.5)) < distanciaMinima)
                        {
                            cercaDeAvion = true;
                            break;
                        }
                    }

                    if (!cercaDeAvion)
                    {
                        x = candX;
                        y = candY;
                        break;
                    }
                }
            }

            double angulo = this.rng.NextDouble() * 2.0 * Math.PI;
            double vx = rapidez * Math.Cos(angulo);
            double vy = rapidez * Math.Sin(angulo);

            string id = tipo.Substring(0, 3) + "-" + this.contadorIds;
            this.contadorIds++;

            FenomenoMeteo nuevo = new FenomenoMeteo(id, tipo, x, y, vx, vy, radioMax, duracion);
            AgregarFenomeno(nuevo);
            return nuevo;
        }

        // Actualiza un ciclo de la atmósfera sin restricción de proximidad a aeronaves (parámetros: duracionCiclo, anchoMapa, altoMapa; devuelve: bool)
        public bool ActualizarCiclo(double duracionCiclo, double anchoMapa, double altoMapa)
        {
            return ActualizarCiclo(duracionCiclo, anchoMapa, altoMapa, null);
        }

        // Evoluciona todos los fenómenos activos un ciclo, purga los finalizados y genera nuevos si corresponde (parámetros: duracionCiclo, anchoMapa, altoMapa, vuelosActivos; devuelve: bool)
        public bool ActualizarCiclo(double duracionCiclo, double anchoMapa, double altoMapa, List<FlightPlan> vuelosActivos)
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

                double px = f.GetPosicion().GetX();
                double py = f.GetPosicion().GetY();
                if (f.EstaFinalizado() || px < -100 || px > anchoMapa + 100 || py < -100 || py > altoMapa + 100)
                {
                    this.historialEventosMeteo.Add(f.GetId() + " (" + f.GetTipo() + ") disipado/salido del sector.");
                    this.fenomenosActivos.RemoveAt(i);
                    huboCambiosImportantes = true;
                }
            }

            if (this.generacionAleatoriaActiva && this.factorAleatoriedad > 0.0 && this.fenomenosActivos.Count < this.maximoFenomenosSimultaneos)
            {
                double baseProb = (this.fenomenosActivos.Count < 2) ? 0.65 : this.probabilidadAparicionCiclo;
                double probEfectiva = Math.Min(0.95, baseProb * this.factorAleatoriedad);
                if (this.rng.NextDouble() < probEfectiva)
                {
                    if (GenerarFenomenoAleatorio(anchoMapa, altoMapa, vuelosActivos) != null)
                    {
                        huboCambiosImportantes = true;
                    }
                }
            }

            return huboCambiosImportantes;
        }

        // Parsea una línea CSV de escenario meteorológico y añade el fenómeno al sector (parámetros: linea; devuelve: bool)
        public bool CargarUnaLineaMeteo(string linea)
        {
            if (string.IsNullOrWhiteSpace(linea) || linea.Trim().StartsWith("#"))
            {
                return false;
            }

            try
            {
                string[] datos = linea.Split(',');
                if (datos.Length != 7) return false;

                string tipo = datos[0].Trim().ToUpper();
                if (tipo != "TORMENTA" && tipo != "TORNADO" && tipo != "NIEBLA") return false;

                double x = Convert.ToDouble(datos[1].Trim(), CultureInfo.InvariantCulture);
                double y = Convert.ToDouble(datos[2].Trim(), CultureInfo.InvariantCulture);
                double vx = Convert.ToDouble(datos[3].Trim(), CultureInfo.InvariantCulture);
                double vy = Convert.ToDouble(datos[4].Trim(), CultureInfo.InvariantCulture);
                double radioMax = Convert.ToDouble(datos[5].Trim(), CultureInfo.InvariantCulture);
                int duracion = Convert.ToInt32(datos[6].Trim(), CultureInfo.InvariantCulture);

                if (x < 0 || y < 0 || radioMax <= 5 || duracion < 6) return false;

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

        // Restaura un fenómeno meteorológico activo a partir de su línea serializada en un guardado de simulación (parámetros: lineaSerializada; devuelve: bool)
        public bool RestaurarFenomenoDesdeLinea(string lineaSerializada)
        {
            try
            {
                string[] d = lineaSerializada.Split(';');
                if (d.Length != 12) return false;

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