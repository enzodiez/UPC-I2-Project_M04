using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace FlightLib
{
    public class GeneradorInformesMision
    {
        // Genera y guarda en disco un informe técnico completo en formato texto legible (.txt) con vuelos, contactos de aerolínea, desvíos, meteorología y bitácora (parámetros: rutaArchivo, listaPlanes, planificador, securityDistance, cycleDuration, db; no devuelve nada)
        public void ExportarInformeTexto(string rutaArchivo, FlightPlanList listaPlanes, PlanificadorTacticoMeteo planificador, double securityDistance, double cycleDuration, Database db = null)
        {
            StringBuilder sb = new StringBuilder();
            GestorMeteorologico meteo = listaPlanes.GetGestorMeteorologico();

            sb.AppendLine("================================================================================");
            sb.AppendLine("   INFORME OPERACIONAL DE CONTROL DE TRÁFICO AÉREO Y METEOROLOGÍA TÁCTICA");
            sb.AppendLine("================================================================================");
            sb.AppendLine("Fecha de emisión       : " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("Distancia de seguridad : " + securityDistance + " NM");
            sb.AppendLine("Duración de ciclo      : " + cycleDuration + " min");
            sb.AppendLine("Vuelos totales         : " + listaPlanes.GetIndex());
            sb.AppendLine("Conflictos residuales  : " + (listaPlanes.CompruebaConflicto(securityDistance) ? "SÍ (Pendientes)" : "0 (Espacio aéreo seguro)"));

            if (planificador != null)
            {
                sb.AppendLine("Replanificaciones ATC  : " + planificador.GetTotalReplanificaciones());
                sb.AppendLine("Conflictos evitados    : " + planificador.GetConflictosEvitadosEnDesvio());
            }

            sb.AppendLine();
            sb.AppendLine("--------------------------------------------------------------------------------");
            sb.AppendLine("1. RESUMEN METEOROLÓGICO DEL SECTOR");
            sb.AppendLine("--------------------------------------------------------------------------------");
            sb.AppendLine("Fenómenos totales registrados : " + meteo.GetTotalGenerados());
            sb.AppendLine("Fenómenos activos al cierre   : " + meteo.GetFenomenosActivos().Count);

            List<FenomenoMeteo> activos = meteo.GetFenomenosActivos();
            for (int i = 0; i < activos.Count; i++)
            {
                FenomenoMeteo f = activos[i];
                sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "  * [{0}] Tipo: {1,-10} | Fase: {2,-10} | Pos: ({3:F1}, {4:F1}) | Radio: {5:F1} | Ciclo: {6}/{7}",
                    f.GetId(), f.GetTipo(), f.GetFase(),
                    f.GetPosicion().GetX(), f.GetPosicion().GetY(),
                    f.GetRadioActual(), f.GetCicloActual(), f.GetDuracionTotal()));
            }

            sb.AppendLine();
            sb.AppendLine("--------------------------------------------------------------------------------");
            sb.AppendLine("2. TELEMETRÍA Y MÉTRICAS POR AERONAVE");
            sb.AppendLine("--------------------------------------------------------------------------------");

            double sumaExtraKm = 0.0;
            double sumaRetrasoMin = 0.0;
            int sumaDesvios = 0;

            for (int i = 0; i < listaPlanes.GetIndex(); i++)
            {
                FlightPlan fp = listaPlanes.GetFlightPlan(i);
                double extraKm = fp.GetDistanciaExtraDesvio();
                double retraso = fp.GetRetrasoAcumuladoMinutos();
                int desvios = fp.GetNumeroDesvios();

                sumaExtraKm += extraKm;
                sumaRetrasoMin += Math.Max(0.0, retraso);
                sumaDesvios += desvios;

                (string telefono, string email) = ObtenerContactoAerolinea(db, fp.GetCompany());

                sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "Vuelo {0,-8} ({1,-12}) | Estado: {2,-10} | Vel.Nom/Act: {3:F0}/{4:F0} kts | Desvíos: {5} | Extra: +{6:F1} NM | Retraso: {7:F1} min",
                    fp.GetId(), fp.GetCompany(),
                    fp.EnDestino() ? "ATERRIZADO" : (fp.EstaEnDesvio() ? "EN DESVÍO" : "EN RUTA"),
                    fp.GetVelocidadNominal(), fp.GetVelocidad(),
                    desvios, extraKm, retraso));

                sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "      Contacto Aerolínea: Tel: {0} | Email: {1}",
                    telefono, email));

                List<string> eventosVuelo = fp.GetHistorialEventosVuelo();
                for (int e = 0; e < eventosVuelo.Count; e++)
                {
                    sb.AppendLine("      -> " + eventosVuelo[e]);
                }
            }

            sb.AppendLine();
            sb.AppendLine("TOTALES ACUMULADOS DEL SECTOR:");
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "  - Maniobras de desvío ejecutadas : {0}", sumaDesvios));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "  - Distancia extra total recorrida: +{0:F2} NM", sumaExtraKm));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                "  - Retraso acumulado en el sector : {0:F2} min", sumaRetrasoMin));

            sb.AppendLine();
            sb.AppendLine("--------------------------------------------------------------------------------");
            sb.AppendLine("3. BITÁCORA CRONOLÓGICA DE EVENTOS ATMOSFÉRICOS Y TÁCTICOS");
            sb.AppendLine("--------------------------------------------------------------------------------");
            List<string> evMeteo = meteo.GetHistorialEventos();
            for (int i = 0; i < evMeteo.Count; i++)
            {
                sb.AppendLine("[METEO] " + evMeteo[i]);
            }

            if (planificador != null)
            {
                List<string> evAtc = planificador.GetBitacoraDecisiones();
                for (int i = 0; i < evAtc.Count; i++)
                {
                    sb.AppendLine("[ATC]   " + evAtc[i]);
                }
            }

            File.WriteAllText(rutaArchivo, sb.ToString(), Encoding.UTF8);
        }

        // Exporta una tabla CSV con las métricas numéricas y datos de contacto de la aerolínea para análisis en Excel (parámetros: rutaArchivo, listaPlanes, db; no devuelve nada)
        public void ExportarMetricasCSV(string rutaArchivo, FlightPlanList listaPlanes, Database db = null)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("ID,Compania,Telefono,Email,Estado,VelNominal,VelActual,DistanciaRecorrida,DistanciaExtraDesvio,TiempoVoladoMin,RetrasoMin,NumeroDesvios");

            for (int i = 0; i < listaPlanes.GetIndex(); i++)
            {
                FlightPlan fp = listaPlanes.GetFlightPlan(i);
                string estado = fp.EnDestino() ? "ATERRIZADO" : (fp.EstaEnDesvio() ? "EN_DESVIO" : "EN_RUTA");
                (string telefono, string email) = ObtenerContactoAerolinea(db, fp.GetCompany());

                sb.AppendLine(string.Format(CultureInfo.InvariantCulture,
                    "{0},{1},{2},{3},{4},{5:F1},{6:F1},{7:F2},{8:F2},{9:F2},{10:F2},{11}",
                    fp.GetId(), fp.GetCompany(), telefono, email, estado,
                    fp.GetVelocidadNominal(), fp.GetVelocidad(),
                    fp.GetDistanciaRealRecorrida(), fp.GetDistanciaExtraDesvio(),
                    fp.GetTiempoRealVolado(), fp.GetRetrasoAcumuladoMinutos(),
                    fp.GetNumeroDesvios()));
            }

            File.WriteAllText(rutaArchivo, sb.ToString(), Encoding.UTF8);
        }

        // Consulta el teléfono y correo electrónico de una aerolínea en la base de datos devolviendo valores por defecto si no está registrada (parámetros: db, compania; devuelve: tupla (string, string))
        private (string, string) ObtenerContactoAerolinea(Database db, string compania)
        {
            if (db == null || string.IsNullOrWhiteSpace(compania))
            {
                return ("No registrado", "No registrado");
            }

            try
            {
                (string tel, string mail) = db.AirlineTelEmail(compania);
                string telFinal = string.IsNullOrWhiteSpace(tel) ? "No registrado" : tel;
                string mailFinal = string.IsNullOrWhiteSpace(mail) ? "No registrado" : mail;
                return (telFinal, mailFinal);
            }
            catch (Exception)
            {
                return ("No disponible", "No disponible");
            }
        }
    }
}