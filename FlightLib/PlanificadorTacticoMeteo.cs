using System;
using System.Collections.Generic;

namespace FlightLib
{
    public class PlanificadorTacticoMeteo
    {
        List<string> bitacoraDecisiones;
        int totalReplanificaciones;
        int conflictosEvitadosEnDesvio;

        const int HORIZONTE_PASOS_K = 4;
        const int MAX_ITERACIONES_BUCLE = 10;

        // Inicializa el planificador táctico autónomo y su bitácora de decisiones ATC (sin parámetros; no devuelve nada)
        public PlanificadorTacticoMeteo()
        {
            this.bitacoraDecisiones = new List<string>();
            this.totalReplanificaciones = 0;
            this.conflictosEvitadosEnDesvio = 0;
        }

        // Devuelve el historial cronológico de decisiones tácticas adoptadas (sin parámetros; devuelve: List<string>)
        public List<string> GetBitacoraDecisiones() { return this.bitacoraDecisiones; }

        // Devuelve el número total de replanificaciones de ruta ejecutadas (sin parámetros; devuelve: int)
        public int GetTotalReplanificaciones() { return this.totalReplanificaciones; }

        // Devuelve el contador de conflictos aéreos evitados mediante maniobras tácticas (sin parámetros; devuelve: int)
        public int GetConflictosEvitadosEnDesvio() { return this.conflictosEvitadosEnDesvio; }

        // Reinicia los contadores y limpia la bitácora de decisiones tácticas (sin parámetros; no devuelve nada)
        public void Reiniciar()
        {
            this.bitacoraDecisiones.Clear();
            this.totalReplanificaciones = 0;
            this.conflictosEvitadosEnDesvio = 0;
        }

        // Ejecuta un ciclo completo de actualización meteorológica, cálculo de envolventes, desvíos y desconflictivación aérea (parámetros: listaPlanes, distanciaSeguridad, duracionCiclo, anchoMapa, altoMapa; devuelve: List<string>)
        public List<string> EjecutarCicloAutonomo(FlightPlanList listaPlanes, double distanciaSeguridad, double duracionCiclo, double anchoMapa, double altoMapa)
        {
            List<string> eventosCiclo = new List<string>();
            int n = (listaPlanes != null) ? listaPlanes.GetIndex() : 0;
            if (n == 0) return eventosCiclo;

            List<FlightPlan> vuelos = new List<FlightPlan>();
            for (int k = 0; k < n; k++)
            {
                vuelos.Add(listaPlanes.GetFlightPlan(k));
            }

            GestorMeteorologico meteo = listaPlanes.GetGestorMeteorologico();
            meteo.ActualizarCiclo(duracionCiclo, anchoMapa, altoMapa, vuelos);
            List<FenomenoMeteo> fenomenos = meteo.GetFenomenosActivos();

            double distSepObjetivo = distanciaSeguridad * 1.05;

            if (fenomenos == null || fenomenos.Count == 0)
            {
                for (int i = 0; i < n; i++)
                {
                    FlightPlan av = listaPlanes.GetFlightPlan(i);
                    if (!av.EnDestino() && av.EstaEnDesvio())
                    {
                        FlightPlan testDirecto = av.ClonarCompleto();
                        testDirecto.LimpiarDesvioYRetornarRutaDirecta("Test");
                        if (!TieneConflictoConAlguno(listaPlanes, i, testDirecto, distSepObjetivo))
                        {
                            av.LimpiarDesvioYRetornarRutaDirecta("Corredor directo despejado");
                        }
                    }
                }

                ResolverTodosConflictosAereos(listaPlanes, distSepObjetivo, anchoMapa, altoMapa, eventosCiclo);
                return eventosCiclo;
            }

            Dictionary<string, List<FenomenoMeteo.CirculoEnvolvente>> envolventes = new Dictionary<string, List<FenomenoMeteo.CirculoEnvolvente>>();
            for (int f = 0; f < fenomenos.Count; f++)
            {
                FenomenoMeteo fen = fenomenos[f];
                if (!fen.EstaFinalizado())
                {
                    envolventes[fen.GetId()] = fen.CalcularEnvolventePeorCaso(HORIZONTE_PASOS_K, duracionCiclo);
                }
            }

            bool[,] matrizConflictos = listaPlanes.ConstruirMatrizConflictos(distSepObjetivo);

            for (int iter = 0; iter < MAX_ITERACIONES_BUCLE; iter++)
            {
                bool huboAlgunaModificacion = false;

                for (int i = 0; i < n; i++)
                {
                    FlightPlan avion = listaPlanes.GetFlightPlan(i);
                    if (avion.EnDestino()) continue;

                    List<FenomenoMeteo> invasoresRecta = ObtenerFenomenosQueInvadenTrayectoria(
                        avion, avion.GetCurrentPosition(), avion.GetDestino(), fenomenos, envolventes);

                    if (avion.EstaEnDesvio() && invasoresRecta.Count == 0)
                    {
                        FlightPlan testDirecto = avion.ClonarCompleto();
                        testDirecto.LimpiarDesvioYRetornarRutaDirecta("Test");
                        if (!TieneConflictoConAlguno(listaPlanes, i, testDirecto, distSepObjetivo))
                        {
                            avion.LimpiarDesvioYRetornarRutaDirecta("Corredor directo despejado");
                            listaPlanes.ActualizarFilaColumnaMatriz(matrizConflictos, i, distSepObjetivo);
                            huboAlgunaModificacion = true;
                            continue;
                        }
                    }

                    List<FenomenoMeteo> fenomenosAEvaluar = CombinarConTrackeados(avion, invasoresRecta, fenomenos);

                    if (fenomenosAEvaluar.Count > 0)
                    {
                        bool rutaActualizada = CalcularYValidarDesvioMeteoParaAvion(
                            listaPlanes, i, fenomenosAEvaluar, envolventes,
                            matrizConflictos, distSepObjetivo, duracionCiclo, anchoMapa, altoMapa, eventosCiclo);

                        if (rutaActualizada)
                        {
                            huboAlgunaModificacion = true;
                        }
                    }
                    else
                    {
                        if (FilaTieneConflictos(matrizConflictos, i))
                        {
                            if (ResolverConflictosDeAvion(listaPlanes, i, matrizConflictos, distSepObjetivo, anchoMapa, altoMapa, eventosCiclo))
                            {
                                huboAlgunaModificacion = true;
                            }
                        }
                    }
                }

                if (!huboAlgunaModificacion && !MatrizTieneConflictos(matrizConflictos))
                {
                    break;
                }
            }

            if (MatrizTieneConflictos(matrizConflictos))
            {
                ResolverTodosConflictosAereos(listaPlanes, distSepObjetivo, anchoMapa, altoMapa, eventosCiclo);
            }

            return eventosCiclo;
        }

