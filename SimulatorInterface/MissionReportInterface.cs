using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.CompilerServices;
using System.Text;
using System.Windows.Forms;
using FlightLib;

namespace SimulatorInterface
{
    public partial class MissionReportInterface : Form
    {
        FlightPlanList listaPlanes;
        PlanificadorTacticoMeteo planificador;
        GeneradorInformesMision generador;
        double distanciaSeguridad;
        double duracionCiclo;
        List<string> historialCambios; // Lista para guardar cambios de velocidad

        TextBox txtInformeTexto;
        DataGridView gridVuelos;
        ListBox lstBitacora;

        public MissionReportInterface(FlightPlanList listaPlanes, PlanificadorTacticoMeteo planificador, GeneradorInformesMision generador, double distanciaSeguridad, double duracionCiclo)
        {
            this.listaPlanes = listaPlanes;
            this.planificador = planificador;
            this.generador = generador;
            this.distanciaSeguridad = distanciaSeguridad;
            this.duracionCiclo = duracionCiclo;

            InicializarComponentes();
            CargarDatosInforme();
        }
        public void SetHistorialCambios(List<string> historial)
        {
            this.historialCambios = historial;
        }
        private void InicializarComponentes()
        {
            this.Text = "Telemetría del Sector, Análisis IA e Informes de Misión";
            this.Size = new Size(980, 640);
            this.StartPosition = FormStartPosition.CenterParent;
            this.MinimumSize = new Size(820, 520);

            TabControl tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;

            // Pestaña 1: Informe operacional completo
            TabPage tabResumen = new TabPage("Resumen Ejecutivo y Análisis IA");
            txtInformeTexto = new TextBox();
            txtInformeTexto.Multiline = true;
            txtInformeTexto.ReadOnly = true;
            txtInformeTexto.ScrollBars = ScrollBars.Both;
            txtInformeTexto.WordWrap = false;
            txtInformeTexto.Font = new Font("Consolas", 9.5f);
            txtInformeTexto.BackColor = Color.FromArgb(18, 24, 32);
            txtInformeTexto.ForeColor = Color.LightGreen;
            txtInformeTexto.Dock = DockStyle.Fill;
            tabResumen.Controls.Add(txtInformeTexto);

            // Pestaña 2: Tabla detallada de telemetría por vuelo
            TabPage tabTabla = new TabPage("Telemetría por Aeronave");
            gridVuelos = new DataGridView();
            gridVuelos.Dock = DockStyle.Fill;
            gridVuelos.ReadOnly = true;
            gridVuelos.AllowUserToAddRows = false;
            gridVuelos.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gridVuelos.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            tabTabla.Controls.Add(gridVuelos);

            // Pestaña 3: Bitácora cronológica de decisiones tácticas ATC
            TabPage tabBitacora = new TabPage("Bitácora de Decisiones Tácticas");
            lstBitacora = new ListBox();
            lstBitacora.Dock = DockStyle.Fill;
            lstBitacora.Font = new Font("Consolas", 9.5f);
            tabBitacora.Controls.Add(lstBitacora);

            tabs.TabPages.Add(tabResumen);
            tabs.TabPages.Add(tabTabla);
            tabs.TabPages.Add(tabBitacora);

            // Barra inferior de botones de exportación y refresco
            Panel panelInferior = new Panel();
            panelInferior.Dock = DockStyle.Bottom;
            panelInferior.Height = 52;
            panelInferior.Padding = new Padding(10, 8, 10, 8);

            Button btnExportTxt = new Button();
            btnExportTxt.Text = "Exportar Informe (.TXT)";
            btnExportTxt.Width = 185;
            btnExportTxt.Dock = DockStyle.Left;
            btnExportTxt.Click += BtnExportTxt_Click;

            Button btnExportCsv = new Button();
            btnExportCsv.Text = "Exportar Métricas (.CSV)";
            btnExportCsv.Width = 185;
            btnExportCsv.Dock = DockStyle.Left;
            btnExportCsv.Click += BtnExportCsv_Click;

            Button btnActualizar = new Button();
            btnActualizar.Text = "Refrescar Datos";
            btnActualizar.Width = 145;
            btnActualizar.Dock = DockStyle.Right;
            btnActualizar.Click += (s, e) => CargarDatosInforme();

            Button btnExportarTxt = new Button();
            btnExportarTxt.Text = "Exportar Cambios Velocidad";
            btnExportarTxt.Width = 185;
            btnExportarTxt.Dock = DockStyle.Left;
            btnExportarTxt.Click += (s, e) =>
            {
                try
                {
                    SaveFileDialog dlg = new SaveFileDialog
                    {
                        Filter = "Archivo de texto (*.txt)|*.txt",
                        FileName = "historial_cambios_velocidad.txt",
                        Title = "Guardar historial de cambios de velocidad"
                    };
                    if (dlg.ShowDialog() == DialogResult.OK)
                    {


                        StringBuilder sb = new StringBuilder();
                        sb.AppendLine("Historial de Cambios de Velocidad:");
                        sb.AppendLine("----------------------------------");
                        if (this.historialCambios != null && this.historialCambios.Count > 0)
                        {
                            foreach (string cambio in this.historialCambios)
                            {
                                sb.AppendLine(cambio);
                            }
                        }
                        else
                        {
                            sb.AppendLine("No se han registrado cambios de velocidad durante la simulación.");
                        }
                        StreamWriter w = new StreamWriter(dlg.FileName);
                        w.WriteLine(sb.ToString());
                        w.Close();

                        MessageBox.Show("Informe de cambios de velocidad guardado en 'historial_cambios_velocidad.txt'!");

                    }
                    dlg.Dispose();
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al exportar el historial de cambios de velocidad: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };

            panelInferior.Controls.Add(btnExportCsv);
            panelInferior.Controls.Add(btnExportTxt);
            panelInferior.Controls.Add(btnActualizar);
            panelInferior.Controls.Add(btnExportarTxt);

            this.Controls.Add(tabs);
            this.Controls.Add(panelInferior);
        }

        private void CargarDatosInforme()
        {
            // 1. Previsualizamos el informe completo generado por GeneradorInformesMision
            string rutaTemp = Path.GetTempFileName();
            try
            {
                generador.ExportarInformeTexto(rutaTemp, listaPlanes, planificador, distanciaSeguridad, duracionCiclo);
                txtInformeTexto.Text = File.ReadAllText(rutaTemp, Encoding.UTF8);
            }
            finally
            {
                if (File.Exists(rutaTemp))
                {
                    File.Delete(rutaTemp);
                }
            }

            // 2. Tabla de telemetría por vuelo
            gridVuelos.Columns.Clear();
            gridVuelos.Rows.Clear();
            gridVuelos.Columns.Add("Id", "Vuelo");
            gridVuelos.Columns.Add("Compania", "Aerolínea");
            gridVuelos.Columns.Add("Estado", "Estado");
            gridVuelos.Columns.Add("VelNom", "Vel. Nominal (kts)");
            gridVuelos.Columns.Add("VelAct", "Vel. Actual (kts)");
            gridVuelos.Columns.Add("Desvios", "Nº Desvíos");
            gridVuelos.Columns.Add("DistExtra", "Dist. Extra (NM)");
            gridVuelos.Columns.Add("Retraso", "Retraso Est. (min)");

            for (int i = 0; i < listaPlanes.GetIndex(); i++)
            {
                FlightPlan av = listaPlanes.GetFlightPlan(i);
                string estado = av.EnDestino() ? "ATERRIZADO" : (av.EstaEnDesvio() ? "EN DESVÍO" : "EN RUTA");
                gridVuelos.Rows.Add(
                    av.GetId(),
                    av.GetCompany(),
                    estado,
                    Math.Round(av.GetVelocidadNominal(), 1),
                    Math.Round(av.GetVelocidad(), 1),
                    av.GetNumeroDesvios(),
                    Math.Round(av.GetDistanciaExtraDesvio(), 1),
                    Math.Round(av.GetRetrasoAcumuladoMinutos(), 1)
                );
            }

            // 3. Bitácora de decisiones tácticas
            lstBitacora.Items.Clear();
            List<string> decisiones = planificador.GetBitacoraDecisiones();
            if (decisiones.Count == 0)
            {
                lstBitacora.Items.Add("No se han registrado maniobras tácticas todavía.");
            }
            else
            {
                for (int i = 0; i < decisiones.Count; i++)
                {
                    lstBitacora.Items.Add($"[{i + 1:000}] {decisiones[i]}");
                }
            }
        }

        private void BtnExportTxt_Click(object sender, EventArgs e)
        {
            SaveFileDialog dlg = new SaveFileDialog
            {
                Filter = "Informe de texto (*.txt)|*.txt",
                FileName = "Informe_Mision_ATC.txt"
            };
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                generador.ExportarInformeTexto(dlg.FileName, listaPlanes, planificador, distanciaSeguridad, duracionCiclo);
                MessageBox.Show("Informe TXT exportado correctamente.", "Exportación completada", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            dlg.Dispose();
        }

        private void BtnExportCsv_Click(object sender, EventArgs e)
        {
            SaveFileDialog dlg = new SaveFileDialog
            {
                Filter = "Datos CSV (*.csv)|*.csv",
                FileName = "Telemetria_Vuelos_ATC.csv"
            };
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                generador.ExportarMetricasCSV(dlg.FileName, listaPlanes);
                MessageBox.Show("Telemetría CSV exportada correctamente.", "Exportación completada", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            dlg.Dispose();
        }
    }
}