using System;
using System.Collections.Generic;
using System.Globalization;

namespace FlightLib
{
    public class FlightPlan
    {
        string id;
        string company;
        Position initialPosition;
        Position currentPosition;
        Position finalPosition;
        bool flightCompleted;
        double velocidad;
        double velocidadNominal;
        double velocidadOriginalArchivo;

        Queue<WaypointTactico> waypointsActivos;
        List<Position> historialRecorrido;
        double velocidadTramoFinal;
        double distanciaRealRecorrida;
        double tiempoRealVolado;
        int numeroDesvios;
        List<string> historialEventosVuelo;
        List<string> fenomenosTrackeados;

        // Construye un plan de vuelo con su identificador, compañía, origen, destino y velocidad inicial (parámetros: id, company, cpx, cpy, fpx, fpy, velocidad; no devuelve nada)
        public FlightPlan(string id, string company, double cpx, double cpy, double fpx, double fpy, double velocidad)
        {
            this.id = id;
            this.company = company;
            this.initialPosition = new Position(cpx, cpy);
            this.currentPosition = new Position(cpx, cpy);
            this.finalPosition = new Position(fpx, fpy);
            this.velocidad = velocidad;
            this.velocidadNominal = velocidad;
            this.velocidadOriginalArchivo = velocidad;
            this.velocidadTramoFinal = velocidad;
            this.flightCompleted = false;

            this.waypointsActivos = new Queue<WaypointTactico>();
            this.historialRecorrido = new List<Position>();
            this.historialRecorrido.Add(this.initialPosition);
            this.distanciaRealRecorrida = 0.0;
            this.tiempoRealVolado = 0.0;
            this.numeroDesvios = 0;
            this.historialEventosVuelo = new List<string>();
            this.fenomenosTrackeados = new List<string>();
        }

        // Devuelve el indicativo o identificador del vuelo (sin parámetros; devuelve: string)
        public string GetId() { return this.id; }

        // Devuelve la velocidad actual de la aeronave en nudos (sin parámetros; devuelve: double)
        public double GetVelocidad() { return this.velocidad; }

        // Indica si la aeronave ya ha llegado a su destino (sin parámetros; devuelve: bool)
        public bool GetFlightCompleted() { return this.flightCompleted; }

        // Devuelve la posición geográfica actual del vuelo (sin parámetros; devuelve: Position)
        public Position GetCurrentPosition() { return this.currentPosition; }

        // Devuelve el nombre de la aerolínea operadora del vuelo (sin parámetros; devuelve: string)
        public string GetCompany() { return this.company; }

        // Devuelve la posición de destino del plan de vuelo (sin parámetros; devuelve: Position)
        public Position GetDestino() { return this.finalPosition; }

        // Devuelve la posición inicial de salida del plan de vuelo (sin parámetros; devuelve: Position)
        public Position GetOrigen() { return this.initialPosition; }

        // Devuelve la velocidad nominal original del plan de vuelo (sin parámetros; devuelve: double)
        public double GetVelocidadNominal() { return this.velocidadNominal; }

        // Actualiza la velocidad nominal del plan de vuelo (parámetros: velocidadNom; no devuelve nada)
        public void SetVelocidadNominal(double velocidadNom) { this.velocidadNominal = velocidadNom; }

        // Devuelve la velocidad prevista para el último tramo hacia destino (sin parámetros; devuelve: double)
        public double GetVelocidadTramoFinal() { return this.velocidadTramoFinal; }

        // Indica si el vuelo sigue actualmente una ruta de desvío con waypoints activos (sin parámetros; devuelve: bool)
        public bool EstaEnDesvio() { return this.waypointsActivos.Count > 0; }

        // Devuelve el número total de maniobras de desvío asignadas al vuelo (sin parámetros; devuelve: int)
        public int GetNumeroDesvios() { return this.numeroDesvios; }

        // Devuelve la distancia total acumulada recorrida por la aeronave (sin parámetros; devuelve: double)
        public double GetDistanciaRealRecorrida() { return this.distanciaRealRecorrida; }

        // Devuelve el tiempo total acumulado en vuelo en minutos (sin parámetros; devuelve: double)
        public double GetTiempoRealVolado() { return this.tiempoRealVolado; }

        // Devuelve la lista cronológica de eventos y maniobras del vuelo (sin parámetros; devuelve: List<string>)
        public List<string> GetHistorialEventosVuelo() { return this.historialEventosVuelo; }

