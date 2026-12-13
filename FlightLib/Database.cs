using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Data;
using System.Data.SQLite;
using System.IO;

namespace FlightLib
{
    public class Database
    {
        private SQLiteConnection cnx;
        private string dataSource;
        private string fileName;

        // Constructor que almacena el nombre del fichero de base de datos SQLite (parámetros: fileName; no devuelve nada)
        public Database(string fileName)
        {
            this.fileName = fileName;
            dataSource = "Data Source=" + fileName + ";Version=3;";
            cnx = null;
        }

        // Comprueba si el fichero físico de la base de datos existe en disco (sin parámetros; devuelve: bool)
        public bool ExisteArchivo()
        {
            return File.Exists(fileName);
        }

        // Abre la conexión con la base de datos SQLite indicada (sin parámetros; no devuelve nada)
        public void Open()
        {
            cnx = new SQLiteConnection(dataSource);
            cnx.Open();
        }

        // Cierra la conexión activa con la base de datos si estaba abierta (sin parámetros; no devuelve nada)
        public void Close()
        {
            if (cnx != null)
            {
                cnx.Close();
                cnx = null;
            }
        }

        // Crea la tabla de usuarios en la base de datos si todavía no existe (sin parámetros; no devuelve nada)
        public void CreateTable()
        {
            string query = "CREATE TABLE IF NOT EXISTS usuarios " +
                           "(username TEXT PRIMARY KEY, password TEXT NOT NULL)";
            using (SQLiteCommand command = new SQLiteCommand(query, cnx))
            {
                command.ExecuteNonQuery();
            }
        }

        // Crea la tabla de compañías aéreas en la base de datos si todavía no existe (sin parámetros; no devuelve nada)
        public void CreateTable2()
        {
            string query = "CREATE TABLE IF NOT EXISTS companies " +
                "(name TEXT PRIMARY KEY, telefone TEXT NOT NULL, email TEXT NOT NULL)";
            using (SQLiteCommand command = new SQLiteCommand(query, cnx))
            {
                command.ExecuteNonQuery();
            }
        }

        // Busca y devuelve el teléfono y email de una aerolínea registrada (parámetros: airline; devuelve: tupla (string, string))
        public (string, string) AirlineTelEmail(string airline)
        {
            if (string.IsNullOrWhiteSpace(airline) || cnx == null)
            {
                return (null, null);
            }

            string query = $"SELECT telefone, email FROM companies WHERE name ='{airline.Trim().ToUpper()}'";

            using (SQLiteCommand command = new SQLiteCommand(query, cnx))
            {
                using (SQLiteDataReader reader = command.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        string telefone = reader["telefone"].ToString();
                        string email = reader["email"].ToString();
                        return (telefone, email);
                    }
                }
            }
            return (null, null);
        }

        // Inserta una nueva compañía aérea en la base de datos si no existe previamente (parámetros: name, telefone, email; devuelve: bool)
        public bool InsertCompany(string name, string telefone, string email)
        {
            string query = $"INSERT OR IGNORE INTO companies (name, telefone, email) VALUES ('{name.ToUpper()}','{telefone}','{email}')";

            using (SQLiteCommand command = new SQLiteCommand(query, cnx))
            {
                int filasAfectadas = command.ExecuteNonQuery();
                return filasAfectadas > 0;
            }
        }

        // Elimina una compañía aérea de la base de datos por su nombre (parámetros: name; devuelve: bool)
        public bool DeleteCompany(string name)
        {
            string query = $"DELETE FROM companies WHERE UPPER(name) = '{name.ToUpper()}'";

            using (SQLiteCommand command = new SQLiteCommand(query, cnx))
            {
                int filasAfectadas = command.ExecuteNonQuery();
                return filasAfectadas > 0;
            }
        }

        // Obtiene todas las compañías registradas ordenadas alfabéticamente (sin parámetros; devuelve: DataTable)
        public DataTable GetAllCompanies()
        {
            DataTable dt = new DataTable();
            string query = "SELECT name AS Name, telefone AS Telephone, email AS Email " +
                           "FROM companies ORDER BY name";
            using (SQLiteDataAdapter adp = new SQLiteDataAdapter(query, cnx))
            {
                adp.Fill(dt);
            }
            return dt;
        }

        // Obtiene los nombres de todos los usuarios registrados sin exponer contraseñas (sin parámetros; devuelve: DataTable)
        public DataTable GetAllUsers()
        {
            DataTable dt = new DataTable();
            string query = "SELECT username AS Username FROM usuarios ORDER BY username";
            using (SQLiteDataAdapter adp = new SQLiteDataAdapter(query, cnx))
            {
                adp.Fill(dt);
            }
            return dt;
        }

        // Comprueba si un nombre de usuario ya está registrado en la tabla usuarios (parámetros: username; devuelve: bool)
        public bool UserExists(string username)
        {
            DataTable dt = new DataTable();
            string query = "SELECT * FROM usuarios WHERE username='" + username + "'";
            using (SQLiteDataAdapter adp = new SQLiteDataAdapter(query, cnx))
            {
                int rows = adp.Fill(dt);
                return rows > 0;
            }
        }

        // Registra un nuevo usuario en la base de datos si el nombre no está ocupado (parámetros: username, password; devuelve: bool)
        public bool Register(string username, string password)
        {
            if (UserExists(username))
            {
                return false;
            }
            string query = "INSERT INTO usuarios VALUES ('" + username + "','" + password + "')";
            using (SQLiteCommand command = new SQLiteCommand(query, cnx))
            {
                int rows = command.ExecuteNonQuery();
                return rows == 1;
            }
        }

        // Verifica si las credenciales de usuario y contraseña coinciden en la base de datos (parámetros: username, password; devuelve: bool)
        public bool Login(string username, string password)
        {
            DataTable dt = new DataTable();
            string query = "SELECT * FROM usuarios WHERE username='" + username +
                           "' AND password='" + password + "'";
            using (SQLiteDataAdapter adp = new SQLiteDataAdapter(query, cnx))
            {
                int rows = adp.Fill(dt);
                return rows == 1;
            }
        }
    }
}