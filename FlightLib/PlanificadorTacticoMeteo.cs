using System;
using System.Collections.Generic;

namespace FlightLib
{
    public class PlanificadorTacticoMeteo
    {
        List<string> bitacoraDecisiones;
        int totalReplanificaciones;
        int conflictosEvitadosEnDesvio;

        // Inicializa el planificador táctico acoplado de meteorología y separación aérea (sin parámetros; no devuelve nada)
        public PlanificadorTacticoMeteo()
        {
            this.bitacoraDecisiones = new List<string>();
            this.totalReplanificaciones = 0;
            this.conflictosEvitadosEnDesvio = 0;
        }

        // Getters de telemetría para informes
        public List<string> GetBitacoraDecisiones() { return this.bitacoraDecisiones; }
        public int GetTotalReplanificaciones() { return this.totalReplanificaciones; }
        public int GetConflictosEvitadosEnDesvio() { return this.conflictosEvitadosEnDesvio; }

        // Reinicia los contadores y bitácoras del planificador (sin parámetros; no devuelve nada)
        public void Reiniciar()
        {
            this.bitacoraDecisiones.Clear();
            this.totalReplanificaciones = 0;
            this.conflictosEvitadosEnDesvio = 0;
        }

        // Ejecuta un ciclo completo de supervisión autónoma: actualiza meteorología, replanifica desvíos multi-waypoint y resuelve conflictos acoplados
        public List<string> EjecutarCicloAutonomo(FlightPlanList listaPlanes, double distanciaSeguridad, double duracionCiclo, double anchoMapa, double altoMapa)
        {
            List<string> eventosCiclo = new List<string>();
            if (listaPlanes == null || listaPlanes.GetIndex() == 0)
            {
                return eventosCiclo;
            }

            GestorMeteorologico meteo = listaPlanes.GetGestorMeteorologico();
            meteo.ActualizarCiclo(duracionCiclo, anchoMapa, altoMapa);

            List<FenomenoMeteo> fenomenos = meteo.GetFenomenosActivos();

            // Ordenamos índices de aeronaves por urgencia (menor distancia a algún fenómeno activo)
            List<int> ordenPrioridad = ObtenerOrdenPrioridadAviones(listaPlanes, fenomenos);

            for (int idx = 0; idx < ordenPrioridad.Count; idx++)
            {
                int i = ordenPrioridad[idx];
                FlightPlan avion = listaPlanes.GetFlightPlan(i);
                if (avion.EnDestino())
                {
                    continue;
                }

                // 1. Si estaba en desvío, comprobamos retorno directo o recorte táctico de desvío
                if (avion.EstaEnDesvio())
                {
                    if (!RutaDirectaInterceptaMeteo(avion, fenomenos, distanciaSeguridad, duracionCiclo) &&
                        !RutaDirectaGeneraConflictoAereo(listaPlanes, i, distanciaSeguridad))
                    {
                        avion.LimpiarDesvioYRetornarRutaDirecta("Corredor directo despejado tras evolución atmosférica");
                        string msgRet = avion.GetId() + " retoma ruta directa a destino.";
                        eventosCiclo.Add(msgRet);
                        this.bitacoraDecisiones.Add(msgRet);
                        continue;
                    }

                    // Recorte táctico de desvío solo si el waypoint activo aún queda lejos (> 120 u.)
                    List<Position> poli = avion.ObtenerPolilineaFutura();
                    double distPrimerWp = (poli.Count > 1) ? avion.GetCurrentPosition().Distancia(poli[0]) : 0.0;
                    if (distPrimerWp > 120.0)
                    {
                        double tiempoRestanteActual = avion.TiempoRestante();
                        FlightPlan clonOptimizado = avion.ClonarCompleto();
                        FlightPlanList listaTemp = new FlightPlanList();
                        for (int k = 0; k < listaPlanes.GetIndex(); k++)
                        {
                            listaTemp.AddFlightPlan((k == i) ? clonOptimizado : listaPlanes.GetFlightPlan(k).ClonarCompleto());
                        }

                        if (ReplanificarAvionAcoplado(listaTemp, i, fenomenos, distanciaSeguridad, duracionCiclo, anchoMapa, altoMapa, "Recorte táctico de desvío"))
                        {
                            if (!PolilineaActualInterceptaMeteo(clonOptimizado, fenomenos, distanciaSeguridad, duracionCiclo) &&
                                !TieneConflictoAereoConAlguno(listaTemp, i, distanciaSeguridad) &&
                                (tiempoRestanteActual - clonOptimizado.TiempoRestante()) > 3.5)
                            {
                                avion.AsignarRutaDesvio(
                                    ObtenerWaypointsDesdePolilinea(clonOptimizado),
                                    clonOptimizado.GetVelocidadTramoFinal(),
                                    "Recorte táctico de desvío");
                                string msgRec = avion.GetId() + " recorta desvío activo ahorrando " + Math.Round(tiempoRestanteActual - clonOptimizado.TiempoRestante(), 1) + " min.";
                                eventosCiclo.Add(msgRec);
                                this.bitacoraDecisiones.Add(msgRec);
                                continue;
                            }
                        }
                    }
                }

                // 2. Comprobamos si la polilínea actual del avión atraviesa algún fenómeno o provoca conflicto con otro vuelo
                bool riesgoMeteo = PolilineaActualInterceptaMeteo(avion, fenomenos, distanciaSeguridad, duracionCiclo);
                bool riesgoTrafico = TieneConflictoAereoConAlguno(listaPlanes, i, distanciaSeguridad);

                if (riesgoMeteo || riesgoTrafico)
                {
                    string motivo = riesgoMeteo ? "Evasión fenómeno meteorológico" : "Separación táctica de tráfico";
                    bool resuelto = ReplanificarAvionAcoplado(listaPlanes, i, fenomenos, distanciaSeguridad, duracionCiclo, anchoMapa, altoMapa, motivo);
                    if (resuelto)
                    {
                        this.totalReplanificaciones++;
                        string msg = avion.GetId() + " replanificado (" + motivo + ") -> vel=" + Math.Round(avion.GetVelocidad(), 0) + " kts";
                        eventosCiclo.Add(msg);
                        this.bitacoraDecisiones.Add(msg);
                    }
                }
            }

            // 3. Barrera final de seguridad: garantiza separación global tras cualquier desvío, recorte o retorno directo
            if (listaPlanes.CompruebaConflicto(distanciaSeguridad))
            {
                if (listaPlanes.ResolverConflicto(distanciaSeguridad))
                {
                    string msgSeg = "Ajuste global de velocidades aplicado para garantizar separación libre de conflictos.";
                    eventosCiclo.Add(msgSeg);
                    this.bitacoraDecisiones.Add(msgSeg);
                }
            }

            return eventosCiclo;
        }