        // Devuelve la lista de posiciones históricas recorridas para dibujar su estela (sin parámetros; devuelve: List<Position>)
        public List<Position> GetHistorialRecorrido() { return this.historialRecorrido; }

        // Devuelve los identificadores de fenómenos meteorológicos que el vuelo está esquivando (sin parámetros; devuelve: List<string>)
        public List<string> GetFenomenosTrackeados() { return this.fenomenosTrackeados; }

        // Actualiza la lista de fenómenos meteorológicos bajo seguimiento para este vuelo (parámetros: ids; no devuelve nada)
        public void SetFenomenosTrackeados(List<string> ids)
        {
            this.fenomenosTrackeados.Clear();
            if (ids != null)
            {
                for (int i = 0; i < ids.Count; i++)
                {
                    if (!this.fenomenosTrackeados.Contains(ids[i]))
                    {
                        this.fenomenosTrackeados.Add(ids[i]);
                    }
                }
            }
        }

        // Calcula la distancia adicional estimada respecto a la ruta directa origen-destino (sin parámetros; devuelve: double)
        public double GetDistanciaExtraDesvio()
        {
            double directa = this.initialPosition.Distancia(this.finalPosition);
            double restanteDirecta = this.currentPosition.Distancia(this.finalPosition);
            double totalEstimada = this.distanciaRealRecorrida + restanteDirecta;
            return Math.Max(0.0, totalEstimada - directa);
        }

        // Calcula el retraso acumulado en minutos frente al tiempo ideal de vuelo directo (sin parámetros; devuelve: double)
        public double GetRetrasoAcumuladoMinutos()
        {
            double tiempoIdeal = this.initialPosition.Distancia(this.finalPosition) * 60.0 / this.velocidadNominal;
            double tiempoRestanteEstimado = TiempoRestante();
            return (this.tiempoRealVolado + tiempoRestanteEstimado) - tiempoIdeal;
        }

        // Devuelve la velocidad original cargada inicialmente desde el fichero o formulario (sin parámetros; devuelve: double)
        public double GetVelocidadOriginalArchivo() { return this.velocidadOriginalArchivo; }

        // Restaura la velocidad actual, nominal y de tramo final al valor original cargado (sin parámetros; no devuelve nada)
        public void RestaurarVelocidadOriginalArchivo()
        {
            this.velocidad = this.velocidadOriginalArchivo;
            this.velocidadNominal = this.velocidadOriginalArchivo;
            this.velocidadTramoFinal = this.velocidadOriginalArchivo;
        }

        // Construye la secuencia de vértices futuros (waypoints activos más destino final) (sin parámetros; devuelve: List<Position>)
        public List<Position> ObtenerPolilineaFutura()
        {
            List<Position> puntos = new List<Position>();
            foreach (WaypointTactico wp in this.waypointsActivos)
            {
                puntos.Add(new Position(wp.GetPunto().GetX(), wp.GetPunto().GetY()));
            }
            puntos.Add(new Position(this.finalPosition.GetX(), this.finalPosition.GetY()));
            return puntos;
        }

        // Establece la velocidad actual del vuelo y del tramo final si no hay desvíos (parámetros: velocidad; no devuelve nada)
        public void SetVelocidad(double velocidad)
        {
            this.velocidad = velocidad;
            if (this.waypointsActivos.Count == 0)
            {
                this.velocidadTramoFinal = velocidad;
            }
        }

        // Marca el vuelo como finalizado o en curso (parámetros: flightCompleted; no devuelve nada)
        public void SetFlightCompleted(bool flightCompleted)
        {
            this.flightCompleted = flightCompleted;
        }

        // Escala proporcionalmente las velocidades de todos los tramos futuros dentro de límites operativos (parámetros: factor; no devuelve nada)
        public void EscalarVelocidadesRuta(double factor)
        {
            if (factor <= 0) return;

            this.velocidad = Math.Max(70.0, Math.Min(650.0, this.velocidad * factor));
            this.velocidadTramoFinal = Math.Max(70.0, Math.Min(650.0, this.velocidadTramoFinal * factor));

            if (this.waypointsActivos.Count > 0)
            {
                Queue<WaypointTactico> nuevaCola = new Queue<WaypointTactico>();
                foreach (WaypointTactico wp in this.waypointsActivos)
                {
                    double nuevaVelWp = Math.Max(70.0, Math.Min(650.0, wp.GetVelocidadTramo() * factor));
                    nuevaCola.Enqueue(new WaypointTactico(wp.GetPunto().GetX(), wp.GetPunto().GetY(), nuevaVelWp));
                }
                this.waypointsActivos = nuevaCola;
            }
        }

