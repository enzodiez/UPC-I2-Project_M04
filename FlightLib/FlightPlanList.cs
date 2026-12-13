using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;

namespace FlightLib
{
    public class FlightPlanList
    {
        List<FlightPlan> flightsPlans = new List<FlightPlan>();
        Stack<List<FlightPlan>> historial = new Stack<List<FlightPlan>>();
        Stack<List<FenomenoMeteo>> historialMeteo = new Stack<List<FenomenoMeteo>>();
        GestorMeteorologico gestorMeteo = new GestorMeteorologico();

        // Devuelve el gestor meteorológico asociado a la lista de planes de vuelo (sin parámetros; devuelve: GestorMeteorologico)
        public GestorMeteorologico GetGestorMeteorologico()
        {
            return this.gestorMeteo;
        }

        // Guarda una instantánea completa de los vuelos y fenómenos actuales en las pilas de deshacer (sin parámetros; no devuelve nada)
        public void GuardarEstado()
        {
            List<FlightPlan> estado = new List<FlightPlan>();
            for (int i = 0; i < flightsPlans.Count; i++)
            {
                estado.Add(flightsPlans[i].ClonarCompleto());
            }
            historial.Push(estado);

            List<FenomenoMeteo> estadoMeteo = new List<FenomenoMeteo>();
            List<FenomenoMeteo> activos = gestorMeteo.GetFenomenosActivos();
            for (int i = 0; i < activos.Count; i++)
            {
                estadoMeteo.Add(activos[i].Clonar());
            }
            historialMeteo.Push(estadoMeteo);
        }

        // Indica si existen estados previos guardados para ejecutar la acción deshacer (sin parámetros; devuelve: bool)
        public bool PuedeDeshacer()
        {
            return historial.Count > 0;
        }

        // Restaura la simulación al estado inmediatamente anterior almacenado en las pilas Undo (sin parámetros; devuelve: bool)
        public bool Retroceder()
        {
            if (historial.Count == 0)
            {
                return false;
            }
            flightsPlans = historial.Pop();
            if (historialMeteo.Count > 0)
            {
                List<FenomenoMeteo> meteoAnterior = historialMeteo.Pop();
                gestorMeteo.GetFenomenosActivos().Clear();
                for (int i = 0; i < meteoAnterior.Count; i++)
                {
                    gestorMeteo.GetFenomenosActivos().Add(meteoAnterior[i]);
                }
            }
            return true;
        }

        // Guarda el estado completo de vuelos, historial Undo y meteorología en un fichero de texto (parámetros: ruta, securityDistance, cycleDuration; no devuelve nada)
        public void GuardarEnArchivo(string ruta, double securityDistance, double cycleDuration)
        {
            using (StreamWriter writer = new StreamWriter(ruta))
            {
                writer.WriteLine(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                    "SIMULACION;{0};{1}", securityDistance, cycleDuration));

                for (int i = 0; i < flightsPlans.Count; i++)
                {
                    writer.WriteLine(FormatearLineaVueloGuardado(flightsPlans[i]));
                }

                foreach (List<FlightPlan> estado in historial)
                {
                    writer.WriteLine("ESTADO");
                    for (int i = 0; i < estado.Count; i++)
                    {
                        writer.WriteLine(FormatearLineaVueloGuardado(estado[i]));
                    }
                }

                List<FenomenoMeteo> fenomenos = gestorMeteo.GetFenomenosActivos();
                if (fenomenos.Count > 0)
                {
                    writer.WriteLine("METEO");
                    for (int i = 0; i < fenomenos.Count; i++)
                    {
                        writer.WriteLine(fenomenos[i].Serializar());
                    }
                }
            }
        }

