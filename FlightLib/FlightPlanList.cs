using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography.X509Certificates;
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

        // Devuelve el gestor meteorológico asociado a esta lista de planes de vuelo (sin parámetros; devuelve: GestorMeteorologico)
        public GestorMeteorologico GetGestorMeteorologico()
        {
            return this.gestorMeteo;
        }

        // Guarda una instantánea completa de vuelos y fenómenos meteorológicos en las pilas Undo
        private void GuardarEstado()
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

        //Métodos para deshacer:
        public bool PuedeDeshacer() //Comprobar.
        {
            return historial.Count > 0;
        }

        // Restaura la posición de los vuelos y de los fenómenos meteorológicos al ciclo inmediatamente anterior (sin parámetros; devuelve: bool)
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


        // Serializa en fichero la configuración, los vuelos con sus desvíos, la pila Undo y los fenómenos meteorológicos activos
        public void GuardarEnArchivo(string ruta, double securityDistance, double cycleDuration)
        {
            StreamWriter writer = new StreamWriter(ruta);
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

            writer.Close();
        }

        // Formatea una línea de vuelo con sus coordenadas, velocidad actual, waypoints de desvío y métricas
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

        // Restaura una simulación completa (vuelos, desvíos, historial Undo y meteorología) desde archivo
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

        // Reconstruye un FlightPlan desde una línea guardada (soporta formato base de 10 campos y extendido de 16 campos)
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

        // Restaura la pila de historial volcando una pila auxiliar leída del fichero
        public void RestaurarHistorial(Stack<List<FlightPlan>> pilaLeida)
        {
            historial.Clear();
            while (pilaLeida.Count > 0)
            {
                historial.Push(pilaLeida.Pop());
            }
        }

        //Al cargar simulaciones guardadas, necesitamos un método que sustituya los aviones.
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

        // Elimina el plan de vuelo en el índice indicado si es válido
        public void DeleteFlightPlan(int i)
        {
            if (i >= 0 && i < flightsPlans.Count)
            {
                flightsPlans.RemoveAt(i);
            }
        }

        //Versión 1:
        public int GetIndex()
        {
            return flightsPlans.Count;
        }
        public void AddFlightPlan(FlightPlan p)
        {
            flightsPlans.Add(p);
        }
        public FlightPlan GetFlightPlan(int i)
        {
            if (i < 0 || i >= flightsPlans.Count)
            {
                return null;
            }

            return flightsPlans[i];
        }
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
        public void Mover(double tiempo)
        {
            if (!HayVuelosEnCurso())
                return;
            GuardarEstado();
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
        
        public string ComprobarConflictos(double distanciaSeguridad)
        {
            string message = "";
            for (int i = 0; i < flightsPlans.Count; i++)
            {
                if (flightsPlans[i].EnDestino())
                {
                    continue;
                }

                for (int j = i + 1; j < flightsPlans.Count; j++)
                {
                    if (flightsPlans[j].EnDestino())
                    {
                        continue;
                    }
                    else if (flightsPlans[i].Conflicto(flightsPlans[j], distanciaSeguridad))
                    {
                        message += $"¡Conflicto detectado entre {flightsPlans[i].GetCompany()} {flightsPlans[i].GetId()} y {flightsPlans[j].GetCompany()} {flightsPlans[j].GetId()}!\n";
                    }
                }
            }
            return message;
        }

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
                        return true; // Salida inmediata al encontrar el primer conflicto
                    }
                }
            }
            return false;
        }

        // Construye la matriz de adyacencia booleana de conflictos futuros entre todas las aeronaves activas
        public bool[,] ConstruirMatrizConflictos(double distanciaSeguridad)
        {
            int n = flightsPlans.Count;
            bool[,] matriz = new bool[n, n];

            for (int i = 0; i < n; i++)
            {
                if (flightsPlans[i].EnDestino())
                {
                    continue;
                }

                for (int j = i + 1; j < n; j++)
                {
                    if (flightsPlans[j].EnDestino())
                    {
                        continue;
                    }

                    if (flightsPlans[i].HayConflictoFuturo(flightsPlans[j], distanciaSeguridad))
                    {
                        matriz[i, j] = true;
                        matriz[j, i] = true;
                    }
                }
            }
            return matriz;
        }

        // Cuenta el número total de conflictos (aristas) en la matriz de adyacencia booleana
        private int ContarAristasConflicto(bool[,] matriz)
        {
            int n = matriz.GetLength(0);
            int total = 0;
            for (int i = 0; i < n; i++)
            {
                for (int j = i + 1; j < n; j++)
                {
                    if (matriz[i, j])
                    {
                        total++;
                    }
                }
            }
            return total;
        }

        // Resuelve conflictos mediante optimización iterativa incremental sobre el grafo de adyacencia
        public bool ResolverConflicto(double distanciaSeguridad)
        {
            int n = flightsPlans.Count;
            if (n < 2)
            {
                return false;
            }

            bool[,] matriz = ConstruirMatrizConflictos(distanciaSeguridad);
            int conflictosActuales = ContarAristasConflicto(matriz);
            if (conflictosActuales == 0)
            {
                return true;
            }

            FlightPlan[] respaldoGlobal = new FlightPlan[n];
            for (int i = 0; i < n; i++)
            {
                respaldoGlobal[i] = flightsPlans[i].ClonarCompleto();
            }

            double[] factores = new double[] { 0.30, 0.40, 0.50, 0.60, 0.70, 0.75, 0.80, 0.85, 0.90, 0.95, 1.00, 1.05, 1.10, 1.15, 1.20, 1.30, 1.45, 1.65, 1.90 };
            Random rng = new Random(42);
            int maxIteraciones = 160;

            for (int iter = 0; iter < maxIteraciones; iter++)
            {
                if (conflictosActuales == 0)
                {
                    return true;
                }

                List<int> nodosEnConflicto = new List<int>();
                int maxGrado = 0;
                int nodoMaxGrado = -1;

                for (int i = 0; i < n; i++)
                {
                    int grado = 0;
                    for (int j = 0; j < n; j++)
                    {
                        if (matriz[i, j]) grado++;
                    }
                    if (grado > 0)
                    {
                        nodosEnConflicto.Add(i);
                        if (grado > maxGrado)
                        {
                            maxGrado = grado;
                            nodoMaxGrado = i;
                        }
                    }
                }

                int nodoElegido = (iter % 2 == 0 && nodoMaxGrado != -1)
                    ? nodoMaxGrado
                    : nodosEnConflicto[rng.Next(0, nodosEnConflicto.Count)];

                // Contamos aristas actuales incidentes en nodoElegido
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

                    if (aristasCandidato < mejorAristasNodo || (aristasCandidato == mejorAristasNodo && rng.Next(0, 3) == 0))
                    {
                        mejorAristasNodo = aristasCandidato;
                        mejorFactor = factores[f];
                    }
                }

                flightsPlans[nodoElegido] = respaldoAvion.ClonarCompleto();
                flightsPlans[nodoElegido].EscalarVelocidadesRuta(mejorFactor);

                // Actualizamos únicamente la fila/columna de nodoElegido en la matriz
                for (int j = 0; j < n; j++)
                {
                    if (j == nodoElegido) continue;
                    bool hayConf = !flightsPlans[nodoElegido].EnDestino() && !flightsPlans[j].EnDestino()
                        && flightsPlans[nodoElegido].HayConflictoFuturo(flightsPlans[j], distanciaSeguridad);
                    matriz[nodoElegido, j] = hayConf;
                    matriz[j, nodoElegido] = hayConf;
                }
                conflictosActuales = ContarAristasConflicto(matriz);
            }

            if (conflictosActuales == 0)
            {
                return true;
            }

            for (int i = 0; i < n; i++)
            {
                flightsPlans[i] = respaldoGlobal[i].ClonarCompleto();
            }
            return false;
        }

        // Valida y añade un único plan de vuelo a partir de una línea de texto CSV; devuelve true si se cargó correctamente
        public bool CargarUnaLinea(string linea)
        {
            if (string.IsNullOrWhiteSpace(linea))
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

        // Reinicia todos los vuelos a su origen, vacía la pila Undo y limpia los fenómenos meteorológicos (sin parámetros; no devuelve nada)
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

        // Comprueba si asignar 'nuevaVelocidad' al avión indicado provoca conflictos desde el inicio de la simulación
        public bool HayConflictoConNuevaVelocidad(int indiceAvion, double nuevaVelocidad, double distanciaSeguridad)
        {
            FlightPlan planModificado = flightsPlans[indiceAvion].ClonarEnOrigen(nuevaVelocidad);

            for (int i = 0; i < flightsPlans.Count; i++)
            {
                if (i != indiceAvion)
                {
                    FlightPlan otroPlan = flightsPlans[i].ClonarEnOrigen(flightsPlans[i].GetVelocidad());
                    if (planModificado.HayConflictoFuturo(otroPlan, distanciaSeguridad))
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        // Comprueba si ya existe un plan de vuelo con la misma aerolínea e identificador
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
    }
}