        // Asigna una nueva cola de waypoints tácticos de desvío y registra el evento en la bitácora del vuelo (parámetros: nuevosWaypoints, velFinal, motivo; no devuelve nada)
        public void AsignarRutaDesvio(List<WaypointTactico> nuevosWaypoints, double velFinal, string motivo)
        {
            this.waypointsActivos.Clear();
            this.velocidadTramoFinal = velFinal;

            if (nuevosWaypoints != null && nuevosWaypoints.Count > 0)
            {
                for (int i = 0; i < nuevosWaypoints.Count; i++)
                {
                    this.waypointsActivos.Enqueue(nuevosWaypoints[i]);
                }
                this.velocidad = nuevosWaypoints[0].GetVelocidadTramo();
                this.numeroDesvios++;
                this.historialEventosVuelo.Add("Desvío #" + this.numeroDesvios + " (" + nuevosWaypoints.Count +
                    " waypoints, vel=" + Math.Round(this.velocidad, 0) + " kts): " + motivo);
            }
            else
            {
                this.velocidad = velFinal;
                this.historialEventosVuelo.Add("Ajuste directo (vel=" + Math.Round(this.velocidad, 0) + " kts): " + motivo);
            }
        }

        // Cancela cualquier desvío activo y restablece la trayectoria directa hacia el destino a velocidad nominal (parámetros: motivo; no devuelve nada)
        public void LimpiarDesvioYRetornarRutaDirecta(string motivo)
        {
            this.fenomenosTrackeados.Clear();
            if (this.waypointsActivos.Count > 0)
            {
                this.waypointsActivos.Clear();
                this.velocidad = this.velocidadNominal;
                this.velocidadTramoFinal = this.velocidadNominal;
                this.historialEventosVuelo.Add("Retorno a ruta directa (" + Math.Round(this.velocidad, 0) + " kts): " + motivo);
            }
        }

        // Crea una copia profunda completa del plan de vuelo incluyendo historial, waypoints y telemetría (sin parámetros; devuelve: FlightPlan)
        public FlightPlan ClonarCompleto()
        {
            FlightPlan copia = new FlightPlan(this.id, this.company,
                this.initialPosition.GetX(), this.initialPosition.GetY(),
                this.finalPosition.GetX(), this.finalPosition.GetY(),
                this.velocidadNominal);

            copia.currentPosition.SetX(this.currentPosition.GetX());
            copia.currentPosition.SetY(this.currentPosition.GetY());
            copia.velocidad = this.velocidad;
            copia.velocidadOriginalArchivo = this.velocidadOriginalArchivo;
            copia.velocidadTramoFinal = this.velocidadTramoFinal;
            copia.flightCompleted = this.flightCompleted;
            copia.distanciaRealRecorrida = this.distanciaRealRecorrida;
            copia.tiempoRealVolado = this.tiempoRealVolado;
            copia.numeroDesvios = this.numeroDesvios;
            copia.historialRecorrido = new List<Position>();

            for (int i = 0; i < this.historialRecorrido.Count; i++)
            {
                copia.historialRecorrido.Add(new Position(this.historialRecorrido[i].GetX(), this.historialRecorrido[i].GetY()));
            }

            foreach (WaypointTactico wp in this.waypointsActivos)
            {
                copia.waypointsActivos.Enqueue(new WaypointTactico(
                    wp.GetPunto().GetX(), wp.GetPunto().GetY(), wp.GetVelocidadTramo()));
            }

            for (int i = 0; i < this.historialEventosVuelo.Count; i++)
            {
                copia.historialEventosVuelo.Add(this.historialEventosVuelo[i]);
            }

            for (int i = 0; i < this.fenomenosTrackeados.Count; i++)
            {
                copia.fenomenosTrackeados.Add(this.fenomenosTrackeados[i]);
            }

            return copia;
        }

        // Crea una copia del plan de vuelo situada en su origen con una nueva velocidad inicial (parámetros: nuevaVelocidad; devuelve: FlightPlan)
        public FlightPlan ClonarEnOrigen(double nuevaVelocidad)
        {
            return new FlightPlan(this.id, this.company,
                this.initialPosition.GetX(), this.initialPosition.GetY(),
                this.finalPosition.GetX(), this.finalPosition.GetY(),
                nuevaVelocidad);
        }