        // Busca mediante realimentación cerrada la combinación óptima de waypoints de desvío y velocidades por tramo que evita meteo y conflictos aéreos (parámetros: listaPlanes, indiceAvion, fenomenos, distSeg, ciclo, anchoMapa, altoMapa, motivo; devuelve: bool)
        private bool ReplanificarAvionAcoplado(FlightPlanList listaPlanes, int indiceAvion, List<FenomenoMeteo> fenomenos, double distSeg, double ciclo, double anchoMapa, double altoMapa, string motivo)
        {
            FlightPlan avion = listaPlanes.GetFlightPlan(indiceAvion);
            double velBase = avion.GetVelocidadNominal();

            // Generamos candidatos de ruta: ruta directa (0 waypoints) + abanico de rutas multi-waypoint por ambos flancos
            List<List<Position>> rutasCandidatas = new List<List<Position>>();
            rutasCandidatas.Add(new List<Position>()); // Candidato 0: cambio puro de velocidad sin desvío lateral

            FenomenoMeteo obstaculoPrincipal = BuscarPrimerFenomenoEnRuta(avion.GetCurrentPosition(), avion.GetDestino(), fenomenos, distSeg, ciclo);
            if (obstaculoPrincipal != null)
            {
                double offsetCarril = (indiceAvion % 4) * 0.22;
                double[] factoresHolgura = new double[] { 1.20 + offsetCarril, 1.55 + offsetCarril, 1.95 + offsetCarril };
                int[] lados = new int[] { 1, -1 }; // +1: flanco babor, -1: flanco estribor

                for (int l = 0; l < lados.Length; l++)
                {
                    for (int h = 0; h < factoresHolgura.Length; h++)
                    {
                        List<Position> ruta = ConstruirRutaEvasivaMultiTramo(
                            avion.GetCurrentPosition(), avion.GetDestino(),
                            obstaculoPrincipal, fenomenos, distSeg, ciclo,
                            lados[l], factoresHolgura[h], anchoMapa, altoMapa);

                        if (ruta != null && ruta.Count > 0)
                        {
                            rutasCandidatas.Add(ruta);
                        }
                    }
                }
            }

            // Perfiles de velocidad por tramo: [factorTramoDesvio, factorTramoFinal]
            double[,] perfilesVelocidad = new double[,]
            {
                { 1.00, 1.00 },
                { 1.20, 1.00 },
                { 0.80, 1.10 },
                { 1.35, 0.90 },
                { 0.65, 1.15 },
                { 1.50, 1.00 },
                { 0.50, 1.20 }
            };

            double mejorCoste = double.MaxValue;
            List<WaypointTactico> mejoresWaypoints = null;
            double mejorVelFinal = velBase;
            bool encontroSolucionLimpia = false;

            FlightPlan respaldo = avion.ClonarCompleto();

            for (int r = 0; r < rutasCandidatas.Count; r++)
            {
                List<Position> puntosRuta = rutasCandidatas[r];

                for (int p = 0; p < perfilesVelocidad.GetLength(0); p++)
                {
                    double velTramo1 = Math.Max(75.0, Math.Min(650.0, velBase * perfilesVelocidad[p, 0]));
                    double velFinal = Math.Max(75.0, Math.Min(650.0, velBase * perfilesVelocidad[p, 1]));

                    List<WaypointTactico> wpsPrueba = new List<WaypointTactico>();
                    for (int w = 0; w < puntosRuta.Count; w++)
                    {
                        // Si hay 2 waypoints, el segundo tramo puede ajustar suavemente hacia la velocidad final
                        double vTramo = (w == 0) ? velTramo1 : (velTramo1 + velFinal) * 0.5;
                        wpsPrueba.Add(new WaypointTactico(puntosRuta[w].GetX(), puntosRuta[w].GetY(), vTramo));
                    }

                    // Aplicamos tentativamente la maniobra sobre un clon para evaluar acoplamiento con meteo y tráfico
                    FlightPlan candidato = respaldo.ClonarCompleto();
                    candidato.AsignarRutaDesvio(wpsPrueba, velFinal, motivo);

                    int intrusionesMeteo = ContarIntrusionesMeteoPolilinea(candidato, fenomenos, distSeg, ciclo);
                    int conflictosAereos = ContarConflictosAereosCandidato(listaPlanes, indiceAvion, candidato, distSeg);

                    double distTotal = CalcularLongitudPolilinea(candidato);
                    double distDirecta = candidato.GetCurrentPosition().Distancia(candidato.GetDestino());
                    double extraDist = Math.Max(0.0, distTotal - distDirecta);
                    double retrasoEstimado = Math.Max(0.0, candidato.TiempoRestante() - (distDirecta * 60.0 / velBase));

                    double coste = extraDist + 1.5 * retrasoEstimado + 5000.0 * conflictosAereos + 20000.0 * intrusionesMeteo;

                    if (coste < mejorCoste)
                    {
                        mejorCoste = coste;
                        mejoresWaypoints = wpsPrueba;
                        mejorVelFinal = velFinal;
                        encontroSolucionLimpia = (intrusionesMeteo == 0 && conflictosAereos == 0);
                    }
                }
            }

            if (mejoresWaypoints != null)
            {
                int conflictosAntes = ContarConflictosAereosCandidato(listaPlanes, indiceAvion, respaldo, distSeg);
                avion.AsignarRutaDesvio(mejoresWaypoints, mejorVelFinal, motivo);
                int conflictosDespues = ContarConflictosAereosCandidato(listaPlanes, indiceAvion, avion, distSeg);

                if (conflictosAntes > conflictosDespues)
                {
                    this.conflictosEvitadosEnDesvio += (conflictosAntes - conflictosDespues);
                }

                // Si tras desviar aún persiste un cruce puntual con otra aeronave, invocamos el resolvedor de grafos como segunda etapa acoplada
                if (!encontroSolucionLimpia && listaPlanes.CompruebaConflicto(distSeg))
                {
                    listaPlanes.ResolverConflicto(distSeg);
                }
                return true;
            }

            return false;
        }