        // Compara la ruta candidata por punto medio frente a borde exterior y selecciona la opción libre de meteorología y conflictos (parámetros: listaPlanes, indiceAvion, baseAvion, wpsMedio, wpsBorde, fenomenosAEvaluar, duracionCiclo, distSep; devuelve: List<WaypointTactico>)
        private List<WaypointTactico> ElegirMejorPropuestaWaypoints(
            FlightPlanList listaPlanes, int indiceAvion, FlightPlan baseAvion,
            List<WaypointTactico> wpsMedio, List<WaypointTactico> wpsBorde,
            List<FenomenoMeteo> fenomenosAEvaluar, double duracionCiclo, double distSep)
        {
            if (wpsMedio.Count == 0) return wpsBorde;
            if (wpsBorde.Count == 0) return wpsMedio;

            FlightPlan candMedio = baseAvion.ClonarCompleto();
            candMedio.AsignarRutaDesvio(wpsMedio, baseAvion.GetVelocidadNominal(), "Test medio");
            bool medioEntraMeteo = TrayectoriaEntraEnFenomenos(candMedio, fenomenosAEvaluar, duracionCiclo, 6.0);
            bool medioConflicto = TieneConflictoConAlguno(listaPlanes, indiceAvion, candMedio, distSep);

            FlightPlan candBorde = baseAvion.ClonarCompleto();
            candBorde.AsignarRutaDesvio(wpsBorde, baseAvion.GetVelocidadNominal(), "Test borde");
            bool bordeEntraMeteo = TrayectoriaEntraEnFenomenos(candBorde, fenomenosAEvaluar, duracionCiclo, 6.0);
            bool bordeConflicto = TieneConflictoConAlguno(listaPlanes, indiceAvion, candBorde, distSep);

            if (!medioEntraMeteo && !medioConflicto)
            {
                return wpsMedio;
            }

            if (medioEntraMeteo && !bordeEntraMeteo)
            {
                return wpsBorde;
            }

            if (medioConflicto && !bordeConflicto)
            {
                return wpsBorde;
            }

            return wpsMedio;
        }