        // Calcula el tiempo estimado restante en minutos hasta alcanzar el destino siguiendo la ruta actual (sin parámetros; devuelve: double)
        public double TiempoRestante()
        {
            if (EnDestino())
            {
                return 0.0;
            }

            double tiempoTotal = 0.0;
            Position cursor = this.currentPosition;
            double velTramo = this.velocidad;

            foreach (WaypointTactico wp in this.waypointsActivos)
            {
                double d = cursor.Distancia(wp.GetPunto());
                velTramo = wp.GetVelocidadTramo();
                if (velTramo > 0)
                {
                    tiempoTotal += (d * 60.0) / velTramo;
                }
                cursor = wp.GetPunto();
            }

            double distFinal = cursor.Distancia(this.finalPosition);
            double velFinal = (this.waypointsActivos.Count > 0) ? this.velocidadTramoFinal : this.velocidad;
            if (velFinal > 0)
            {
                tiempoTotal += (distFinal * 60.0) / velFinal;
            }

            return tiempoTotal;
        }

        // Proyecta la posición exacta que ocupará el avión transcurridos t minutos (parámetros: t; devuelve: Position)
        public Position PosicionEnTiempo(double t)
        {
            if (EnDestino() || t <= 0)
            {
                return new Position(this.currentPosition.GetX(), this.currentPosition.GetY());
            }

            double tiempoPendiente = t;
            Position cursor = new Position(this.currentPosition.GetX(), this.currentPosition.GetY());
            double velTramo = this.velocidad;

            foreach (WaypointTactico wp in this.waypointsActivos)
            {
                Position objetivo = wp.GetPunto();
                velTramo = wp.GetVelocidadTramo();
                double distTramo = cursor.Distancia(objetivo);
                double alcance = velTramo * tiempoPendiente / 60.0;

                if (distTramo == 0 || alcance >= distTramo)
                {
                    double tiempoConsumido = (velTramo > 0) ? (distTramo * 60.0 / velTramo) : 0.0;
                    tiempoPendiente -= tiempoConsumido;
                    cursor = new Position(objetivo.GetX(), objetivo.GetY());
                }
                else
                {
                    double fraccion = alcance / distTramo;
                    return new Position(
                        cursor.GetX() + fraccion * (objetivo.GetX() - cursor.GetX()),
                        cursor.GetY() + fraccion * (objetivo.GetY() - cursor.GetY())
                    );
                }
            }

            double distFinal = cursor.Distancia(this.finalPosition);
            double velFinal = (this.waypointsActivos.Count > 0) ? this.velocidadTramoFinal : this.velocidad;
            double alcanceFinal = velFinal * tiempoPendiente / 60.0;

            if (distFinal == 0 || alcanceFinal >= distFinal)
            {
                return new Position(this.finalPosition.GetX(), this.finalPosition.GetY());
            }

            double fracFinal = alcanceFinal / distFinal;
            return new Position(
                cursor.GetX() + fracFinal * (this.finalPosition.GetX() - cursor.GetX()),
                cursor.GetY() + fracFinal * (this.finalPosition.GetY() - cursor.GetY())
            );
        }

        // Calcula la distancia mínima entre este vuelo y otro durante el intervalo lineal [t0, t1] (parámetros: b, t0, t1; devuelve: double)
        private double DistanciaMinimaEnIntervalo(FlightPlan b, double t0, double t1)
        {
            Position a0 = this.PosicionEnTiempo(t0);
            Position b0 = b.PosicionEnTiempo(t0);
            Position a1 = this.PosicionEnTiempo(t1);
            Position b1 = b.PosicionEnTiempo(t1);

            double dx0 = a0.GetX() - b0.GetX();
            double dy0 = a0.GetY() - b0.GetY();
            double dx1 = a1.GetX() - b1.GetX();
            double dy1 = a1.GetY() - b1.GetY();

            double ex = dx1 - dx0;
            double ey = dy1 - dy0;
            double longitudCuadrado = ex * ex + ey * ey;

            double s = 0;
            if (longitudCuadrado > 0)
            {
                s = -(dx0 * ex + dy0 * ey) / longitudCuadrado;
                s = Math.Max(0, Math.Min(1, s));
            }

            double distX = dx0 + s * ex;
            double distY = dy0 + s * ey;
            return Math.Sqrt(distX * distX + distY * distY);
        }

