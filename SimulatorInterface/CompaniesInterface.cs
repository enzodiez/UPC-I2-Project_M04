using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using FlightLib;

namespace SimulatorInterface
{
    public partial class CompaniesInterface : Form
    {
        private Database db;
        public CompaniesInterface()
        {
            InitializeComponent();
            db = new Database("usuarios.db");
        }

        // Al abrir el formulario mostramos los datos de la base de datos
        private void CompaniesInterface_Load(object sender, EventArgs e)
        {
            RefreshTables();
        }

        // Lee la base de datos y rellena las dos tablas
        private void RefreshTables()
        {
            try
            {
                db.Open();
                dgvCompanies.DataSource = db.GetAllCompanies();
                dgvUsers.DataSource = db.GetAllUsers();
                db.Close();
            }
            catch (Exception ex)
            {
                db.Close();
                MessageBox.Show("Error con la base de datos: " + ex.Message);
            }
        }

        // Devuelve true si el texto contiene comillas (romperían la consulta SQL)
        private bool HasQuotes(string text)
        {
            return text.Contains("'") || text.Contains("\"");
        }

        // Devuelve true si el teléfono solo tiene dígitos, '+' o espacios y es suficientemente largo
        private bool PhoneIsValid(string phone)
        {
            for (int i = 0; i < phone.Length; i++)
            {
                char c = phone[i];
                if (!char.IsDigit(c) && c != '+' && c != ' ')
                {
                    return false;
                }
            }
            return phone.Length >= 6;
        }

        // Al hacer clic en una fila, copiamos sus datos a los cuadros de texto
        private void dgvCompanies_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
            {
                return;
            }
            textBoxName.Text = dgvCompanies.Rows[e.RowIndex].Cells[0].Value.ToString();
            textBoxPhone.Text = dgvCompanies.Rows[e.RowIndex].Cells[1].Value.ToString();
            textBoxEmail.Text = dgvCompanies.Rows[e.RowIndex].Cells[2].Value.ToString();
        }

        //Insertar una nueva compañía
        private void buttonAdd_Click(object sender, EventArgs e)
        {
            string name = textBoxName.Text.Trim();
            string phone = textBoxPhone.Text.Trim();
            string email = textBoxEmail.Text.Trim();

            if (name == "" || phone == "" || email == "")
            {
                MessageBox.Show("Rellena el nombre, el teléfono y el email.");
                return;
            }
            if (HasQuotes(name) || HasQuotes(phone) || HasQuotes(email))
            {
                MessageBox.Show("No se permiten comillas simples (') ni dobles (\").");
                return;
            }
            if (!PhoneIsValid(phone))
            {
                MessageBox.Show("El teléfono solo puede tener números, espacios o '+' (mínimo 6 caracteres).");
                return;
            }
            if (!email.Contains("@") || !email.Contains(".") || email.Contains(" "))
            {
                MessageBox.Show("El email no tiene un formato válido (ejemplo: info@empresa.com).");
                return;
            }

            try
            {
                db.Open();
                bool added = db.InsertCompany(name, phone, email);
                db.Close();

                if (added)
                {
                    MessageBox.Show("Compañía añadida correctamente.");
                    textBoxName.Text = "";
                    textBoxPhone.Text = "";
                    textBoxEmail.Text = "";
                    RefreshTables();
                }
                else
                {
                    MessageBox.Show("Ya existe una compañía con ese nombre.");
                }
            }
            catch (Exception ex)
            {
                db.Close();
                MessageBox.Show("Error con la base de datos: " + ex.Message);
            }
        }

        // Eliminar la compañía cuyo nombre está en textBoxName (o seleccionada en la tabla)
        private void buttonDelete_Click(object sender, EventArgs e)
        {
            string name = textBoxName.Text.Trim();

            if (name == "")
            {
                MessageBox.Show("Selecciona una compañía de la tabla o escribe su nombre.");
                return;
            }
            if (HasQuotes(name))
            {
                MessageBox.Show("No se permiten comillas simples (') ni dobles (\").");
                return;
            }

            DialogResult res = MessageBox.Show("¿Seguro que quieres eliminar la compañía " + name.ToUpper() + "?",
                                               "Confirmar", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (res != DialogResult.Yes)
            {
                return;
            }

            try
            {
                db.Open();
                bool deleted = db.DeleteCompany(name);
                db.Close();

                if (deleted)
                {
                    MessageBox.Show("Compañía eliminada correctamente.");
                    textBoxName.Text = "";
                    textBoxPhone.Text = "";
                    textBoxEmail.Text = "";
                    RefreshTables();
                }
                else
                {
                    MessageBox.Show("No existe ninguna compañía con ese nombre.");
                }
            }
            catch (Exception ex)
            {
                db.Close();
                MessageBox.Show("Error con la base de datos: " + ex.Message);
            }
        }

        private void buttonRefresh_Click(object sender, EventArgs e)
        {
            RefreshTables();
        }

        private void buttonClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