        // Calcula, valida y aplica una ruta de desvío meteorológico para un vuelo garantizando separación aérea (parámetros: listaPlanes, indiceAvion, fenomenosAEvaluar, envolventes, matrizConflictos, distSep, duracionCiclo, anchoMapa, altoMapa, eventosCiclo; devuelve: bool)
        private bool CalcularYValidarDesvioMeteoParaAvion(
            FlightPlanList listaPlanes, int indiceAvion,
            List<FenomenoMeteo> fenomenosAEvaluar,
            Dictionary<string, List<FenomenoMeteo.CirculoEnvolvente>> envolventes,
            bool[,] matrizConflictos, double distSep, double duracionCiclo, double anchoMapa, double altoMapa, List<string> eventosCiclo)
        {
            FlightPlan avion = listaPlanes.GetFlightPlan(indiceAvion);
            Position origen = avion.GetCurrentPosition();
            Position destino = avion.GetDestino();

            FlightPlan candDirecto = avion.ClonarCompleto();
            candDirecto.LimpiarDesvioYRetornarRutaDirecta("Test directo");
            if (!TrayectoriaEntraEnFenomenos(candDirecto, fenomenosAEvaluar, duracionCiclo, 10.0) &&
                !TieneConflictoConAlguno(listaPlanes, indiceAvion, candDirecto, distSep))
            {
                if (avion.EstaEnDesvio())
                {
                    avion.LimpiarDesvioYRetornarRutaDirecta("Ruta directa libre de alcance");
                    listaPlanes.ActualizarFilaColumnaMatriz(matrizConflictos, indiceAvion, distSep);
                    return true;
                }
                return false;
            }

            if (avion.EstaEnDesvio() &&
                !TrayectoriaEntraEnFenomenos(avion, fenomenosAEvaluar, duracionCiclo, 10.0) &&
                !TieneConflictoConAlguno(listaPlanes, indiceAvion, avion, distSep))
            {
                if (FilaTieneConflictos(matrizConflictos, indiceAvion))
                {
                    return ResolverConflictosDeAvion(listaPlanes, indiceAvion, matrizConflictos, distSep, anchoMapa, altoMapa, eventosCiclo);
                }
                return false;
            }

            fenomenosAEvaluar.Sort((a, b) => origen.Distancia(a.GetPosicion()).CompareTo(origen.Distancia(b.GetPosicion())));

            List<WaypointTactico> wpsPuntoMedio = new List<WaypointTactico>();
            List<WaypointTactico> wpsBordeExterior = new List<WaypointTactico>();
            List<string> nuevosTrackeados = new List<string>();
            bool contieneSoloNiebla = true;

            Position cursorMedio = origen;
            Position cursorBorde = origen;

            for (int f = 0; f < fenomenosAEvaluar.Count; f++)
            {
                FenomenoMeteo fen = fenomenosAEvaluar[f];
                if (!envolventes.ContainsKey(fen.GetId())) continue;
                List<FenomenoMeteo.CirculoEnvolvente> env = envolventes[fen.GetId()];

                bool estabaTrackeado = avion.GetFenomenosTrackeados().Contains(fen.GetId());
                if (!SegmentoCortaEnvolventeEnHorizonte(avion, cursorMedio, destino, env) && !estabaTrackeado)
                {
                    continue;
                }

                if (!fen.EsEvitableOpcional())
                {
                    contieneSoloNiebla = false;
                }

                Position wpMedio = ProponerWaypointSubarea(cursorMedio, destino, fen, env, false, anchoMapa, altoMapa);
                Position wpBorde = ProponerWaypointSubarea(cursorBorde, destino, fen, env, true, anchoMapa, altoMapa);

                if (wpMedio != null)
                {
                    wpsPuntoMedio.Add(new WaypointTactico(wpMedio.GetX(), wpMedio.GetY(), avion.GetVelocidadNominal()));
                    cursorMedio = wpMedio;
                }
                if (wpBorde != null)
                {
                    wpsBordeExterior.Add(new WaypointTactico(wpBorde.GetX(), wpBorde.GetY(), avion.GetVelocidadNominal()));
                    cursorBorde = wpBorde;
                }
                nuevosTrackeados.Add(fen.GetId());
            }

            if (wpsPuntoMedio.Count == 0 && wpsBordeExterior.Count == 0)
            {
                return false;
            }

            List<WaypointTactico> waypointsElegidos = ElegirMejorPropuestaWaypoints(
                listaPlanes, indiceAvion, avion, wpsPuntoMedio, wpsBordeExterior,
                fenomenosAEvaluar, duracionCiclo, distSep);

            if (EsMismaRutaActual(avion, waypointsElegidos))
            {
                avion.SetFenomenosTrackeados(nuevosTrackeados);
                if (FilaTieneConflictos(matrizConflictos, indiceAvion))
                {
                    return ResolverConflictosDeAvion(listaPlanes, indiceAvion, matrizConflictos, distSep, anchoMapa, altoMapa, eventosCiclo);
                }
                return false;
            }

            avion.AsignarRutaDesvio(waypointsElegidos, avion.GetVelocidadNominal(), "Evasión envolvente meteorológica (K=4)");
            avion.SetFenomenosTrackeados(nuevosTrackeados);

            if (contieneSoloNiebla)
            {
                double distDirecta = origen.Distancia(destino);
                double distDesvio = CalcularLongitudPolilinea(avion);
                if (distDirecta > 1e-3 && (distDesvio - distDirecta) / distDirecta > 0.12)
                {
                    avion.LimpiarDesvioYRetornarRutaDirecta("Niebla atravesada para evitar retraso excesivo");
                    listaPlanes.ActualizarFilaColumnaMatriz(matrizConflictos, indiceAvion, distSep);
                    return false;
                }
            }

            listaPlanes.ActualizarFilaColumnaMatriz(matrizConflictos, indiceAvion, distSep);

            if (FilaTieneConflictos(matrizConflictos, indiceAvion))
            {
                bool resuelto = ResolverConflictosDeAvion(listaPlanes, indiceAvion, matrizConflictos, distSep, anchoMapa, altoMapa, eventosCiclo);
                if (!resuelto && contieneSoloNiebla)
                {
                    avion.LimpiarDesvioYRetornarRutaDirecta("Niebla atravesada para evitar conflicto aéreo");
                    listaPlanes.ActualizarFilaColumnaMatriz(matrizConflictos, indiceAvion, distSep);
                    return false;
                }
            }

            this.totalReplanificaciones++;
            string msg = avion.GetId() + " replanificado por envolvente meteo (" + string.Join(",", nuevosTrackeados.ToArray()) + ")";
            eventosCiclo.Add(msg);
            this.bitacoraDecisiones.Add(msg);
            return true;
        }