        // Formatea todos los datos y métricas de un plan de vuelo en una línea serializada (parámetros: avion; devuelve: string)
        private string FormatearLineaVueloGuardado(FlightPlan avion)
        {
            return string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "{0};{1};{2};{3};{4};{5};{6};{7};{8};{9};{10};{11};{12};{13};{14};{15}",
                avion.GetId(), avion.GetCompany(),
                avion.GetOrigen().GetX(), avion.GetOrigen().GetY(),
                avion.GetDestino().GetX(), avion.GetDestino().GetY(),
                avion.GetVelocidad(),
                avion.GetCurrentPosition().GetX(), avion.GetCurrentPosition().GetY(),
                avion.GetFlightCompleted(),
                avion.SerializarWaypoints(),
                avion.GetVelocidadNominal(),
                avion.GetVelocidadTramoFinal(),
                avion.GetDistanciaRealRecorrida(),
                avion.GetTiempoRealVolado(),
                avion.GetNumeroDesvios());
        }

        // Carga y restaura una simulación completa previamente guardada desde un fichero de texto (parámetros: ruta, out distancia, out duracion; devuelve: bool)
        public bool CargarSimulacionDesdeArchivo(string ruta, out double distancia, out double duracion)
        {
            distancia = 0;
            duracion = 0;

            try
            {
                string[] lineas = File.ReadAllLines(ruta);
                if (lineas.Length == 0) return false;

                string[] config = lineas[0].Split(';');
                if (config.Length != 3 || config[0].Trim() != "SIMULACION") return false;

                distancia = Convert.ToDouble(config[1], System.Globalization.CultureInfo.InvariantCulture);
                duracion = Convert.ToDouble(config[2], System.Globalization.CultureInfo.InvariantCulture);
                if (distancia <= 0 || duracion <= 0) return false;

                FlightPlanList nuevos = new FlightPlanList();
                Stack<List<FlightPlan>> pilaTemporal = new Stack<List<FlightPlan>>();
                List<FlightPlan> estadoActual = null;
                bool leyendoMeteo = false;
                GestorMeteorologico nuevoMeteo = new GestorMeteorologico();

                for (int i = 1; i < lineas.Length; i++)
                {
                    if (string.IsNullOrWhiteSpace(lineas[i])) continue;

                    string linea = lineas[i].Trim();
                    if (linea == "ESTADO")
                    {
                        leyendoMeteo = false;
                        estadoActual = new List<FlightPlan>();
                        pilaTemporal.Push(estadoActual);
                        continue;
                    }
                    if (linea == "METEO")
                    {
                        leyendoMeteo = true;
                        estadoActual = null;
                        continue;
                    }

                    if (leyendoMeteo)
                    {
                        nuevoMeteo.RestaurarFenomenoDesdeLinea(linea);
                        continue;
                    }

                    FlightPlan avion = ParsearVueloGuardado(linea);
                    if (avion == null) return false;

                    if (estadoActual == null)
                    {
                        if (nuevos.ExisteVuelo(avion.GetId(), avion.GetCompany())) return false;
                        nuevos.AddFlightPlan(avion);
                    }
                    else
                    {
                        estadoActual.Add(avion);
                    }
                }

                if (nuevos.GetIndex() == 0) return false;

                SustituirPlanes(nuevos);
                RestaurarHistorial(pilaTemporal);
                this.gestorMeteo = nuevoMeteo;
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Reconstruye un objeto FlightPlan a partir de una línea de simulación guardada (parámetros: linea; devuelve: FlightPlan)
        private FlightPlan ParsearVueloGuardado(string linea)
        {
            string[] datos = linea.Split(';');
            if (datos.Length != 10 && datos.Length != 16) return null;

            string id = datos[0].Trim();
            string company = datos[1].Trim();
            double xi = Convert.ToDouble(datos[2], System.Globalization.CultureInfo.InvariantCulture);
            double yi = Convert.ToDouble(datos[3], System.Globalization.CultureInfo.InvariantCulture);
            double xf = Convert.ToDouble(datos[4], System.Globalization.CultureInfo.InvariantCulture);
            double yf = Convert.ToDouble(datos[5], System.Globalization.CultureInfo.InvariantCulture);
            double vel = Convert.ToDouble(datos[6], System.Globalization.CultureInfo.InvariantCulture);
            double xa = Convert.ToDouble(datos[7], System.Globalization.CultureInfo.InvariantCulture);
            double ya = Convert.ToDouble(datos[8], System.Globalization.CultureInfo.InvariantCulture);
            bool completado = Convert.ToBoolean(datos[9]);

            if (id == "" || company == "" || vel <= 0) return null;

            FlightPlan avion = new FlightPlan(id, company, xi, yi, xf, yf, vel);
            avion.GetCurrentPosition().SetX(xa);
            avion.GetCurrentPosition().SetY(ya);
            if (avion.GetOrigen().Distancia(avion.GetCurrentPosition()) > 1e-3)
            {
                avion.GetHistorialRecorrido().Add(new Position(xa, ya));
            }
            avion.SetFlightCompleted(completado);

            if (datos.Length == 16)
            {
                double velNom = Convert.ToDouble(datos[11], System.Globalization.CultureInfo.InvariantCulture);
                double velFin = Convert.ToDouble(datos[12], System.Globalization.CultureInfo.InvariantCulture);
                double distRec = Convert.ToDouble(datos[13], System.Globalization.CultureInfo.InvariantCulture);
                double tVolado = Convert.ToDouble(datos[14], System.Globalization.CultureInfo.InvariantCulture);
                int numDesv = Convert.ToInt32(datos[15], System.Globalization.CultureInfo.InvariantCulture);
                avion.RestaurarDatosTacticos(datos[10], velNom, velFin, distRec, tVolado, numDesv);
            }

            return avion;
        }

        // Restaura la pila de estados históricos invirtiendo el orden leído del archivo (parámetros: pilaLeida; no devuelve nada)
        public void RestaurarHistorial(Stack<List<FlightPlan>> pilaLeida)
        {
            historial.Clear();
            while (pilaLeida.Count > 0)
            {
                historial.Push(pilaLeida.Pop());
            }
        }

        // Sustituye la lista actual de planes de vuelo por una nueva y limpia historiales (parámetros: nuevaLista; no devuelve nada)
        public void SustituirPlanes(FlightPlanList nuevaLista)
        {
            flightsPlans.Clear();
            for (int i = 0; i < nuevaLista.GetIndex(); i++)
            {
                flightsPlans.Add(nuevaLista.GetFlightPlan(i));
            }
            historial.Clear();
            historialMeteo.Clear();
        }

        // Elimina el plan de vuelo situado en la posición indicada (parámetros: i; no devuelve nada)
        public void DeleteFlightPlan(int i)
        {
            if (i >= 0 && i < flightsPlans.Count)
            {
                flightsPlans.RemoveAt(i);
            }
        }

        // Devuelve el número total de planes de vuelo registrados en la lista (sin parámetros; devuelve: int)
        public int GetIndex()
        {
            return flightsPlans.Count;
        }

        // Añade un nuevo plan de vuelo al final de la lista (parámetros: p; no devuelve nada)
        public void AddFlightPlan(FlightPlan p)
        {
            flightsPlans.Add(p);
        }

        // Devuelve el plan de vuelo almacenado en el índice indicado o null si está fuera de rango (parámetros: i; devuelve: FlightPlan)
        public FlightPlan GetFlightPlan(int i)
        {
            if (i < 0 || i >= flightsPlans.Count)
            {
                return null;
            }

            return flightsPlans[i];
        }

        // Indica si queda al menos un vuelo activo que no haya llegado a su destino (sin parámetros; devuelve: bool)
        public bool HayVuelosEnCurso()
        {
            for (int i = 0; i < flightsPlans.Count; i++)
            {
                if (!flightsPlans[i].GetFlightCompleted())
                {
                    return true;
                }
            }
            return false;
        }

        // Avanza un ciclo de tiempo todos los vuelos en curso guardando opcionalmente el estado previo para Undo (parámetros: tiempo, guardarEstadoPrevio; no devuelve nada)
        public void Mover(double tiempo, bool guardarEstadoPrevio = true)
        {
            if (!HayVuelosEnCurso())
                return;
            if (guardarEstadoPrevio)
            {
                GuardarEstado();
            }
            for (int i = 0; i < flightsPlans.Count; i++)
            {
                if (!flightsPlans[i].GetFlightCompleted())
                {
                    flightsPlans[i].Mover(tiempo);
                    if (flightsPlans[i].EnDestino())
                    {
                        flightsPlans[i].SetFlightCompleted(true);
                    }
                }
            }
        }

        // Comprueba si existen pérdidas de separación actuales entre pares de aeronaves activas (parámetros: distanciaSeguridad; devuelve: string)
        public string ComprobarConflictos(double distanciaSeguridad)
        {
            string message = "";
            for (int i = 0; i < flightsPlans.Count; i++)
            {
                if (flightsPlans[i].EnDestino()) continue;

                for (int j = i + 1; j < flightsPlans.Count; j++)
                {
                    if (flightsPlans[j].EnDestino()) continue;
                    if (flightsPlans[i].Conflicto(flightsPlans[j], distanciaSeguridad))
                    {
                        message += $"¡Conflicto detectado entre {flightsPlans[i].GetCompany()} {flightsPlans[i].GetId()} y {flightsPlans[j].GetCompany()} {flightsPlans[j].GetId()}!\n";
                    }
                }
            }
            return message;
        }

        // Predice todos los pares de vuelos que entrarán en conflicto a lo largo de sus trayectorias futuras (parámetros: distanciaSeguridad; devuelve: string)
        public string PredecirConflictos(double distanciaSeguridad)
        {
            string mensaje = "";

            for (int i = 0; i < flightsPlans.Count; i++)
            {
                if (flightsPlans[i].EnDestino()) continue;

                for (int j = i + 1; j < flightsPlans.Count; j++)
                {
                    if (flightsPlans[j].EnDestino()) continue;

                    if (flightsPlans[i].HayConflictoFuturo(flightsPlans[j], distanciaSeguridad))
                    {
                        mensaje += $"Conflicto previsto entre {flightsPlans[i].GetCompany()} {flightsPlans[i].GetId()} y {flightsPlans[j].GetCompany()} {flightsPlans[j].GetId()}\n";
                    }
                }
            }

            if (mensaje == "")
            {
                mensaje = "No se han detectado conflictos futuros.";
            }

            return mensaje;
        }

        // Indica de forma booleana si existe algún conflicto futuro entre los vuelos activos (parámetros: distanciaSeguridad; devuelve: bool)
        public bool CompruebaConflicto(double distanciaSeguridad)
        {
            for (int i = 0; i < flightsPlans.Count; i++)
            {
                if (flightsPlans[i].EnDestino()) continue;

                for (int j = i + 1; j < flightsPlans.Count; j++)
                {
                    if (flightsPlans[j].EnDestino()) continue;

                    if (flightsPlans[i].HayConflictoFuturo(flightsPlans[j], distanciaSeguridad))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        // Construye la matriz simétrica de adyacencia de conflictos futuros entre pares de aeronaves (parámetros: distanciaSeguridad; devuelve: bool[,])
        public bool[,] ConstruirMatrizConflictos(double distanciaSeguridad)
        {
            int n = flightsPlans.Count;
            bool[,] matriz = new bool[n, n];

            for (int i = 0; i < n; i++)
            {
                if (flightsPlans[i].EnDestino()) continue;

                for (int j = i + 1; j < n; j++)
                {
                    if (flightsPlans[j].EnDestino()) continue;

                    if (flightsPlans[i].HayConflictoFuturo(flightsPlans[j], distanciaSeguridad))
                    {
                        matriz[i, j] = true;
                        matriz[j, i] = true;
                    }
                }
            }
            return matriz;
        }

        // Recalcula únicamente la fila y columna de un avión modificado en la matriz de conflictos (parámetros: matriz, indice, distanciaSeguridad; no devuelve nada)
        public void ActualizarFilaColumnaMatriz(bool[,] matriz, int indice, double distanciaSeguridad)
        {
            int n = flightsPlans.Count;
            if (indice < 0 || indice >= n) return;

            for (int j = 0; j < n; j++)
            {
                if (j == indice)
                {
                    matriz[indice, j] = false;
                    continue;
                }

                bool hayConf = !flightsPlans[indice].EnDestino() && !flightsPlans[j].EnDestino()
                    && flightsPlans[indice].HayConflictoFuturo(flightsPlans[j], distanciaSeguridad);
                matriz[indice, j] = hayConf;
                matriz[j, indice] = hayConf;
            }
        }

        // Cuenta el número total de pares en conflicto presentes en la matriz (parámetros: matriz; devuelve: int)
        private int ContarAristasConflicto(bool[,] matriz)
        {
            int n = matriz.GetLength(0);
            int total = 0;
            for (int i = 0; i < n; i++)
            {
                for (int j = i + 1; j < n; j++)
                {
                    if (matriz[i, j]) total++;
                }
            }
            return total;
        }

        // Optimiza las velocidades de las aeronaves mediante búsqueda local estocástica para eliminar conflictos futuros (parámetros: distanciaSeguridad, fijarComoNominal; devuelve: bool)
        public bool ResolverConflicto(double distanciaSeguridad, bool fijarComoNominal = false)
        {
            int n = flightsPlans.Count;
            if (n < 2) return false;

            double[] factores = new double[] { 0.30, 0.40, 0.50, 0.60, 0.70, 0.75, 0.80, 0.85, 0.90, 0.95, 1.05, 1.10, 1.15, 1.25, 1.40, 1.60, 1.85, 2.15 };

            for (int pasada = 0; pasada < 2; pasada++)
            {
                bool[,] matriz = ConstruirMatrizConflictos(distanciaSeguridad);
                int conflictosActuales = ContarAristasConflicto(matriz);
                if (conflictosActuales == 0)
                {
                    if (fijarComoNominal) FijarVelocidadesActualesComoNominales();
                    return true;
                }

                bool[,] esFrontal = new bool[n, n];
                int frontalesFijos = 0;
                for (int i = 0; i < n; i++)
                {
                    for (int j = i + 1; j < n; j++)
                    {
                        if (matriz[i, j] && EsConflictoFrontalPuro(flightsPlans[i], flightsPlans[j], distanciaSeguridad))
                        {
                            esFrontal[i, j] = true;
                            esFrontal[j, i] = true;
                            frontalesFijos++;
                        }
                    }
                }

                int resolublesActuales = conflictosActuales - frontalesFijos;
                if (resolublesActuales <= 0)
                {
                    break;
                }

                Random rng = new Random(42 + pasada);
                int mejorGlobalConflictos = conflictosActuales;
                List<FlightPlan> mejorEstadoGlobal = new List<FlightPlan>();
                for (int i = 0; i < n; i++)
                {
                    mejorEstadoGlobal.Add(flightsPlans[i].ClonarCompleto());
                }

                int sinMejora = 0;

                for (int iter = 0; iter < 300; iter++)
                {
                    if (resolublesActuales <= 0 || conflictosActuales == 0)
                    {
                        break;
                    }

                    List<int> nodosResolubles = new List<int>();
                    int maxGradoResoluble = 0;
                    int nodoMaxGrado = -1;

                    for (int i = 0; i < n; i++)
                    {
                        int gradoResoluble = 0;
                        for (int j = 0; j < n; j++)
                        {
                            if (matriz[i, j] && !esFrontal[i, j])
                            {
                                gradoResoluble++;
                            }
                        }

                        if (gradoResoluble > 0)
                        {
                            nodosResolubles.Add(i);
                            if (gradoResoluble > maxGradoResoluble)
                            {
                                maxGradoResoluble = gradoResoluble;
                                nodoMaxGrado = i;
                            }
                        }
                    }

                    if (nodosResolubles.Count == 0)
                    {
                        break;
                    }

                    int nodoElegido = (iter % 3 == 0 && nodoMaxGrado != -1)
                        ? nodoMaxGrado
                        : nodosResolubles[rng.Next(0, nodosResolubles.Count)];

                    int aristasAntesNodo = 0;
                    for (int j = 0; j < n; j++)
                    {
                        if (matriz[nodoElegido, j]) aristasAntesNodo++;
                    }

                    FlightPlan respaldoAvion = flightsPlans[nodoElegido].ClonarCompleto();
                    int mejorAristasNodo = aristasAntesNodo;
                    double mejorFactor = 1.0;

                    for (int f = 0; f < factores.Length; f++)
                    {
                        flightsPlans[nodoElegido] = respaldoAvion.ClonarCompleto();
                        flightsPlans[nodoElegido].EscalarVelocidadesRuta(factores[f]);

                        int aristasCandidato = 0;
                        if (!flightsPlans[nodoElegido].EnDestino())
                        {
                            for (int j = 0; j < n; j++)
                            {
                                if (j != nodoElegido && !flightsPlans[j].EnDestino())
                                {
                                    if (flightsPlans[nodoElegido].HayConflictoFuturo(flightsPlans[j], distanciaSeguridad))
                                    {
                                        aristasCandidato++;
                                    }
                                }
                            }
                        }

                        bool aceptarEmpate = (aristasCandidato == mejorAristasNodo && sinMejora > 15 && rng.Next(0, 3) == 0);
                        if (aristasCandidato < mejorAristasNodo || aceptarEmpate)
                        {
                            mejorAristasNodo = aristasCandidato;
                            mejorFactor = factores[f];
                        }
                    }

                    flightsPlans[nodoElegido] = respaldoAvion.ClonarCompleto();
                    flightsPlans[nodoElegido].EscalarVelocidadesRuta(mejorFactor);

                    ActualizarFilaColumnaMatriz(matriz, nodoElegido, distanciaSeguridad);
                    conflictosActuales = ContarAristasConflicto(matriz);
                    resolublesActuales = Math.Max(0, conflictosActuales - frontalesFijos);

                    if (conflictosActuales < mejorGlobalConflictos)
                    {
                        mejorGlobalConflictos = conflictosActuales;
                        mejorEstadoGlobal.Clear();
                        for (int i = 0; i < n; i++)
                        {
                            mejorEstadoGlobal.Add(flightsPlans[i].ClonarCompleto());
                        }
                        sinMejora = 0;
                    }
                    else
                    {
                        sinMejora++;
                    }
                }

                for (int i = 0; i < n; i++)
                {
                    flightsPlans[i] = mejorEstadoGlobal[i].ClonarCompleto();
                }
            }

            if (fijarComoNominal) FijarVelocidadesActualesComoNominales();
            return ContarAristasConflicto(ConstruirMatrizConflictos(distanciaSeguridad)) == 0;
        }

        // Parsea una línea CSV de plan de vuelo y la añade si es válida y no está duplicada (parámetros: linea; devuelve: bool)
        public bool CargarUnaLinea(string linea)
        {
            if (string.IsNullOrWhiteSpace(linea)) return false;

            try
            {
                string[] datos = linea.Split(',');
                if (datos.Length != 7) return false;

                string id = datos[0].Trim();
                string company = datos[1].Trim();
                double xi = Convert.ToDouble(datos[2].Trim());
                double yi = Convert.ToDouble(datos[3].Trim());
                double xf = Convert.ToDouble(datos[4].Trim());
                double yf = Convert.ToDouble(datos[5].Trim());
                double vel = Convert.ToDouble(datos[6].Trim());

                if (xi < 0 || yi < 0 || xf < 0 || yf < 0 || vel <= 0 || id == "" || company == "" || ExisteVuelo(id, company))
                {
                    return false;
                }

                AddFlightPlan(new FlightPlan(id, company, xi, yi, xf, yf, vel));
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // Reinicia todos los planes de vuelo al origen y limpia historiales y meteorología (sin parámetros; no devuelve nada)
        public void ResetAll()
        {
            for (int i = 0; i < flightsPlans.Count; i++)
            {
                this.GetFlightPlan(i).Restart();
            }
            historial.Clear();
            gestorMeteo.LimpiarTodo();
            historialMeteo.Clear();
        }

        // Evalúa si asignar una nueva velocidad a un vuelo provoca conflictos futuros respecto al resto (parámetros: indiceAvion, nuevaVelocidad, distanciaSeguridad; devuelve: bool)
        public bool HayConflictoConNuevaVelocidad(int indiceAvion, double nuevaVelocidad, double distanciaSeguridad)
        {
            FlightPlan planModificado = flightsPlans[indiceAvion].ClonarEnOrigen(nuevaVelocidad);

            for (int i = 0; i < flightsPlans.Count; i++)
            {
                if (i != indiceAvion)
                {
                    FlightPlan otroPlan = flightsPlans[i].ClonarEnOrigen(flightsPlans[i].GetVelocidadNominal());
                    if (planModificado.HayConflictoFuturo(otroPlan, distanciaSeguridad))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // Comprueba si ya existe un plan de vuelo con el mismo indicativo y aerolínea (parámetros: id, company; devuelve: bool)
        public bool ExisteVuelo(string id, string company)
        {
            for (int i = 0; i < flightsPlans.Count; i++)
            {
                if (flightsPlans[i].GetId().ToUpper() == id.Trim().ToUpper() &&
                    flightsPlans[i].GetCompany().ToUpper() == company.Trim().ToUpper())
                {
                    return true;
                }
            }
            return false;
        }

        // Exporta un informe tabular con las modificaciones manuales de velocidad y datos de contacto de la aerolínea (parámetros: original, cambiado, db; no devuelve nada)
        public void EscribirCambiosVelocidad(List<FlightPlan> original, List<FlightPlan> cambiado, Database db)
        {
            using (StreamWriter writer = new StreamWriter("CambiosVelocidad.txt"))
            {
                writer.WriteLine("Cambios de velocidad realizados:");
                writer.WriteLine("Vuelo\tCompañía\tEmail\tTelefono\tVelocidad Original\tVelocidad Nueva");
                for (int i = 0; i < original.Count; i++)
                {
                    FlightPlan planOriginal = original[i];
                    FlightPlan planCambiado = cambiado[i];
                    (string telefono, string email) = db.AirlineTelEmail(planOriginal.GetCompany());
                    writer.WriteLine($"{planOriginal.GetId()}\t{planOriginal.GetCompany()}\t{email}\t{telefono}\t{planOriginal.GetVelocidadNominal()}\t{planCambiado.GetVelocidadNominal()}");
                }
            }
        }

        // Consolida las velocidades actuales de todos los vuelos como sus nuevas velocidades nominales (sin parámetros; no devuelve nada)
        private void FijarVelocidadesActualesComoNominales()
        {
            for (int i = 0; i < flightsPlans.Count; i++)
            {
                flightsPlans[i].SetVelocidadNominal(flightsPlans[i].GetVelocidad());
            }
        }

        // Detecta si dos aeronaves vuelan en sentidos opuestos sobre la misma línea de trayectoria (parámetros: a, b, distanciaSeguridad; devuelve: bool)
        private bool EsConflictoFrontalPuro(FlightPlan a, FlightPlan b, double distanciaSeguridad)
        {
            double dxa = a.GetDestino().GetX() - a.GetCurrentPosition().GetX();
            double dya = a.GetDestino().GetY() - a.GetCurrentPosition().GetY();
            double dxb = b.GetDestino().GetX() - b.GetCurrentPosition().GetX();
            double dyb = b.GetDestino().GetY() - b.GetCurrentPosition().GetY();

            double la = Math.Sqrt(dxa * dxa + dya * dya);
            double lb = Math.Sqrt(dxb * dxb + dyb * dyb);
            if (la < 1e-6 || lb < 1e-6) return false;

            double uax = dxa / la, uay = dya / la;
            double ubx = dxb / lb, uby = dyb / lb;

            double prodEscalar = uax * ubx + uay * uby;
            if (prodEscalar > -0.95) return false;

            double rx = b.GetCurrentPosition().GetX() - a.GetCurrentPosition().GetX();
            double ry = b.GetCurrentPosition().GetY() - a.GetCurrentPosition().GetY();
            double distLateral = Math.Abs(rx * uay - ry * uax);

            return distLateral < distanciaSeguridad;
        }

        // Restaura las velocidades nominales de todos los planes al valor original del fichero antes de re-optimizar (sin parámetros; no devuelve nada)
        public void RestaurarVelocidadesOriginales()
        {
            for (int i = 0; i < flightsPlans.Count; i++)
            {
                flightsPlans[i].RestaurarVelocidadOriginalArchivo();
            }
        }
    }
}