        // Determina si existirá pérdida de separación con otro vuelo en algún tramo futuro antes de que alguno aterrice (parámetros: b, distanciaSeguridad; devuelve: bool)
        public bool HayConflictoFuturo(FlightPlan b, double distanciaSeguridad)
        {
            double tLimite = Math.Min(this.TiempoRestante(), b.TiempoRestante());
            if (tLimite <= 1e-6)
            {
                return this.Conflicto(b, distanciaSeguridad);
            }

            List<double> instantesCambio = new List<double>();
            instantesCambio.Add(0.0);

            double tAcum = 0.0;
            Position cursor = this.currentPosition;
            foreach (WaypointTactico wp in this.waypointsActivos)
            {
                double d = cursor.Distancia(wp.GetPunto());
                double v = wp.GetVelocidadTramo();
                if (v > 0) tAcum += (d * 60.0) / v;
                if (tAcum < tLimite) instantesCambio.Add(tAcum);
                cursor = wp.GetPunto();
            }

            double tAcumB = 0.0;
            Position cursorB = b.currentPosition;
            foreach (WaypointTactico wp in b.waypointsActivos)
            {
                double d = cursorB.Distancia(wp.GetPunto());
                double v = wp.GetVelocidadTramo();
                if (v > 0) tAcumB += (d * 60.0) / v;
                if (tAcumB < tLimite) instantesCambio.Add(tAcumB);
                cursorB = wp.GetPunto();
            }

            instantesCambio.Add(tLimite);
            instantesCambio.Sort();

            for (int i = 0; i < instantesCambio.Count - 1; i++)
            {
                double t0 = instantesCambio[i];
                double t1 = instantesCambio[i + 1];
                if (t1 - t0 < 1e-6)
                {
                    continue;
                }

                double distMin = this.DistanciaMinimaEnIntervalo(b, t0, t1);
                if (distMin < distanciaSeguridad)
                {
                    return true;
                }
            }

            return false;
        }

        // Calcula el punto medio de máximo acercamiento estimado respecto a otro vuelo (parámetros: b; devuelve: Position)
        public Position CalcularPuntoColisionCon(FlightPlan b)
        {
            double tLimite = Math.Min(this.TiempoRestante(), b.TiempoRestante());
            if (tLimite <= 1e-6)
            {
                return new Position(
                    (this.currentPosition.GetX() + b.currentPosition.GetX()) * 0.5,
                    (this.currentPosition.GetY() + b.currentPosition.GetY()) * 0.5);
            }

            double mejorDist = double.MaxValue;
            Position mejorPunto = new Position(
                (this.currentPosition.GetX() + b.currentPosition.GetX()) * 0.5,
                (this.currentPosition.GetY() + b.currentPosition.GetY()) * 0.5);

            List<double> instantes = new List<double>();
            instantes.Add(0.0);
            instantes.Add(tLimite);

            double tAcum = 0.0;
            Position c = this.currentPosition;
            foreach (WaypointTactico wp in this.waypointsActivos)
            {
                double d = c.Distancia(wp.GetPunto());
                if (wp.GetVelocidadTramo() > 0) tAcum += (d * 60.0) / wp.GetVelocidadTramo();
                if (tAcum < tLimite) instantes.Add(tAcum);
                c = wp.GetPunto();
            }
            tAcum = 0.0;
            c = b.currentPosition;
            foreach (WaypointTactico wp in b.waypointsActivos)
            {
                double d = c.Distancia(wp.GetPunto());
                if (wp.GetVelocidadTramo() > 0) tAcum += (d * 60.0) / wp.GetVelocidadTramo();
                if (tAcum < tLimite) instantes.Add(tAcum);
                c = wp.GetPunto();
            }
            instantes.Sort();

            for (int i = 0; i < instantes.Count - 1; i++)
            {
                double t0 = instantes[i];
                double t1 = instantes[i + 1];
                if (t1 - t0 < 1e-6) continue;

                Position a0 = this.PosicionEnTiempo(t0);
                Position b0 = b.PosicionEnTiempo(t0);
                Position a1 = this.PosicionEnTiempo(t1);
                Position b1 = b.PosicionEnTiempo(t1);

                double dx0 = a0.GetX() - b0.GetX();
                double dy0 = a0.GetY() - b0.GetY();
                double ex = (a1.GetX() - b1.GetX()) - dx0;
                double ey = (a1.GetY() - b1.GetY()) - dy0;
                double lenCuad = ex * ex + ey * ey;

                double s = (lenCuad > 1e-9) ? Math.Max(0.0, Math.Min(1.0, -(dx0 * ex + dy0 * ey) / lenCuad)) : 0.0;
                double tStar = t0 + s * (t1 - t0);
                Position pa = this.PosicionEnTiempo(tStar);
                Position pb = b.PosicionEnTiempo(tStar);
                double d = pa.Distancia(pb);
                if (d < mejorDist)
                {
                    mejorDist = d;
                    mejorPunto = new Position((pa.GetX() + pb.GetX()) * 0.5, (pa.GetY() + pb.GetY()) * 0.5);
                }
            }

            return mejorPunto;
        }