        // Simula paso a paso la trayectoria futura de un plan candidato para verificar si penetra en algún fenómeno prohibido (parámetros: candidato, fenomenos, duracionCiclo, margenBase; devuelve: bool)
        private bool TrayectoriaEntraEnFenomenos(FlightPlan candidato, List<FenomenoMeteo> fenomenos, double duracionCiclo, double margenBase)
        {
            double tTotal = candidato.TiempoRestante();
            if (tTotal <= 1e-6) return false;

            double paso = 0.25;
            for (double t = 0.0; t <= tTotal; t += paso)
            {
                Position posAvion = candidato.PosicionEnTiempo(t);
                for (int i = 0; i < fenomenos.Count; i++)
                {
                    FenomenoMeteo f = fenomenos[i];
                    if (f.EstaFinalizado() || !f.EsZonaProhibida()) continue;

                    double radioFuturo = (t == 0.0) ? f.GetRadioActual() : f.RadioFuturo(t, duracionCiclo);
                    if (radioFuturo <= 0.0) continue;

                    double rapidez = Math.Sqrt(f.GetVx() * f.GetVx() + f.GetVy() * f.GetVy());
                    double amplitudGiro = (f.GetTipo() == "TORNADO") ? 0.35 : 0.14;
                    double holguraGiro = Math.Min(25.0, rapidez * Math.Min(t, duracionCiclo * 3.0) * Math.Sin(amplitudGiro));

                    Position centroFuturo = f.PosicionFutura(t);
                    if (posAvion.Distancia(centroFuturo) < (radioFuturo + margenBase + holguraGiro))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        // Calcula un waypoint lateral en el lado de menor cobertura de la envolvente meteorológica (parámetros: origen, destino, fen, env, usarBordeExterior, anchoMapa, altoMapa; devuelve: Position)
        private Position ProponerWaypointSubarea(
            Position origen, Position destino, FenomenoMeteo fen,
            List<FenomenoMeteo.CirculoEnvolvente> env, bool usarBordeExterior, double anchoMapa, double altoMapa)
        {
            double dx = destino.GetX() - origen.GetX();
            double dy = destino.GetY() - origen.GetY();
            double len = Math.Sqrt(dx * dx + dy * dy);
            if (len < 1e-3) return null;

            double ux = dx / len;
            double uy = dy / len;
            double nx = -uy;
            double ny = ux;

            double areaPositiva = 0.0;
            double areaNegativa = 0.0;
            double maxExtPositiva = 0.0;
            double maxExtNegativa = 0.0;
            double proyAlongPos = len * 0.5;
            double proyAlongNeg = len * 0.5;

            for (int k = 0; k < env.Count; k++)
            {
                double relX = env[k].X - origen.GetX();
                double relY = env[k].Y - origen.GetY();

                double along = relX * ux + relY * uy;
                double perp = relX * nx + relY * ny;

                double extPos = perp + env[k].Radio;
                if (extPos > 0.0)
                {
                    areaPositiva += extPos * extPos;
                    if (extPos > maxExtPositiva)
                    {
                        maxExtPositiva = extPos;
                        proyAlongPos = Math.Max(25.0, Math.Min(len - 25.0, along));
                    }
                }

                double extNeg = -perp + env[k].Radio;
                if (extNeg > 0.0)
                {
                    areaNegativa += extNeg * extNeg;
                    if (extNeg > maxExtNegativa)
                    {
                        maxExtNegativa = extNeg;
                        proyAlongNeg = Math.Max(25.0, Math.Min(len - 25.0, along));
                    }
                }
            }

            int ladoElegido = (areaPositiva <= areaNegativa) ? 1 : -1;
            double maxExtElegida = (ladoElegido == 1) ? maxExtPositiva : maxExtNegativa;
            double alongElegido = (ladoElegido == 1) ? proyAlongPos : proyAlongNeg;

            double desplazamientoPerp = usarBordeExterior
                ? (maxExtElegida + 10.0)
                : (0.5 * maxExtElegida);

            double baseX = origen.GetX() + ux * alongElegido;
            double baseY = origen.GetY() + uy * alongElegido;

            double wpX = Math.Max(40.0, Math.Min(anchoMapa - 40.0, baseX + nx * ladoElegido * desplazamientoPerp));
            double wpY = Math.Max(40.0, Math.Min(altoMapa - 40.0, baseY + ny * ladoElegido * desplazamientoPerp));
            Position wp = new Position(wpX, wpY);

            double margenFisico = 6.0;
            for (int paso = 0; paso < 8; paso++)
            {
                if (!fen.SegmentoIntersecta(origen, wp, margenFisico) && !fen.SegmentoIntersecta(wp, destino, margenFisico))
                {
                    break;
                }
                desplazamientoPerp += 12.0;
                wpX = Math.Max(40.0, Math.Min(anchoMapa - 40.0, baseX + nx * ladoElegido * desplazamientoPerp));
                wpY = Math.Max(40.0, Math.Min(altoMapa - 40.0, baseY + ny * ladoElegido * desplazamientoPerp));
                wp = new Position(wpX, wpY);
            }

            return wp;
        }

        // Resuelve los conflictos aéreos de un vuelo primero mediante velocidades y, si son frontales, aplicando viraje a la derecha (parámetros: listaPlanes, indiceAvion, matrizConflictos, distSep, anchoMapa, altoMapa, eventosCiclo; devuelve: bool)
        private bool ResolverConflictosDeAvion(
            FlightPlanList listaPlanes, int indiceAvion, bool[,] matrizConflictos,
            double distSep, double anchoMapa, double altoMapa, List<string> eventosCiclo)
        {
            if (listaPlanes.ResolverConflicto(distSep))
            {
                int nTotal = listaPlanes.GetIndex();
                for (int r = 0; r < nTotal; r++)
                {
                    listaPlanes.ActualizarFilaColumnaMatriz(matrizConflictos, r, distSep);
                }
                return true;
            }

            int n = listaPlanes.GetIndex();
            for (int r = 0; r < n; r++)
            {
                listaPlanes.ActualizarFilaColumnaMatriz(matrizConflictos, r, distSep);
            }

            bool algunCambio = false;
            for (int j = 0; j < n; j++)
            {
                if (j == indiceAvion || !matrizConflictos[indiceAvion, j]) continue;

                FlightPlan avI = listaPlanes.GetFlightPlan(indiceAvion);
                FlightPlan avJ = listaPlanes.GetFlightPlan(j);
                if (avI.EnDestino() || avJ.EnDestino()) continue;

                Position puntoColision = avI.CalcularPuntoColisionCon(avJ);
                double radioPaso = (distSep * 0.5) + 8.0;

                avI.AplicarVirajeDerechaFrontal(puntoColision, radioPaso, anchoMapa, altoMapa);
                avJ.AplicarVirajeDerechaFrontal(puntoColision, radioPaso, anchoMapa, altoMapa);

                listaPlanes.ActualizarFilaColumnaMatriz(matrizConflictos, indiceAvion, distSep);
                listaPlanes.ActualizarFilaColumnaMatriz(matrizConflictos, j, distSep);

                string msg = "Viraje simétrico a la derecha aplicado a " + avI.GetId() + " y " + avJ.GetId() + " por conflicto frontal.";
                eventosCiclo.Add(msg);
                this.bitacoraDecisiones.Add(msg);
                this.conflictosEvitadosEnDesvio++;
                algunCambio = true;
            }

            if (algunCambio)
            {
                listaPlanes.ResolverConflicto(distSep);
                for (int r = 0; r < n; r++)
                {
                    listaPlanes.ActualizarFilaColumnaMatriz(matrizConflictos, r, distSep);
                }
            }

            return algunCambio;
        }

        // Resuelve todos los conflictos activos entre aeronaves combinando ajuste de velocidades y virajes frontales (parámetros: listaPlanes, distSep, anchoMapa, altoMapa, eventosCiclo; no devuelve nada)
        private void ResolverTodosConflictosAereos(
            FlightPlanList listaPlanes, double distSep, double anchoMapa, double altoMapa, List<string> eventosCiclo)
        {
            if (!listaPlanes.CompruebaConflicto(distSep)) return;

            if (listaPlanes.ResolverConflicto(distSep))
            {
                string msg = "Conflictos resueltos ajustando únicamente velocidades.";
                eventosCiclo.Add(msg);
                this.bitacoraDecisiones.Add(msg);
                return;
            }

            bool[,] matriz = listaPlanes.ConstruirMatrizConflictos(distSep);
            int n = listaPlanes.GetIndex();
            for (int i = 0; i < n; i++)
            {
                if (FilaTieneConflictos(matriz, i))
                {
                    ResolverConflictosDeAvion(listaPlanes, i, matriz, distSep, anchoMapa, altoMapa, eventosCiclo);
                }
            }
        }

        // Filtra los fenómenos meteorológicos cuyas envolventes invaden el segmento rectilíneo del vuelo (parámetros: avion, p1, p2, fenomenos, envolventes; devuelve: List<FenomenoMeteo>)
        private List<FenomenoMeteo> ObtenerFenomenosQueInvadenTrayectoria(
            FlightPlan avion, Position p1, Position p2, List<FenomenoMeteo> fenomenos,
            Dictionary<string, List<FenomenoMeteo.CirculoEnvolvente>> envolventes)
        {
            List<FenomenoMeteo> invasores = new List<FenomenoMeteo>();
            for (int i = 0; i < fenomenos.Count; i++)
            {
                FenomenoMeteo f = fenomenos[i];
                if (f.EstaFinalizado() || !envolventes.ContainsKey(f.GetId())) continue;

                if (SegmentoCortaEnvolventeEnHorizonte(avion, p1, p2, envolventes[f.GetId()]))
                {
                    invasores.Add(f);
                }
            }
            return invasores;
        }

        // Determina si el segmento p1-p2 corta alguno de los círculos de una envolvente dentro del horizonte de llegada (parámetros: avion, p1, p2, envolvente; devuelve: bool)
        private bool SegmentoCortaEnvolventeEnHorizonte(
            FlightPlan avion, Position p1, Position p2, List<FenomenoMeteo.CirculoEnvolvente> envolvente)
        {
            double dx = p2.GetX() - p1.GetX();
            double dy = p2.GetY() - p1.GetY();
            double lenCuad = dx * dx + dy * dy;
            double len = Math.Sqrt(lenCuad);
            double velUnidadesMin = Math.Max(1.0, avion.GetVelocidadNominal() / 60.0);

            for (int k = 0; k < envolvente.Count; k++)
            {
                double cx = envolvente[k].X;
                double cy = envolvente[k].Y;
                double r = envolvente[k].Radio;

                double t = 0.0;
                if (lenCuad > 1e-9)
                {
                    t = ((cx - p1.GetX()) * dx + (cy - p1.GetY()) * dy) / lenCuad;
                    t = Math.Max(0.0, Math.Min(1.0, t));
                }

                double px = p1.GetX() + t * dx;
                double py = p1.GetY() + t * dy;
                double dist = Math.Sqrt((cx - px) * (cx - px) + (cy - py) * (cy - py));

                if (dist < r)
                {
                    double distRecorridaHastaCruce = Math.Max(0.0, t * len - r);
                    double tiempoLlegadaAvion = distRecorridaHastaCruce / velUnidadesMin;

                    if (tiempoLlegadaAvion <= 22.0)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        // Combina los fenómenos detectados en la recta con aquellos que el avión ya estaba rodeando (parámetros: avion, invasoresRecta, todosFenomenos; devuelve: List<FenomenoMeteo>)
        private List<FenomenoMeteo> CombinarConTrackeados(FlightPlan avion, List<FenomenoMeteo> invasoresRecta, List<FenomenoMeteo> todosFenomenos)
        {
            List<FenomenoMeteo> resultado = new List<FenomenoMeteo>(invasoresRecta);
            List<string> trackeados = avion.GetFenomenosTrackeados();

            for (int t = 0; t < trackeados.Count; t++)
            {
                string idTrack = trackeados[t];
                bool yaIncluido = false;
                for (int r = 0; r < resultado.Count; r++)
                {
                    if (resultado[r].GetId() == idTrack)
                    {
                        yaIncluido = true;
                        break;
                    }
                }
                if (yaIncluido) continue;

                for (int f = 0; f < todosFenomenos.Count; f++)
                {
                    if (todosFenomenos[f].GetId() == idTrack && !todosFenomenos[f].EstaFinalizado())
                    {
                        resultado.Add(todosFenomenos[f]);
                        break;
                    }
                }
            }
            return resultado;
        }

        // Comprueba si los waypoints propuestos coinciden con la ruta activa actual del avión (parámetros: avion, nuevosWps; devuelve: bool)
        private bool EsMismaRutaActual(FlightPlan avion, List<WaypointTactico> nuevosWps)
        {
            List<Position> actual = avion.ObtenerPolilineaFutura();
            if (actual.Count - 1 != nuevosWps.Count) return false;

            for (int i = 0; i < nuevosWps.Count; i++)
            {
                if (actual[i].Distancia(nuevosWps[i].GetPunto()) > 6.0)
                {
                    return false;
                }
            }
            return true;
        }

        // Comprueba si un plan candidato entra en conflicto futuro con algún otro vuelo de la lista (parámetros: listaPlanes, indiceExcluido, candidato, distSeg; devuelve: bool)
        private bool TieneConflictoConAlguno(FlightPlanList listaPlanes, int indiceExcluido, FlightPlan candidato, double distSeg)
        {
            for (int j = 0; j < listaPlanes.GetIndex(); j++)
            {
                if (j == indiceExcluido) continue;
                FlightPlan otro = listaPlanes.GetFlightPlan(j);
                if (!otro.EnDestino() && candidato.HayConflictoFuturo(otro, distSeg))
                {
                    return true;
                }
            }
            return false;
        }

        // Indica si una fila concreta de la matriz de conflictos tiene al menos una arista activa (parámetros: matriz, fila; devuelve: bool)
        private bool FilaTieneConflictos(bool[,] matriz, int fila)
        {
            int n = matriz.GetLength(0);
            for (int j = 0; j < n; j++)
            {
                if (matriz[fila, j]) return true;
            }
            return false;
        }

        // Indica si queda algún conflicto sin resolver en toda la matriz de adyacencia (parámetros: matriz; devuelve: bool)
        private bool MatrizTieneConflictos(bool[,] matriz)
        {
            int n = matriz.GetLength(0);
            for (int i = 0; i < n; i++)
            {
                for (int j = i + 1; j < n; j++)
                {
                    if (matriz[i, j]) return true;
                }
            }
            return false;
        }

        // Calcula la longitud geométrica total de la polilínea futura de un vuelo hasta su destino (parámetros: avion; devuelve: double)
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
    }
}