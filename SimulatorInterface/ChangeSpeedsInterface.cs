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
    public partial class ChangeSpeedsInterface : Form
    {
        FlightPlanList listaPlanes;
        double securityDistance;
        int currentRow = -1;
        bool reiniciar = false;
        Database db;
        List<FlightPlan> flightPlanscambio = new List<FlightPlan>();
        List<FlightPlan> flightPlansoriginal = new List<FlightPlan>();

        // Inicializa el formulario de modificación de velocidades y abre la conexión con la base de datos (parámetros: listaPlanes, securityDistance; no devuelve nada)
        public ChangeSpeedsInterface(FlightPlanList listaPlanes, double securityDistance)
        {
            InitializeComponent();
            this.listaPlanes = listaPlanes;
            this.securityDistance = securityDistance;
            db = new Database("usuarios.db");
            db.Open();
            db.CreateTable2();
            this.FormClosing += ChangeSpeedsInterface_FormClosing;
        }

        // Configura la tabla de velocidades y rellena cada fila con los datos del vuelo y contacto de su aerolínea (parámetros: sender, e; no devuelve nada)
        private void ChangeSpeedsInterface_Load(object sender, EventArgs e)
        {
            SpeedsGrid.ReadOnly = true;
            SpeedsGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;

            SpeedsGrid.ColumnCount = 5;
            SpeedsGrid.RowCount = this.listaPlanes.GetIndex();
            SpeedsGrid.Columns[0].HeaderText = "Flight Plan Airline";
            SpeedsGrid.Columns[1].HeaderText = "Airline Telefone";
            SpeedsGrid.Columns[2].HeaderText = "Airline email";
            SpeedsGrid.Columns[3].HeaderText = "Flight Plan ID";
            SpeedsGrid.Columns[4].HeaderText = "Flight Plan Speed";
            SpeedsGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
            SpeedsGrid.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;

            for (int i = 0; i < listaPlanes.GetIndex(); i++)
            {
                FlightPlan plan = listaPlanes.GetFlightPlan(i);
                (string telefono, string email) = db.AirlineTelEmail(plan.GetCompany());
                SpeedsGrid.Rows[i].HeaderCell.Value = $"Flight Plan {i}";
                SpeedsGrid[0, i].Value = plan.GetCompany();
                SpeedsGrid[1, i].Value = telefono;
                SpeedsGrid[2, i].Value = email;
                SpeedsGrid[3, i].Value = plan.GetId();
                SpeedsGrid[4, i].Value = plan.GetVelocidadNominal();
            }
        }

        // Guarda el índice de la fila seleccionada y actualiza la etiqueta informativa del vuelo a editar (parámetros: sender, e; no devuelve nada)
        private void SpeedsGrid_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                this.currentRow = e.RowIndex;
                label1.Text = $"Set new speed for flight: {SpeedsGrid[0, this.currentRow].Value} {SpeedsGrid[3, this.currentRow].Value}";
            }
        }

        // Valida la nueva velocidad introducida, comprueba ausencia de conflictos futuros y actualiza el plan de vuelo (parámetros: sender, e; no devuelve nada)
        private void button1_Click(object sender, EventArgs e)
        {
            try
            {
                if (this.currentRow == -1)
                {
                    MessageBox.Show("First, select the flight plan whose speed you want to change.");
                }
                else if (Convert.ToDouble(textBox1.Text) <= 0)
                {
                    MessageBox.Show("Please enter a valid positive numeric value for speed.");
                }
                else
                {
                    double nuevaVelocidad = Convert.ToDouble(textBox1.Text);

                    if (!listaPlanes.HayConflictoConNuevaVelocidad(this.currentRow, nuevaVelocidad, securityDistance))
                    {
                        flightPlansoriginal.Add(listaPlanes.GetFlightPlan(this.currentRow).ClonarCompleto());
                        listaPlanes.GetFlightPlan(this.currentRow).SetVelocidadNominal(nuevaVelocidad);
                        SpeedsGrid[4, this.currentRow].Value = nuevaVelocidad;
                        MessageBox.Show("Speed successfully changed!");
                        reiniciar = true;
                        FlightPlan p2 = listaPlanes.GetFlightPlan(this.currentRow).ClonarCompleto();
                        p2.SetVelocidadNominal(nuevaVelocidad);
                        flightPlanscambio.Add(p2);
                    }
                    else
                    {
                        MessageBox.Show("At that speed, the flight plan has conflicts!");
                    }
                }
            }
            catch (FormatException)
            {
                MessageBox.Show("Please enter a valid numeric value for speed.");
            }
        }

        // Cierra la conexión con la base de datos y cierra el formulario (parámetros: sender, e; no devuelve nada)
        private void button2_Click(object sender, EventArgs e)
        {
            if (db != null)
            {
                db.Close();
            }
            Close();
        }

        // Garantiza el cierre de la base de datos si el formulario se cierra desde la ventana (parámetros: sender, e; no devuelve nada)
        private void ChangeSpeedsInterface_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (db != null)
            {
                db.Close();
            }
        }

        // Indica al formulario principal si se modificó alguna velocidad y debe reiniciarse la simulación (sin parámetros; devuelve: bool)
        public bool Instruction()
        {
            return reiniciar;
        }

        // Exporta el registro de cambios de velocidad realizados a un fichero de texto elegido por el usuario (parámetros: sender, e; no devuelve nada)
        private void exportBtn_Click(object sender, EventArgs e)
        {
            SaveFileDialog saveFileDialog = new SaveFileDialog();
            saveFileDialog.Filter = "Text files (*.txt)|*.txt|All files (*.*)|*.*";
            saveFileDialog.Title = "Save Speed Plan Changes";
            saveFileDialog.FileName = "SpeedPlanChanges.txt";
            if (saveFileDialog.ShowDialog() == DialogResult.OK)
            {
                MessageBox.Show("Saving to:\n" + saveFileDialog.FileName);
                try
                {
                    listaPlanes.EscribirCambiosVelocidad(flightPlansoriginal, flightPlanscambio, db);
                    if (File.Exists(saveFileDialog.FileName))
                    {
                        File.Delete(saveFileDialog.FileName);
                    }
                    File.Move("CambiosVelocidad.txt", saveFileDialog.FileName);
                    MessageBox.Show("Speed plan changes exported successfully!");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error exporting speed plan changes: " + ex.Message);
                }
                finally
                {
                    if (File.Exists("CambiosVelocidad.txt"))
                    {
                        try { File.Delete("CambiosVelocidad.txt"); } catch { }
                    }
                }
            }
        }
    }
}