using FlightLib;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SimulatorInterface
{
    public partial class NewFlightPlanInterface : Form
    {
        int contadorfile = 0;
        FlightPlanList listaPlanes;
        bool simulacionCargada = false;
        double distanciaCargada;
        double cicloCargado;

        // Indica si el usuario cargó una simulación completa guardada en lugar de vuelos individuales (sin parámetros; devuelve: bool)
        public bool EsSimulacionCargada()
        {
            return simulacionCargada;
        }

        // Devuelve la distancia de seguridad recuperada desde el fichero de simulación guardado (sin parámetros; devuelve: double)
        public double DameDistanciaCargada()
        {
            return distanciaCargada;
        }

        // Devuelve la duración de ciclo recuperada desde el fichero de simulación guardado (sin parámetros; devuelve: double)
        public double DameCicloCargado()
        {
            return cicloCargado;
        }

        // Inicializa el formulario de alta manual o carga desde fichero de planes de vuelo (parámetros: listaPlanes; no devuelve nada)
        public NewFlightPlanInterface(FlightPlanList listaPlanes)
        {
            InitializeComponent();
            this.listaPlanes = listaPlanes;
        }

        // Delega en FlightLib la restauración de una simulación completa incluyendo meteorología y desvíos (parámetros: rutaArchivo; no devuelve nada)
        private void CargarSimulacion(string rutaArchivo)
        {
            double dist = 0;
            double ciclo = 0;

            if (listaPlanes.CargarSimulacionDesdeArchivo(rutaArchivo, out dist, out ciclo))
            {
                distanciaCargada = dist;
                cicloCargado = ciclo;
                simulacionCargada = true;
                MessageBox.Show("Simulation (including weather & tactical detours) loaded successfully.");
                Close();
            }
            else
            {
                MessageBox.Show("Error loading simulation.");
            }
        }

        // Valida los datos introducidos manualmente en los cuadros de texto y añade el nuevo plan de vuelo (parámetros: sender, e; no devuelve nada)
        private void Guardar_Click(object sender, EventArgs e)
        {
            try
            {
                if (Convert.ToDouble(IX.Text) < 0 || Convert.ToDouble(IY.Text) < 0 || Convert.ToDouble(FX.Text) < 0 || Convert.ToDouble(FY.Text) < 0 || Convert.ToDouble(Speed.Text) <= 0)
                {
                    MessageBox.Show("The values cannot be negative (and speed must be greater than 0).");
                }
                else if (CallSign.Text.Trim() == "" || airline.Text.Trim() == "")
                {
                    MessageBox.Show("The call sign nor the airline cannot be empty.");
                }
                else if (listaPlanes.ExisteVuelo(CallSign.Text, airline.Text))
                {
                    MessageBox.Show("This flight plan already exists.");
                }
                else
                {
                    FlightPlan flightPlan = new FlightPlan(CallSign.Text.Trim(), airline.Text.Trim(), Convert.ToDouble(IX.Text), Convert.ToDouble(IY.Text), Convert.ToDouble(FX.Text), Convert.ToDouble(FY.Text), Convert.ToDouble(Speed.Text));
                    listaPlanes.AddFlightPlan(flightPlan);
                    MessageBox.Show($"You successfully loaded this flight plan! You now have: {listaPlanes.GetIndex()} flights in total");

                    CallSign.Clear();
                    airline.Clear();
                    IX.Clear();
                    IY.Clear();
                    FX.Clear();
                    FY.Clear();
                    Speed.Clear();
                }
            }
            catch (FormatException)
            {
                MessageBox.Show("Format error.");
            }
        }

        // Permite seleccionar un archivo de planes de vuelo, una simulación guardada o un escenario meteorológico (parámetros: sender, e; no devuelve nada)
        private void fileselectorBtn_Click(object sender, EventArgs e)
        {
            OpenFileDialog openfile = new OpenFileDialog();
            openfile.Title = "Select a flight plan, simulation or weather file";
            openfile.Filter = "Text files (*.txt)|*.txt";

            if (openfile.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    routeBox.Text = openfile.FileName;
                    string[] lineas = File.ReadAllLines(openfile.FileName);
                    if (lineas.Length > 0 && lineas[0].StartsWith("SIMULACION"))
                    {
                        CargarSimulacion(openfile.FileName);
                        return;
                    }

                    bool esFicheroMeteo = false;
                    for (int k = 0; k < lineas.Length; k++)
                    {
                        string l = lineas[k].Trim().ToUpper();
                        if (l.StartsWith("TORMENTA,") || l.StartsWith("TORNADO,") || l.StartsWith("NIEBLA,"))
                        {
                            esFicheroMeteo = true;
                            break;
                        }
                    }

                    progressBarLoad.Visible = true;
                    progressBarLoad.Minimum = 0;
                    progressBarLoad.Maximum = lineas.Length;
                    progressBarLoad.Value = 0;
                    contadorfile = 0;
                    int errores = 0;

                    for (int i = 0; i < lineas.Length; i++)
                    {
                        progressBarLoad.Value = i + 1;
                        Application.DoEvents();
                        System.Threading.Thread.Sleep(100);

                        if (string.IsNullOrWhiteSpace(lineas[i]) || lineas[i].Trim().StartsWith("#"))
                        {
                            continue;
                        }

                        bool ok = esFicheroMeteo
                            ? listaPlanes.GetGestorMeteorologico().CargarUnaLineaMeteo(lineas[i])
                            : listaPlanes.CargarUnaLinea(lineas[i]);

                        if (ok)
                        {
                            contadorfile++;
                        }
                        else
                        {
                            errores++;
                        }
                    }

                    if (progressBarLoad.Maximum > 0)
                    {
                        progressBarLoad.Value = progressBarLoad.Maximum;
                        if (progressBarLoad.Maximum > 1)
                        {
                            progressBarLoad.Value = progressBarLoad.Maximum - 1;
                            progressBarLoad.Value = progressBarLoad.Maximum;
                        }
                        progressBarLoad.Refresh();
                        Application.DoEvents();
                        System.Threading.Thread.Sleep(220);
                    }

                    progressBarLoad.Visible = false;

                    if (errores > 0)
                    {
                        MessageBox.Show($"Se han omitido {errores} líneas por tener errores de formato, datos inválidos o elementos duplicados.");
                    }
                    if (contadorfile != 0)
                    {
                        if (esFicheroMeteo)
                        {
                            MessageBox.Show($"Se han cargado {contadorfile} fenómenos meteorológicos en el espacio aéreo.");
                        }
                        else
                        {
                            MessageBox.Show($"You successfully loaded {contadorfile} flights from the file you selected! You now have: {listaPlanes.GetIndex()} flights in total");
                        }
                    }
                }
                catch (Exception ex)
                {
                    progressBarLoad.Visible = false;
                    MessageBox.Show("Error al leer el archivo: " + ex.Message);
                }
            }
        }

        // Cierra la ventana de creación y carga de planes de vuelo (parámetros: sender, e; no devuelve nada)
        private void CloseBtn_Click(object sender, EventArgs e)
        {
            Close();
        }
    }
}