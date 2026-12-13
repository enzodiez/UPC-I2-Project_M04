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
    public partial class LoginForm : Form
    {
        private Database db;
        private bool loginCorrect;

        // Inicializa el formulario de inicio de sesión y verifica o crea la estructura de la base de datos SQLite (sin parámetros; no devuelve nada)
        public LoginForm()
        {
            InitializeComponent();
            db = new Database("usuarios.db");
            loginCorrect = false;

            try
            {
                if (!db.ExisteArchivo())
                {
                    MessageBox.Show("Aviso: No se encontró el archivo de base de datos 'usuarios.db'. Se creará uno nuevo.");
                }
                db.Open();
                db.CreateTable();
                db.CreateTable2();
                db.Close();
            }
            catch (Exception ex)
            {
                db.Close();
                MessageBox.Show("No se pudo abrir la base de datos: " + ex.Message);
            }
        }

        // Indica a Program.cs si la autenticación del usuario finalizó con éxito (sin parámetros; devuelve: bool)
        public bool IsLoginCorrect()
        {
            return loginCorrect;
        }

        // Valida las credenciales introducidas contra SQLite y autoriza el acceso al simulador (parámetros: sender, e; no devuelve nada)
        private void buttonLogin_Click(object sender, EventArgs e)
        {
            string user = textBoxUser.Text.Trim();
            string pass = textBoxPassword.Text;

            if (user == "" || pass == "")
            {
                MessageBox.Show("Escribe usuario y contraseña.");
                return;
            }

            if (user.Contains("'") || pass.Contains("'") || user.Contains('"') || pass.Contains('"'))
            {
                MessageBox.Show("No se permiten comillas simples (') ni dobles (\").");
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
                bool correct = db.Login(user, pass);
                db.Close();

                if (correct)
                {
                    loginCorrect = true;
                    this.Close();
                }
                else
                {
                    MessageBox.Show("Usuario o contraseña incorrectos.");
                    textBoxPassword.Text = "";
                }
            }
            catch (Exception ex)
            {
                db.Close();
                MessageBox.Show("Error con la base de datos: " + ex.Message);
            }
        }

        // Abre el formulario modal de registro de nuevos usuarios (parámetros: sender, e; no devuelve nada)
        private void buttonRegister_Click(object sender, EventArgs e)
        {
            RegisterForm form = new RegisterForm();
            form.ShowDialog();
        }

        // Inicializa la instancia de acceso a base de datos al cargar el formulario sin dejar conexiones abiertas (parámetros: sender, e; no devuelve nada)
        private void LoginForm_Load(object sender, EventArgs e)
        {
            db = new Database("usuarios.db");
        }

        // Permite acceder directamente al simulador principal omitiendo el inicio de sesión (parámetros: sender, e; no devuelve nada)
        private void saltarBtn_Click(object sender, EventArgs e)
        {
            this.Hide();
            MainInterface mainForm = new MainInterface();
            mainForm.ShowDialog();
            this.Close();
        }
    }
}