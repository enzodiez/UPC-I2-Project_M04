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

        // Inicializa el formulario de gestión de aerolíneas y usuarios conectados a SQLite (sin parámetros; no devuelve nada)
        public CompaniesInterface()
        {
            InitializeComponent();
            db = new Database("usuarios.db");
        }

        // Carga los datos de aerolíneas y usuarios en las tablas al abrir el formulario (parámetros: sender, e; no devuelve nada)
        private void CompaniesInterface_Load(object sender, EventArgs e)
        {
            RefreshTables();
        }

        // Consulta la base de datos SQLite y actualiza los DataGridView de compañías y usuarios (sin parámetros; no devuelve nada)
        private void RefreshTables()
        {
            try
            {
                db.Open();
                db.CreateTable();
                db.CreateTable2();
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

        // Comprueba si una cadena contiene comillas simples o dobles para evitar errores de sintaxis SQL (parámetros: text; devuelve: bool)
        private bool HasQuotes(string text)
        {
            return text.Contains("'") || text.Contains("\"");
        }

        // Valida que el número de teléfono tenga al menos 6 caracteres compuestos solo por dígitos, '+' o espacios (parámetros: phone; devuelve: bool)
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

        // Rellena los cuadros de texto con los datos de la compañía seleccionada en la tabla (parámetros: sender, e; no devuelve nada)
        private void dgvCompanies_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0)
            {
                return;
            }
            if (dgvCompanies.Rows[e.RowIndex].Cells[0].Value == null)
            {
                return;
            }
            textBoxName.Text = dgvCompanies.Rows[e.RowIndex].Cells[0].Value.ToString();
            textBoxPhone.Text = dgvCompanies.Rows[e.RowIndex].Cells[1].Value?.ToString() ?? "";
            textBoxEmail.Text = dgvCompanies.Rows[e.RowIndex].Cells[2].Value?.ToString() ?? "";
        }

        // Valida los campos introducidos e inserta una nueva aerolínea en la base de datos (parámetros: sender, e; no devuelve nada)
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

        // Solicita confirmación y elimina de la base de datos la aerolínea indicada (parámetros: sender, e; no devuelve nada)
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

        // Recarga las tablas de aerolíneas y usuarios desde la base de datos (parámetros: sender, e; no devuelve nada)
        private void buttonRefresh_Click(object sender, EventArgs e)
        {
            RefreshTables();
        }

        // Cierra el formulario de gestión de compañías y usuarios (parámetros: sender, e; no devuelve nada)
        private void buttonClose_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}