        // Genera un waypoint de viraje a la derecha respecto al rumbo para esquivar un conflicto frontal (parámetros: puntoColision, radioPaso, anchoMapa, altoMapa; no devuelve nada)
        public void AplicarVirajeDerechaFrontal(Position puntoColision, double radioPaso, double anchoMapa, double altoMapa)
        {
            double dx = this.finalPosition.GetX() - this.currentPosition.GetX();
            double dy = this.finalPosition.GetY() - this.currentPosition.GetY();
            double len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 1e-3) return;

            double nxDer = -dy / len;
            double nyDer = dx / len;

            double wpX = Math.Max(40.0, Math.Min(anchoMapa - 40.0, puntoColision.GetX() + nxDer * radioPaso));
            double wpY = Math.Max(40.0, Math.Min(altoMapa - 40.0, puntoColision.GetY() + nyDer * radioPaso));

            List<WaypointTactico> wps = new List<WaypointTactico>();
            wps.Add(new WaypointTactico(wpX, wpY, this.velocidad));
            AsignarRutaDesvio(wps, this.velocidadTramoFinal, "Viraje táctico a la derecha (conflicto frontal)");
        }

        // Avanza la posición del avión durante un intervalo de tiempo siguiendo sus waypoints o su destino final (parámetros: tiempo; no devuelve nada)
        public void Mover(double tiempo)
        {
            if (EnDestino() || tiempo <= 0)
            {
                this.flightCompleted = true;
                return;
            }

            double tiempoPendiente = tiempo;
            this.tiempoRealVolado += tiempo;

            while (tiempoPendiente > 1e-6 && !EnDestino())
            {
                if (this.waypointsActivos.Count > 0)
                {
                    WaypointTactico wpActual = this.waypointsActivos.Peek();
                    this.velocidad = wpActual.GetVelocidadTramo();
                    Position objetivo = wpActual.GetPunto();
                    double dist = this.currentPosition.Distancia(objetivo);
                    double alcance = this.velocidad * tiempoPendiente / 60.0;

                    if (dist == 0 || alcance >= dist)
                    {
                        double tConsumido = (this.velocidad > 0) ? (dist * 60.0 / this.velocidad) : 0.0;
                        this.distanciaRealRecorrida += dist;
                        this.currentPosition.SetX(objetivo.GetX());
                        this.currentPosition.SetY(objetivo.GetY());
                        this.historialRecorrido.Add(new Position(this.currentPosition.GetX(), this.currentPosition.GetY()));
                        this.waypointsActivos.Dequeue();
                        tiempoPendiente -= tConsumido;

                        if (this.waypointsActivos.Count == 0)
                        {
                            this.velocidad = this.velocidadTramoFinal;
                        }
                    }
                    else
                    {
                        double fraccion = alcance / dist;
                        double nx = this.currentPosition.GetX() + fraccion * (objetivo.GetX() - this.currentPosition.GetX());
                        double ny = this.currentPosition.GetY() + fraccion * (objetivo.GetY() - this.currentPosition.GetY());
                        this.distanciaRealRecorrida += alcance;
                        this.currentPosition.SetX(nx);
                        this.currentPosition.SetY(ny);
                        this.historialRecorrido.Add(new Position(this.currentPosition.GetX(), this.currentPosition.GetY()));
                        tiempoPendiente = 0.0;
                    }
                }
                else
                {
                    double distFinal = this.currentPosition.Distancia(this.finalPosition);
                    double alcanceFinal = this.velocidad * tiempoPendiente / 60.0;

                    if (distFinal == 0 || alcanceFinal >= distFinal)
                    {
                        this.distanciaRealRecorrida += distFinal;
                        this.currentPosition.SetX(this.finalPosition.GetX());
                        this.currentPosition.SetY(this.finalPosition.GetY());
                        this.historialRecorrido.Add(new Position(this.currentPosition.GetX(), this.currentPosition.GetY()));
                        this.flightCompleted = true;
                        tiempoPendiente = 0.0;
                    }
                    else
                    {
                        double fraccion = alcanceFinal / distFinal;
                        double nx = this.currentPosition.GetX() + fraccion * (this.finalPosition.GetX() - this.currentPosition.GetX());
                        double ny = this.currentPosition.GetY() + fraccion * (this.finalPosition.GetY() - this.currentPosition.GetY());
                        this.distanciaRealRecorrida += alcanceFinal;
                        this.currentPosition.SetX(nx);
                        this.currentPosition.SetY(ny);
                        this.historialRecorrido.Add(new Position(this.currentPosition.GetX(), this.currentPosition.GetY()));
                        tiempoPendiente = 0.0;
                    }
                }
            }

            if (EnDestino())
            {
                this.flightCompleted = true;
            }
        }