        // Construye una ruta de 1 o 2 waypoints rodeando el fenómeno principal y encadenando un segundo waypoint si el retorno cruza otro fenómeno (parámetros: origen, destino, primario, fenomenos, distSeg, ciclo, lado, factorHolgura, anchoMapa, altoMapa; devuelve: List<Position>)
        private List<Position> ConstruirRutaEvasivaMultiTramo(Position origen, Position destino, FenomenoMeteo primario, List<FenomenoMeteo> fenomenos, double distSeg, double ciclo, int lado, double factorHolgura, double anchoMapa, double altoMapa)
        {
            List<Position> waypoints = new List<Position>();

            double dx = destino.GetX() - origen.GetX();
            double dy = destino.GetY() - origen.GetY();
            double len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 1e-3) return waypoints;

            // Vector unitario normal perpendicular al rumbo
            double nx = (-dy / len) * lado;
            double ny = (dx / len) * lado;

            // Estimamos dónde estará el fenómeno cuando el avión pase a su altura
            double distAlCentro = origen.Distancia(primario.GetPosicion());
            double tEstimado = Math.Min(15.0, distAlCentro / 3.5);
            Position centroFuturo = primario.PosicionFutura(tEstimado);
            double radioFuturo = Math.Max(primario.GetRadioActual(), primario.RadioFuturo(tEstimado, ciclo));
            double margen = (radioFuturo + distSeg * 0.5) * factorHolgura;

