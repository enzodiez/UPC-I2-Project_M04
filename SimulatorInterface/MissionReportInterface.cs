using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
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
        Database db;

        TextBox txtInformeTexto;
        DataGridView gridVuelos;
        ListBox lstBitacora;

        // Inicializa la ventana de informes operacionales, telemetría y exportación conectada a la base de datos (parámetros: listaPlanes, planificador, generador, distanciaSeguridad, duracionCiclo; no devuelve nada)
        public MissionReportInterface(FlightPlanList listaPlanes, PlanificadorTacticoMeteo planificador, GeneradorInformesMision generador, double distanciaSeguridad, double duracionCiclo)
        {
            this.listaPlanes = listaPlanes;
            this.planificador = planificador;
            this.generador = generador;
            this.distanciaSeguridad = distanciaSeguridad;
            this.duracionCiclo = duracionCiclo;
            this.db = new Database("usuarios.db");

            InicializarComponentes();
            CargarDatosInforme();
        }

        // Construye dinámicamente las pestañas de resumen ejecutivo, tabla de telemetría, bitácora táctica y botones de exportación (sin parámetros; no devuelve nada)
        private void InicializarComponentes()
        {
            this.Text = "Telemetría del Sector, Análisis IA e Informes de Misión";
            this.Size = new Size(980, 640);
            this.StartPosition = FormStartPosition.CenterParent;
            this.MinimumSize = new Size(820, 520);

            TabControl tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;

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

            TabPage tabTabla = new TabPage("Telemetría por Aeronave");
            gridVuelos = new DataGridView();
            gridVuelos.Dock = DockStyle.Fill;
            gridVuelos.ReadOnly = true;
            gridVuelos.AllowUserToAddRows = false;
            gridVuelos.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            gridVuelos.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            tabTabla.Controls.Add(gridVuelos);

            TabPage tabBitacora = new TabPage("Bitácora de Decisiones Tácticas");
            lstBitacora = new ListBox();
            lstBitacora.Dock = DockStyle.Fill;
            lstBitacora.Font = new Font("Consolas", 9.5f);
            tabBitacora.Controls.Add(lstBitacora);

            tabs.TabPages.Add(tabResumen);
            tabs.TabPages.Add(tabTabla);
            tabs.TabPages.Add(tabBitacora);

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

            panelInferior.Controls.Add(btnExportCsv);
            panelInferior.Controls.Add(btnExportTxt);
            panelInferior.Controls.Add(btnActualizar);

            this.Controls.Add(tabs);
            this.Controls.Add(panelInferior);
        }

        // Actualiza el informe de texto, la tabla de telemetría con datos de aerolínea y la bitácora de decisiones ATC (sin parámetros; no devuelve nada)
        private void CargarDatosInforme()
        {
            bool bdAbierta = false;
            try
            {
                if (db != null && db.ExisteArchivo())
                {
                    db.Open();
                    bdAbierta = true;
                }
            }
            catch
            {
                bdAbierta = false;
            }

            try
            {
                string rutaTemp = Path.GetTempFileName();
                try
                {
                    generador.ExportarInformeTexto(rutaTemp, listaPlanes, planificador, distanciaSeguridad, duracionCiclo, bdAbierta ? db : null);
                    txtInformeTexto.Text = File.ReadAllText(rutaTemp, Encoding.UTF8);
                }
                finally
                {
                    if (File.Exists(rutaTemp))
                    {
                        File.Delete(rutaTemp);
                    }
                }

                gridVuelos.Columns.Clear();
                gridVuelos.Rows.Clear();
                gridVuelos.Columns.Add("Id", "Vuelo");
                gridVuelos.Columns.Add("Compania", "Aerolínea");
                gridVuelos.Columns.Add("Telefono", "Teléfono");
                gridVuelos.Columns.Add("Email", "Email");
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
                    string telefono = "No registrado";
                    string email = "No registrado";

                    if (bdAbierta)
                    {
                        try
                        {
                            var contacto = db.AirlineTelEmail(av.GetCompany());
                            if (!string.IsNullOrWhiteSpace(contacto.Item1)) telefono = contacto.Item1;
                            if (!string.IsNullOrWhiteSpace(contacto.Item2)) email = contacto.Item2;
                        }
                        catch
                        {
                            telefono = "No disponible";
                            email = "No disponible";
                        }
                    }

                    gridVuelos.Rows.Add(
                        av.GetId(),
                        av.GetCompany(),
                        telefono,
                        email,
                        estado,
                        Math.Round(av.GetVelocidadNominal(), 1),
                        Math.Round(av.GetVelocidad(), 1),
                        av.GetNumeroDesvios(),
                        Math.Round(av.GetDistanciaExtraDesvio(), 1),
                        Math.Round(av.GetRetrasoAcumuladoMinutos(), 1)
                    );
                }
            }
            finally
            {
                if (bdAbierta)
                {
                    db.Close();
                }
            }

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

        // Exporta el informe operacional completo en formato texto incluyendo los datos de contacto de las aerolíneas (parámetros: sender, e; no devuelve nada)
        private void BtnExportTxt_Click(object sender, EventArgs e)
        {
            SaveFileDialog dlg = new SaveFileDialog
            {
                Filter = "Informe de texto (*.txt)|*.txt",
                FileName = "Informe_Mision_ATC.txt"
            };
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                bool bdAbierta = false;
                try
                {
                    if (db != null && db.ExisteArchivo())
                    {
                        db.Open();
                        bdAbierta = true;
                    }
                    generador.ExportarInformeTexto(dlg.FileName, listaPlanes, planificador, distanciaSeguridad, duracionCiclo, bdAbierta ? db : null);
                    MessageBox.Show("Informe TXT exportado correctamente.", "Exportación completada", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al exportar el informe TXT: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    if (bdAbierta) db.Close();
                }
            }
            dlg.Dispose();
        }

        // Exporta las métricas numéricas y datos de contacto de las aerolíneas en formato CSV para Excel (parámetros: sender, e; no devuelve nada)
        private void BtnExportCsv_Click(object sender, EventArgs e)
        {
            SaveFileDialog dlg = new SaveFileDialog
            {
                Filter = "Datos CSV (*.csv)|*.csv",
                FileName = "Telemetria_Vuelos_ATC.csv"
            };
            if (dlg.ShowDialog() == DialogResult.OK)
            {
                bool bdAbierta = false;
                try
                {
                    if (db != null && db.ExisteArchivo())
                    {
                        db.Open();
                        bdAbierta = true;
                    }
                    generador.ExportarMetricasCSV(dlg.FileName, listaPlanes, bdAbierta ? db : null);
                    MessageBox.Show("Telemetría CSV exportada correctamente.", "Exportación completada", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al exportar el CSV: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                finally
                {
                    if (bdAbierta) db.Close();
                }
            }
            dlg.Dispose();
        }
    }
}