        // Comprueba si el avión se encuentra exactamente en su posición de destino (sin parámetros; devuelve: bool)
        public bool EnDestino()
        {
            return currentPosition.Distancia(finalPosition) == 0;
        }

        // Comprueba si existe pérdida de separación actual respecto a otro plan de vuelo (parámetros: b, distanciaSeguridad; devuelve: bool)
        public bool Conflicto(FlightPlan b, double distanciaSeguridad)
        {
            return currentPosition.Distancia(b.currentPosition) < distanciaSeguridad;
        }

        // Calcula la distancia instantánea actual hasta otro plan de vuelo (parámetros: plan; devuelve: double)
        public double Distance(FlightPlan plan)
        {
            return this.currentPosition.Distancia(plan.currentPosition);
        }

        // Reinicia el vuelo a su posición de origen, velocidad nominal y contadores limpios (sin parámetros; no devuelve nada)
        public void Restart()
        {
            this.currentPosition = new Position(this.initialPosition.GetX(), this.initialPosition.GetY());
            this.velocidad = this.velocidadNominal;
            this.velocidadTramoFinal = this.velocidadNominal;
            this.flightCompleted = false;
            this.waypointsActivos.Clear();
            this.fenomenosTrackeados.Clear();
            this.distanciaRealRecorrida = 0.0;
            this.tiempoRealVolado = 0.0;
            this.numeroDesvios = 0;
            this.historialEventosVuelo.Clear();
            this.historialRecorrido.Clear();
            this.historialRecorrido.Add(new Position(this.initialPosition.GetX(), this.initialPosition.GetY()));
        }

        // Serializa la cola de waypoints activos en formato texto separado por barras verticales (sin parámetros; devuelve: string)
        public string SerializarWaypoints()
        {
            if (this.waypointsActivos.Count == 0)
            {
                return "NONE";
            }

            List<string> partes = new List<string>();
            foreach (WaypointTactico wp in this.waypointsActivos)
            {
                partes.Add(wp.Serializar());
            }
            return string.Join("|", partes.ToArray());
        }

        // Restaura los waypoints tácticos y métricas acumuladas al cargar una simulación desde archivo (parámetros: cadenaWaypoints, velNominal, velTramoFinal, distRecorrida, tiempoVolado, numDesvios; no devuelve nada)
        public void RestaurarDatosTacticos(string cadenaWaypoints, double velNominal, double velTramoFinal, double distRecorrida, double tiempoVolado, int numDesvios)
        {
            this.velocidadNominal = velNominal;
            this.velocidadTramoFinal = velTramoFinal;
            this.distanciaRealRecorrida = distRecorrida;
            this.tiempoRealVolado = tiempoVolado;
            this.numeroDesvios = numDesvios;
            this.waypointsActivos.Clear();

            if (!string.IsNullOrWhiteSpace(cadenaWaypoints) && cadenaWaypoints != "NONE")
            {
                string[] items = cadenaWaypoints.Split('|');
                for (int i = 0; i < items.Length; i++)
                {
                    WaypointTactico wp = WaypointTactico.Deserializar(items[i]);
                    if (wp != null)
                    {
                        this.waypointsActivos.Enqueue(wp);
                    }
                }
            }
        }
    }
}