            double wp1X = Math.Max(40.0, Math.Min(anchoMapa - 40.0, centroFuturo.GetX() + nx * margen));
            double wp1Y = Math.Max(40.0, Math.Min(altoMapa - 40.0, centroFuturo.GetY() + ny * margen));
            Position wp1 = new Position(wp1X, wp1Y);
            waypoints.Add(wp1);

            // Comprobamos si el tramo de retorno (wp1 -> destino) intercepta un segundo fenómeno meteorológico
            FenomenoMeteo secundario = BuscarPrimerFenomenoEnRuta(wp1, destino, fenomenos, distSeg, ciclo);
            if (secundario != null && secundario.GetId() != primario.GetId())
            {
                double dx2 = destino.GetX() - wp1.GetX();
                double dy2 = destino.GetY() - wp1.GetY();
                double len2 = Math.Sqrt(dx2 * dx2 + dy2 * dy2);
                if (len2 > 1e-3)
                {
                    double nx2 = (-dy2 / len2) * lado;
                    double ny2 = (dx2 / len2) * lado;
                    double margen2 = (secundario.GetRadioActual() + distSeg * 0.5) * factorHolgura;
                    double wp2X = Math.Max(40.0, Math.Min(anchoMapa - 40.0, secundario.GetPosicion().GetX() + nx2 * margen2));
                    double wp2Y = Math.Max(40.0, Math.Min(altoMapa - 40.0, secundario.GetPosicion().GetY() + ny2 * margen2));
                    waypoints.Add(new Position(wp2X, wp2Y));
                }
            }

