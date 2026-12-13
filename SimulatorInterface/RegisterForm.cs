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
    public partial class RegisterForm : Form
    {
        private Database db;

        // Inicializa el formulario de registro de nuevos usuarios y prepara la conexión SQLite (sin parámetros; no devuelve nada)
        public RegisterForm()
        {
            InitializeComponent();
            db = new Database("usuarios.db");
        }

        // Valida los datos del nuevo usuario, comprueba que las contraseñas coincidan y lo registra en la base de datos (parámetros: sender, e; no devuelve nada)
        private void buttonRegister_Click(object sender, EventArgs e)
        {
            string user = textBoxUser.Text.Trim();
            string pass = textBoxPassword.Text;
            string pass2 = textBoxPassword2.Text;

            if (user == "" || pass == "" || pass2 == "")
            {
                MessageBox.Show("Rellena todos los campos.");
                return;
            }

            if (user.Contains("'") || pass.Contains("'") || user.Contains('"') || pass.Contains('"'))
            {
                MessageBox.Show("No se permiten comillas simples (') ni dobles (\").");
                return;
            }

            if (pass != pass2)
            {
                MessageBox.Show("Las contraseñas no coinciden.");
                return;
            }

            try
            {
                if (!db.ExisteArchivo())
                {
                    MessageBox.Show("Error: No se encuentra el archivo de la base de datos 'usuarios.db'.");
                    return;
                }
                db.Open();
                bool saved = db.Register(user, pass);
                db.Close();

                if (saved)
                {
                    MessageBox.Show("Usuario registrado correctamente.");
                    this.Close();
                }
                else
                {
                    MessageBox.Show("Ese nombre de usuario ya existe.");
                }
            }
            catch (Exception ex)
            {
                db.Close();
                MessageBox.Show("Error con la base de datos: " + ex.Message);
            }
        }

        // Cancela el registro y cierra la ventana modal (parámetros: sender, e; no devuelve nada)
        private void buttonCancel_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}