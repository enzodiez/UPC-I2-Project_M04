using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SimulatorInterface
{
    internal static class Program
    {
        // Punto de entrada principal de la aplicación: ejecuta el login y abre el simulador si la autenticación es válida (sin parámetros; no devuelve nada)
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            LoginForm login = new LoginForm();
            Application.Run(login);

            if (login.IsLoginCorrect())
            {
                Application.Run(new MainInterface());
            }
        }
    }
}