            return waypoints;
        }

        // Busca el primer fenómeno meteorológico que intercepta el segmento [p1, p2] considerando su proyección futura (parámetros: p1, p2, fenomenos, distSeg, ciclo; devuelve: FenomenoMeteo)
        private FenomenoMeteo BuscarPrimerFenomenoEnRuta(Position p1, Position p2, List<FenomenoMeteo> fenomenos, double distSeg, double ciclo)
        {
            double margenSeg = distSeg * 0.45;
            for (int i = 0; i < fenomenos.Count; i++)
            {
                FenomenoMeteo f = fenomenos[i];
                if (f.EstaFinalizado()) continue;

                if (f.SegmentoIntersecta(p1, p2, margenSeg))
                {
                    return f;
                }

                // Evaluamos también su posición futura a corto plazo (3 ciclos)
                FenomenoMeteo proyeccion = new FenomenoMeteo(f.GetId(), f.GetTipo(),
                    f.PosicionFutura(ciclo * 2.5).GetX(), f.PosicionFutura(ciclo * 2.5).GetY(),
                    f.GetVx(), f.GetVy(), f.GetRadioMaximo(), f.GetDuracionTotal());
                proyeccion.RestaurarEstado(f.GetCicloActual(), f.RadioFuturo(ciclo * 2.5, ciclo), f.GetIntensidad(), f.GetFase());

                if (proyeccion.SegmentoIntersecta(p1, p2, margenSeg))
                {
                    return f;
                }
            }
            return null;
        }

        // Cuenta cuántos tramos de la polilínea del vuelo interceptan fenómenos meteorológicos activos o proyectados (parámetros: avion, fenomenos, distSeg, ciclo; devuelve: int)
        private int ContarIntrusionesMeteoPolilinea(FlightPlan avion, List<FenomenoMeteo> fenomenos, double distSeg, double ciclo)
        {
            List<Position> puntos = avion.ObtenerPolilineaFutura();
            Position actual = avion.GetCurrentPosition();
            int intrusiones = 0;

            for (int i = 0; i < puntos.Count; i++)
            {
                if (BuscarPrimerFenomenoEnRuta(actual, puntos[i], fenomenos, distSeg, ciclo) != null)
                {
                    intrusiones++;
                }
                actual = puntos[i];
            }
            return intrusiones;
        }

        // Comprueba si la polilínea actual del vuelo atraviesa algún fenómeno meteorológico (parámetros: avion, fenomenos, distSeg, ciclo; devuelve: bool)
        private bool PolilineaActualInterceptaMeteo(FlightPlan avion, List<FenomenoMeteo> fenomenos, double distSeg, double ciclo)
        {
            return ContarIntrusionesMeteoPolilinea(avion, fenomenos, distSeg, ciclo) > 0;
        }

        // Comprueba si la línea recta desde la posición actual hasta el destino está libre de fenómenos meteorológicos (parámetros: avion, fenomenos, distSeg, ciclo; devuelve: bool)
        private bool RutaDirectaInterceptaMeteo(FlightPlan avion, List<FenomenoMeteo> fenomenos, double distSeg, double ciclo)
        {
            return BuscarPrimerFenomenoEnRuta(avion.GetCurrentPosition(), avion.GetDestino(), fenomenos, distSeg, ciclo) != null;
        }

        // Comprueba si retornar a rumbo directo sin waypoints provocaría conflicto futuro con algún otro avión (parámetros: listaPlanes, indiceAvion, distSeg; devuelve: bool)
        private bool RutaDirectaGeneraConflictoAereo(FlightPlanList listaPlanes, int indiceAvion, double distSeg)
        {
            FlightPlan clonDirecto = listaPlanes.GetFlightPlan(indiceAvion).ClonarCompleto();
            clonDirecto.LimpiarDesvioYRetornarRutaDirecta("Test retorno");
            return ContarConflictosAereosCandidato(listaPlanes, indiceAvion, clonDirecto, distSeg) > 0;
        }

