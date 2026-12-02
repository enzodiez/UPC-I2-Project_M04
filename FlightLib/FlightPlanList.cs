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

        //Método para guardar estado:

        private void GuardarEstado()
        {
            List<FlightPlan> estado = new List<FlightPlan>();
            for (int i = 0; i < flightsPlans.Count; i++)
            {
                FlightPlan avion = flightsPlans[i];
                FlightPlan copia = new FlightPlan(avion.GetId(),avion.GetCompany(),avion.GetOrigen().GetX(),avion.GetOrigen().GetY(),avion.GetDestino().GetX(),avion.GetDestino().GetY(),avion.GetVelocidad());

                copia.GetCurrentPosition().SetX(avion.GetCurrentPosition().GetX());
                copia.GetCurrentPosition().SetY(avion.GetCurrentPosition().GetY());
                copia.SetFlightCompleted(avion.GetFlightCompleted());
                estado.Add(copia);
            }
            historial.Push(estado);
        }

        //Métodos para deshacer:
        public bool PuedeDeshacer() //Comprobar.
        {
            return historial.Count > 0;
        }

        public bool DeshacerUltimoPaso()
        {
            if (!PuedeDeshacer())
                return false;
            flightsPlans = historial.Pop();
            return true;
        }


        //Guardar en fichero:
        public void GuardarEnArchivo(string ruta, double securityDistance, double cycleDuration)
        {
            StreamWriter writer = new StreamWriter(ruta);
            // Datos generales
            writer.WriteLine("SIMULACION;" + securityDistance + ";" + cycleDuration);

            // Guardamos todos los aviones
            for (int i = 0; i < flightsPlans.Count; i++)
            {
                FlightPlan avion = flightsPlans[i];
                writer.WriteLine(avion.GetId() + ";" +avion.GetCompany() + ";" +avion.GetOrigen().GetX() + ";" +avion.GetOrigen().GetY() + ";" +avion.GetDestino().GetX() + ";" +avion.GetDestino().GetY() + ";" +avion.GetVelocidad() + ";" +avion.GetCurrentPosition().GetX() + ";" +avion.GetCurrentPosition().GetY() + ";" +avion.GetFlightCompleted());
            }

            // Guardamos cada estado de la pila separado por una cabecera ESTADO
            foreach (List<FlightPlan> estado in historial)
            {
                writer.WriteLine("ESTADO");
                for (int i = 0; i < estado.Count; i++)
                {
                    FlightPlan avion = estado[i];
                    writer.WriteLine(avion.GetId() + ";" + avion.GetCompany() + ";" + avion.GetOrigen().GetX() + ";" + avion.GetOrigen().GetY() + ";" + avion.GetDestino().GetX() + ";" + avion.GetDestino().GetY() + ";" + avion.GetVelocidad() + ";" + avion.GetCurrentPosition().GetX() + ";" + avion.GetCurrentPosition().GetY() + ";" + avion.GetFlightCompleted());
                }
            }
            writer.Close();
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

        // Construye la matriz de adyacencia booleana de conflictos futuros entre todas las aeronaves activas (parámetros: distanciaSeguridad; devuelve: bool[,])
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

        // Cuenta el número total de conflictos (aristas) en la matriz de adyacencia booleana (parámetros: matriz; devuelve: int)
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

        // Resuelve conflictos mediante optimización iterativa sobre el grafo de adyacencia con límite estricto de tiempo/iteraciones (parámetros: distanciaSeguridad; devuelve: bool)
        public bool ResolverConflicto(double distanciaSeguridad)
        {
            int n = flightsPlans.Count;
            if (n < 2)
            {
                return false;
            }

            bool[,] matrizInicial = ConstruirMatrizConflictos(distanciaSeguridad);
            int conflictosIniciales = ContarAristasConflicto(matrizInicial);
            if (conflictosIniciales == 0)
            {
                return true;
            }

            double[] velocidadesOriginales = new double[n];
            double[] mejoresVelocidades = new double[n];
            for (int i = 0; i < n; i++)
            {
                velocidadesOriginales[i] = flightsPlans[i].GetVelocidad();
                mejoresVelocidades[i] = velocidadesOriginales[i];
            }

            int mejorConteoConflictos = conflictosIniciales;
            double[] factores = new double[] {
                0.20, 0.30, 0.40, 0.50, 0.60, 0.70, 0.80, 0.90, 0.95,
                1.00,
                1.05, 1.15, 1.25, 1.40, 1.60, 1.80, 2.00, 2.25, 2.50
            };

            Random rng = new Random(42);
            int maxIteraciones = 150;

            for (int iter = 0; iter < maxIteraciones; iter++)
            {
                bool[,] matrizActual = ConstruirMatrizConflictos(distanciaSeguridad);
                int conflictosActuales = ContarAristasConflicto(matrizActual);

                if (conflictosActuales == 0)
                {
                    return true;
                }

                // Calculamos el grado de cada nodo (cuántos conflictos tiene cada avión)
                List<int> nodosEnConflicto = new List<int>();
                int maxGrado = 0;
                for (int i = 0; i < n; i++)
                {
                    int grado = 0;
                    for (int j = 0; j < n; j++)
                    {
                        if (matrizActual[i, j])
                        {
                            grado++;
                        }
                    }
                    if (grado > 0)
                    {
                        nodosEnConflicto.Add(i);
                        if (grado > maxGrado)
                        {
                            maxGrado = grado;
                        }
                    }
                }

                // Seleccionamos un nodo conflictivo priorizando los de mayor grado
                int nodoElegido = nodosEnConflicto[rng.Next(0, nodosEnConflicto.Count)];
                if (iter % 2 == 0)
                {
                    for (int k = 0; k < nodosEnConflicto.Count; k++)
                    {
                        int cand = nodosEnConflicto[k];
                        int g = 0;
                        for (int j = 0; j < n; j++)
                        {
                            if (matrizActual[cand, j]) g++;
                        }
                        if (g == maxGrado)
                        {
                            nodoElegido = cand;
                            break;
                        }
                    }
                }

                // Buscamos la velocidad para 'nodoElegido' que minimiza las aristas en la matriz global
                double velPrevia = flightsPlans[nodoElegido].GetVelocidad();
                double mejorVelLocal = velPrevia;
                int mejorScoreLocal = conflictosActuales;

                for (int f = 0; f < factores.Length; f++)
                {
                    double velCandidata = velocidadesOriginales[nodoElegido] * factores[f];
                    flightsPlans[nodoElegido].SetVelocidad(velCandidata);

                    int nuevosConflictos = ContarAristasConflicto(ConstruirMatrizConflictos(distanciaSeguridad));
                    if (nuevosConflictos < mejorScoreLocal || (nuevosConflictos == mejorScoreLocal && rng.Next(0, 3) == 0))
                    {
                        mejorScoreLocal = nuevosConflictos;
                        mejorVelLocal = velCandidata;
                    }
                }

                flightsPlans[nodoElegido].SetVelocidad(mejorVelLocal);

                if (mejorScoreLocal < mejorConteoConflictos)
                {
                    mejorConteoConflictos = mejorScoreLocal;
                    for (int i = 0; i < n; i++)
                    {
                        mejoresVelocidades[i] = flightsPlans[i].GetVelocidad();
                    }
                }
            }

            // Si tras 150 iteraciones no se llegó a 0 conflictos, restauramos las velocidades originales
            // (o si prefieres aplicar la mejor reducción parcial, comenta este bucle y devuelve false)
            for (int i = 0; i < n; i++)
            {
                flightsPlans[i].SetVelocidad(velocidadesOriginales[i]);
            }
            return false;
        }

        // Valida y añade un único plan de vuelo a partir de una línea de texto CSV; devuelve true si se cargó correctamente (parámetros: linea; devuelve: bool)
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

        public void ResetAll()
        {
            for(int i=0;i< flightsPlans.Count; i++)
            {
                this.GetFlightPlan(i).Restart(); //reiniciamos la posicion actual de todos los vuelos
                historial.Clear(); // Elimina los pasos guardados en el Stack de posiciones.
            }//no necesitamos llamar a flightplans. (usamos this porque estamos dentro de la clase)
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