        // Cuenta con cuántos otros vuelos activos entra en conflicto futuro un vuelo candidato (parámetros: listaPlanes, indiceExcluido, candidato, distSeg; devuelve: int)
        private int ContarConflictosAereosCandidato(FlightPlanList listaPlanes, int indiceExcluido, FlightPlan candidato, double distSeg)
        {
            int conflictos = 0;
            for (int j = 0; j < listaPlanes.GetIndex(); j++)
            {
                if (j == indiceExcluido) continue;
                FlightPlan otro = listaPlanes.GetFlightPlan(j);
                if (!otro.EnDestino() && candidato.HayConflictoFuturo(otro, distSeg))
                {
                    conflictos++;
                }
            }
            return conflictos;
        }

        // Comprueba si el avión en 'indiceAvion' tiene conflicto futuro con algún otro vuelo (parámetros: listaPlanes, indiceAvion, distSeg; devuelve: bool)
        private bool TieneConflictoAereoConAlguno(FlightPlanList listaPlanes, int indiceAvion, double distSeg)
        {
            return ContarConflictosAereosCandidato(listaPlanes, indiceAvion, listaPlanes.GetFlightPlan(indiceAvion), distSeg) > 0;
        }

        // Calcula la longitud total acumulada de todos los segmentos de la polilínea futura del vuelo (parámetros: avion; devuelve: double)
        private double CalcularLongitudPolilinea(FlightPlan avion)
        {
            List<Position> puntos = avion.ObtenerPolilineaFutura();
            Position cursor = avion.GetCurrentPosition();
            double total = 0.0;
            for (int i = 0; i < puntos.Count; i++)
            {
                total += cursor.Distancia(puntos[i]);
                cursor = puntos[i];
            }
            return total;
        }

        // Ordena los índices de vuelos de menor a mayor distancia al fenómeno meteorológico más cercano (parámetros: listaPlanes, fenomenos; devuelve: List<int>)
        private List<int> ObtenerOrdenPrioridadAviones(FlightPlanList listaPlanes, List<FenomenoMeteo> fenomenos)
        {
            int n = listaPlanes.GetIndex();
            List<int> indices = new List<int>();
            double[] urgencias = new double[n];

            for (int i = 0; i < n; i++)
            {
                indices.Add(i);
                FlightPlan av = listaPlanes.GetFlightPlan(i);
                double minD = double.MaxValue;
                for (int f = 0; f < fenomenos.Count; f++)
                {
                    double d = av.GetCurrentPosition().Distancia(fenomenos[f].GetPosicion());
                    if (d < minD) minD = d;
                }
                urgencias[i] = minD;
            }

            // Ordenación simple por selección (sin lambdas ni LINQ)
            for (int i = 0; i < indices.Count - 1; i++)
            {
                int minIdx = i;
                for (int j = i + 1; j < indices.Count; j++)
                {
                    if (urgencias[indices[j]] < urgencias[indices[minIdx]])
                    {
                        minIdx = j;
                    }
                }
                int temp = indices[i];
                indices[i] = indices[minIdx];
                indices[minIdx] = temp;
            }

            return indices;
        }

        // Extrae la lista de waypoints intermedios activos de un vuelo
        private List<WaypointTactico> ObtenerWaypointsDesdePolilinea(FlightPlan avion)
        {
            List<WaypointTactico> lista = new List<WaypointTactico>();
            List<Position> puntos = avion.ObtenerPolilineaFutura();
            for (int i = 0; i < puntos.Count - 1; i++)
            {
                lista.Add(new WaypointTactico(puntos[i].GetX(), puntos[i].GetY(), avion.GetVelocidad()));
            }
            return lista;
        }
    }
}