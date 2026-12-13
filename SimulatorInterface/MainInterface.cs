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
using System.Xml;
using FlightLib;

namespace SimulatorInterface
{
    public partial class MainInterface : Form
    {
        FlightPlanList listaPlanes = new FlightPlanList();
        double securityDistance;
        double cycleDuration;
        List<PictureBox> aircraftsPics = new List<PictureBox>();
        Image planeImage;

        const double VirtualWidth = 1500;
        const double VirtualHeight = 1000;
        string ultimoAvisoConflicto = "";
        string ultimoAvisoMeteo = "";
        PlanificadorTacticoMeteo planificadorMeteo = new PlanificadorTacticoMeteo();
        GeneradorInformesMision generadorInformes = new GeneradorInformesMision();
        FlightPlan avionResaltado = null;
        Bitmap capaEstelas = null;
        int[] indicesUltimoPuntoPintado = new int[0];
        double clicDerechoWorldX;
        double clicDerechoWorldY;
        private int avionhover = -1;

        // Inicializa la interfaz principal del radar y carga el recurso gráfico de aeronave (sin parámetros; no devuelve nada)
        public MainInterface()
        {
            InitializeComponent();
            if (File.Exists("plane.png"))
            {
                planeImage = Image.FromFile("plane.png");
            }
            else
            {
                Bitmap fallback = new Bitmap(24, 24);
                using (Graphics g = Graphics.FromImage(fallback))
                {
                    g.Clear(Color.Transparent);
                    g.FillPolygon(Brushes.Cyan, new Point[] { new Point(12, 2), new Point(22, 22), new Point(12, 17), new Point(2, 22) });
                }
                planeImage = fallback;
            }
        }

        // Maximiza la ventana principal, deshabilita los controles hasta iniciar simulación y suscribe eventos de dibujo (parámetros: sender, e; no devuelve nada)
        private void MainInterface_Load(object sender, EventArgs e)
        {
            this.WindowState = FormWindowState.Maximized;
            HabilitarBotonesSimulacion(false);

            panel1.Paint += panel1_Paint;
            panel1.Resize += panel1_Resize;
        }

        // Convierte coordenadas lógicas del espacio aéreo virtual en píxeles de pantalla del panel radar (parámetros: worldX, worldY; devuelve: Point)
        private Point WorldToScreen(double worldX, double worldY)
        {
            if (panel1.Width == 0 || panel1.Height == 0) return new Point(0, 0);

            int screenX = Convert.ToInt32((worldX / VirtualWidth) * panel1.Width);
            int screenY = Convert.ToInt32((worldY / VirtualHeight) * panel1.Height);
            return new Point(screenX, screenY);
        }

        // Convierte píxeles de pantalla del panel radar en coordenadas lógicas del espacio aéreo virtual (parámetros: screenX, screenY; devuelve: PointF)
        private PointF ScreenToWorld(int screenX, int screenY)
        {
            if (panel1.Width == 0 || panel1.Height == 0) return new PointF(0, 0);
            float worldX = (float)((screenX / (double)panel1.Width) * VirtualWidth);
            float worldY = (float)((screenY / (double)panel1.Height) * VirtualHeight);
            return new PointF(worldX, worldY);
        }

        // Escala una distancia lógica horizontal a píxeles según el ancho actual del panel (parámetros: distance; devuelve: float)
        private float ScaleDistanceX(double distance)
        {
            if (panel1.Width == 0) return (float)distance;
            return (float)((distance / VirtualWidth) * panel1.Width);
        }

        // Escala una distancia lógica vertical a píxeles según el alto actual del panel (parámetros: distance; devuelve: float)
        private float ScaleDistanceY(double distance)
        {
            if (panel1.Height == 0) return (float)distance;
            return (float)((distance / VirtualHeight) * panel1.Height);
        }

        // =======================================================
        // OPCIONES DEL MENÚ SUPERIOR (CARGA DE DATOS)
        // =======================================================

        // Abre el diálogo de carga de vuelos o simulaciones guardadas y actualiza los iconos del radar (parámetros: sender, e; no devuelve nada)
        private void addANewFlightPlanToolStripMenuItem_Click(object sender, EventArgs e)
        {
            bool estabaAutomatico = relojAuto.Enabled;
            relojAuto.Stop();

            int vuelosAntes = listaPlanes.GetIndex();

            NewFlightPlanInterface form = new NewFlightPlanInterface(listaPlanes);
            form.ShowDialog();

            if (form.EsSimulacionCargada())
            {
                securityDistance = form.DameDistanciaCargada();
                cycleDuration = form.DameCicloCargado();

                for (int i = 0; i < aircraftsPics.Count; i++)
                {
                    panel1.Controls.Remove(aircraftsPics[i]);
                    aircraftsPics[i].Dispose();
                }

                aircraftsPics.Clear();

                for (int i = 0; i < listaPlanes.GetIndex(); i++)
                {
                    CrearIconoAvion(i, listaPlanes.GetFlightPlan(i));
                }

                automoverBtn.Text = "Automatic simulation";
                HabilitarBotonesSimulacion(true);
                ActualizarPosicionAviones();
            }
            else
            {
                int vuelosDespues = listaPlanes.GetIndex();

                if (vuelosDespues > vuelosAntes)
                {
                    for (int i = vuelosAntes; i < vuelosDespues; i++)
                    {
                        CrearIconoAvion(i, listaPlanes.GetFlightPlan(i));
                    }
                    panel1.Invalidate();
                    VerificarConflictosFuturos();
                }

                if (estabaAutomatico && listaPlanes.HayVuelosEnCurso())
                {
                    relojAuto.Start();
                }
            }

            avionResaltado = null;
            RegenerarCapaEstelasCompleta();
        }

        // Abre el formulario para configurar la distancia mínima de separación y la duración de ciclo (parámetros: sender, e; no devuelve nada)
        private void addSecurityDistanceAndCycleDurationToolStripMenuItem_Click(object sender, EventArgs e)
        {
            SecurityCiclesInterface form = new SecurityCiclesInterface();
            form.ShowDialog();

            if (form.DameSecurityDistance() != 0 && form.DameCycleDuration() != 0)
            {
                securityDistance = form.DameSecurityDistance();
                cycleDuration = form.DameCycleDuration();
                listaPlanes.RestaurarVelocidadesOriginales();
                panel1.Invalidate();
                MessageBox.Show("Security distance and cycle duration have been set.");
                VerificarConflictosFuturos();
            }
        }

        // Valida los parámetros de simulación, predice conflictos iniciales y habilita los controles de vuelo (parámetros: sender, e; no devuelve nada)
        private void startSimulationToolStripMenuItem_Click(object sender, EventArgs e)
        {
            if (listaPlanes.GetIndex() == 0)
            {
                MessageBox.Show("No flight plans have been added.");
            }
            else if (securityDistance == 0 || cycleDuration == 0)
            {
                MessageBox.Show("Security distance and cycle duration have not been set.");
            }
            else
            {
                string mensaje = listaPlanes.PredecirConflictos(securityDistance);

                DialogResult res = MessageBox.Show(mensaje + "\n¿Desea resolver los conflictos automáticamente?", "Predicción de conflictos", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (res == DialogResult.Yes)
                {
                    if (listaPlanes.ResolverConflicto(securityDistance, true))
                    {
                        panel1.Invalidate();
                        MessageBox.Show("Conflictos resueltos ajustando las velocidades de las aeronaves.");
                    }
                    else
                    {
                        MessageBox.Show("No ha sido posible resolver todos los conflictos únicamente modificando velocidades.");
                    }
                }

                HabilitarBotonesSimulacion(true);

                AlarmaConflictos();
                panel1.Invalidate();
            }
        }

        // Carga tres vuelos de prueba predefinidos en el mapa radar evitando duplicados (parámetros: sender, e; no devuelve nada)
        private void testerToolStripMenuItem_Click_1(object sender, EventArgs e)
        {
            if (!listaPlanes.ExisteVuelo("TEST1", "AIRLINE1"))
                AgregarVueloAlMapa(new FlightPlan("TEST1", "AIRLINE1", 100, 100, 900, 900, 100));
            if (!listaPlanes.ExisteVuelo("TEST2", "AIRLINE2"))
                AgregarVueloAlMapa(new FlightPlan("TEST2", "AIRLINE2", 100, 900, 900, 100, 100));
            if (!listaPlanes.ExisteVuelo("TEST3", "AIRLINE3"))
                AgregarVueloAlMapa(new FlightPlan("TEST3", "AIRLINE3", 700, 900, 700, 100, 100));

            avionResaltado = null;
            RegenerarCapaEstelasCompleta();
            panel1.Invalidate();
            VerificarConflictosFuturos();
        }

        // =======================================================
        // GESTIÓN Y CREACIÓN DE AVIONES
        // =======================================================

        // Crea el control visual PictureBox rotado según el rumbo inicial de un plan de vuelo y suscribe sus eventos de ratón (parámetros: i, plan; no devuelve nada)
        private void CrearIconoAvion(int i, FlightPlan plan)
        {
            double dx = plan.GetDestino().GetX() - plan.GetOrigen().GetX();
            double dy = plan.GetDestino().GetY() - plan.GetOrigen().GetY();
            float angulo = (float)(Math.Atan2(dy, dx) * (180.0 / Math.PI)) + 90;

            int tamIcono = CalcularTamanoIconoAvion();
            int mitad = tamIcono / 2;

            aircraftsPics.Add(new PictureBox());
            aircraftsPics[i].Image = RotateImage(planeImage, angulo);
            aircraftsPics[i].Size = new Size(tamIcono, tamIcono);
            aircraftsPics[i].SizeMode = PictureBoxSizeMode.StretchImage;
            aircraftsPics[i].BackColor = Color.Transparent;

            Point screenPos = WorldToScreen(plan.GetCurrentPosition().GetX(), plan.GetCurrentPosition().GetY());
            aircraftsPics[i].Location = new Point(screenPos.X - mitad, screenPos.Y - mitad);

            panel1.Controls.Add(aircraftsPics[i]);
            aircraftsPics[i].BringToFront();
            aircraftsPics[i].Click += aircraftsPics_Click;
            aircraftsPics[i].MouseHover += aircraftsPics_MouseHover;
            aircraftsPics[i].MouseLeave += aircraftsPics_MouseLeave;
        }

        // Actualiza posición, orientación y visibilidad de todos los iconos de aeronave y dispara alarmas si procede (sin parámetros; no devuelve nada)
        private void ActualizarPosicionAviones()
        {
            int tamIcono = CalcularTamanoIconoAvion();
            int mitad = tamIcono / 2;
            bool ocultarAterrizados = (chkOcultarAterrizados != null && chkOcultarAterrizados.Checked);

            for (int i = 0; i < listaPlanes.GetIndex(); i++)
            {
                FlightPlan plan = listaPlanes.GetFlightPlan(i);
                bool visible = !(ocultarAterrizados && plan.EnDestino());
                aircraftsPics[i].Visible = visible;
                if (!visible) continue;

                Point screenPos = WorldToScreen(plan.GetCurrentPosition().GetX(), plan.GetCurrentPosition().GetY());
                aircraftsPics[i].Size = new Size(tamIcono, tamIcono);
                aircraftsPics[i].Location = new Point(screenPos.X - mitad, screenPos.Y - mitad);

                List<Position> polilinea = plan.ObtenerPolilineaFutura();
                Position siguienteObjetivo = (polilinea.Count > 0) ? polilinea[0] : plan.GetDestino();
                double dx = siguienteObjetivo.GetX() - plan.GetCurrentPosition().GetX();
                double dy = siguienteObjetivo.GetY() - plan.GetCurrentPosition().GetY();
                if (Math.Abs(dx) > 1e-3 || Math.Abs(dy) > 1e-3)
                {
                    float angulo = (float)(Math.Atan2(dy, dx) * (180.0 / Math.PI)) + 90;
                    Image antigua = aircraftsPics[i].Image;
                    aircraftsPics[i].Image = RotateImage(planeImage, angulo);
                    if (antigua != null)
                    {
                        antigua.Dispose();
                    }
                }
            }
            panel1.Refresh();
            AlarmaConflictos();
            AlarmaMeteorologica();
            undoBtn.Enabled = listaPlanes.PuedeDeshacer();
        }

        // Genera un nuevo Bitmap con la imagen del avión rotada alrededor de su centro el ángulo indicado en grados (parámetros: img, angle; devuelve: Image)
        private Image RotateImage(Image img, float angle)
        {
            Bitmap bmp = new Bitmap(img.Width, img.Height);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.TranslateTransform(img.Width / 2f, img.Height / 2f);
                g.RotateTransform(angle);
                g.TranslateTransform(-img.Width / 2f, -img.Height / 2f);
                g.DrawImage(img, new Point(0, 0));
            }
            return bmp;
        }

        // =======================================================
        // DIBUJO EN EL PANEL (PAINT)
        // =======================================================

        // Renderiza cuadrícula, fenómenos meteorológicos, estelas, rutas planificadas, desvíos y círculos de seguridad en el panel radar (parámetros: sender, e; no devuelve nada)
        private void panel1_Paint(object sender, PaintEventArgs e)
        {
            e.Graphics.Clear(panel1.BackColor);
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

            using (Pen penRutaOriginalTenue = new Pen(Color.FromArgb(75, Color.Gray), 1) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dot })
            using (Font fontLabel = new Font("Consolas", 8, FontStyle.Bold))
            using (Brush brushText = new SolidBrush(Color.Lime))
            using (Brush brushDesvio = new SolidBrush(Color.Cyan))
            using (Pen penGrid = new Pen(Color.FromArgb(150, Color.Green), 1) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dot })
            {
                for (double x = 100; x < VirtualWidth; x += 100)
                {
                    Point p1 = WorldToScreen(x, 0);
                    Point p2 = WorldToScreen(x, VirtualHeight);
                    graphics.DrawLine(penGrid, p1, p2);
                }

                for (double y = 100; y < VirtualHeight; y += 100)
                {
                    Point p1 = WorldToScreen(0, y);
                    Point p2 = WorldToScreen(VirtualWidth, y);
                    graphics.DrawLine(penGrid, p1, p2);
                }

                List<FenomenoMeteo> fenomenos = listaPlanes.GetGestorMeteorologico().GetFenomenosActivos();
                for (int m = 0; m < fenomenos.Count; m++)
                {
                    FenomenoMeteo f = fenomenos[m];
                    if (f.EstaFinalizado()) continue;

                    Point centroPx = WorldToScreen(f.GetPosicion().GetX(), f.GetPosicion().GetY());
                    float rx = ScaleDistanceX(f.GetRadioActual());
                    float ry = ScaleDistanceY(f.GetRadioActual());

                    Color colorBase = Color.DarkOrange;
                    if (f.GetTipo() == "TORNADO") colorBase = Color.Magenta;
                    else if (f.GetTipo() == "NIEBLA") colorBase = Color.LightSkyBlue;

                    int alfaRelleno = (int)(35 + 65 * f.GetIntensidad());
                    using (Brush brushMeteo = new SolidBrush(Color.FromArgb(alfaRelleno, colorBase)))
                    using (Pen penBordeMeteo = new Pen(Color.FromArgb(210, colorBase), 2))
                    using (Pen penVectorViento = new Pen(Color.White, 1.5f))
                    {
                        if (f.GetFase() == "FORMACION" || f.GetFase() == "DISIPACION")
                        {
                            penBordeMeteo.DashStyle = System.Drawing.Drawing2D.DashStyle.Dash;
                        }

                        graphics.FillEllipse(brushMeteo, centroPx.X - rx, centroPx.Y - ry, rx * 2, ry * 2);
                        graphics.DrawEllipse(penBordeMeteo, centroPx.X - rx, centroPx.Y - ry, rx * 2, ry * 2);

                        Point puntaViento = WorldToScreen(f.GetPosicion().GetX() + f.GetVx() * 6.0, f.GetPosicion().GetY() + f.GetVy() * 6.0);
                        graphics.DrawLine(penVectorViento, centroPx, puntaViento);

                        string tagMeteo = $"{f.GetId()} [{f.GetFase()}]";
                        graphics.DrawString(tagMeteo, fontLabel, Brushes.White, centroPx.X - rx * 0.6f, centroPx.Y - ry - 14);
                    }
                }

                AsegurarCapaEstelas();
                if (capaEstelas != null)
                {
                    graphics.DrawImageUnscaled(capaEstelas, 0, 0);
                }

                float radioPx = ScaleDistanceX(securityDistance / 2.0);
                float radioPy = ScaleDistanceY(securityDistance / 2.0);
                bool ocultarAterrizados = (chkOcultarAterrizados != null && chkOcultarAterrizados.Checked);
                int offsetEtiqueta = (CalcularTamanoIconoAvion() / 2) + 4;

                for (int i = 0; i < listaPlanes.GetIndex(); i++)
                {
                    FlightPlan plan = listaPlanes.GetFlightPlan(i);
                    bool enDestino = plan.EnDestino();

                    if (ocultarAterrizados && enDestino)
                    {
                        continue;
                    }

                    Point origen = WorldToScreen(plan.GetOrigen().GetX(), plan.GetOrigen().GetY());
                    Point current = WorldToScreen(plan.GetCurrentPosition().GetX(), plan.GetCurrentPosition().GetY());
                    Point destino = WorldToScreen(plan.GetDestino().GetX(), plan.GetDestino().GetY());

                    bool esSeleccionado = (avionResaltado != null && plan == avionResaltado);

                    if (esSeleccionado)
                    {
                        using (Pen penEstelaResaltada = new Pen(Color.Gold, 3.5f))
                        {
                            List<Position> estela = plan.GetHistorialRecorrido();
                            if (estela != null && estela.Count >= 2)
                            {
                                for (int h = 0; h < estela.Count - 1; h++)
                                {
                                    Point pA = WorldToScreen(estela[h].GetX(), estela[h].GetY());
                                    Point pB = WorldToScreen(estela[h + 1].GetX(), estela[h + 1].GetY());
                                    graphics.DrawLine(penEstelaResaltada, pA, pB);
                                }
                            }
                            else
                            {
                                graphics.DrawLine(penEstelaResaltada, origen, current);
                            }
                        }
                    }

                    if (!enDestino)
                    {
                        using (Pen penRutaFuturaActual = esSeleccionado
                            ? new Pen(Color.Gold, 3.0f) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash }
                            : new Pen(Color.Green, 2) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash })
                        using (Pen penDesvioActual = esSeleccionado
                            ? new Pen(Color.Gold, 3.0f) { DashStyle = System.Drawing.Drawing2D.DashStyle.DashDot }
                            : new Pen(Color.Cyan, 2) { DashStyle = System.Drawing.Drawing2D.DashStyle.DashDot })
                        {
                            if (plan.EstaEnDesvio())
                            {
                                graphics.DrawLine(penRutaOriginalTenue, current, destino);

                                List<Position> puntosPolilinea = plan.ObtenerPolilineaFutura();
                                Point cursorPx = current;
                                for (int w = 0; w < puntosPolilinea.Count; w++)
                                {
                                    Point sigPx = WorldToScreen(puntosPolilinea[w].GetX(), puntosPolilinea[w].GetY());
                                    graphics.DrawLine(penDesvioActual, cursorPx, sigPx);

                                    if (w < puntosPolilinea.Count - 1)
                                    {
                                        Point[] rombo = new Point[] {
                                            new Point(sigPx.X, sigPx.Y - 5),
                                            new Point(sigPx.X + 5, sigPx.Y),
                                            new Point(sigPx.X, sigPx.Y + 5),
                                            new Point(sigPx.X - 5, sigPx.Y)
                                        };
                                        graphics.FillPolygon(Brushes.Yellow, rombo);
                                    }
                                    cursorPx = sigPx;
                                }
                            }
                            else
                            {
                                graphics.DrawLine(penRutaFuturaActual, current, destino);
                            }
                        }
                    }

                    string marcaDesvio = (!enDestino && plan.EstaEnDesvio()) ? " [DESVÍO]" : "";
                    string info = $"{plan.GetCompany()} {plan.GetId()} ({Math.Round(plan.GetVelocidad(), 0)} kts){marcaDesvio}";
                    Brush brushEtiqueta = esSeleccionado
                        ? Brushes.Gold
                        : ((!enDestino && plan.EstaEnDesvio()) ? brushDesvio : brushText);
                    graphics.DrawString(info, fontLabel, brushEtiqueta, current.X + offsetEtiqueta, current.Y - 6);

                    if (!enDestino)
                    {
                        graphics.DrawEllipse(Pens.Red, current.X - radioPx, current.Y - radioPy, radioPx * 2, radioPy * 2);
                    }
                }

                if (avionhover >= 0 && avionhover < listaPlanes.GetIndex())
                {
                    FlightPlan planHover = listaPlanes.GetFlightPlan(avionhover);
                    Point origenhover = WorldToScreen(planHover.GetOrigen().GetX(), planHover.GetOrigen().GetY());
                    Point currenthover = WorldToScreen(planHover.GetCurrentPosition().GetX(), planHover.GetCurrentPosition().GetY());
                    Point destinohover = WorldToScreen(planHover.GetDestino().GetX(), planHover.GetDestino().GetY());
                    using (Pen penBlanca = new Pen(Color.White, 3.5f))
                    {
                        graphics.DrawLine(penBlanca, origenhover, currenthover);
                        graphics.DrawLine(penBlanca, currenthover, destinohover);
                    }
                }
            }
        }

        // Recalcula las estelas y reposiciona los iconos al cambiar el tamaño de la ventana (parámetros: sender, e; no devuelve nada)
        private void panel1_Resize(object sender, EventArgs e)
        {
            if (listaPlanes != null && listaPlanes.GetIndex() > 0)
            {
                RegenerarCapaEstelasCompleta();
                ActualizarPosicionAviones();
            }
        }

        // =======================================================
        // BOTONES DE CONTROL DE SIMULACIÓN Y EVENTOS
        // =======================================================

        // Ejecuta manualmente un único ciclo completo de simulación (parámetros: sender, e; no devuelve nada)
        private void moverBtn_Click(object sender, EventArgs e)
        {
            EjecutarPasoSimulacionCompleto();
        }

        // Inicia o detiene el temporizador de avance automático continuo de la simulación (parámetros: sender, e; no devuelve nada)
        private void automoverBtn_Click(object sender, EventArgs e)
        {
            if (!listaPlanes.HayVuelosEnCurso())
            {
                relojAuto.Stop();
                MessageBox.Show("Todos los vuelos han finalizado!");
            }
            else if (automoverBtn.Text == "Automatic simulation")
            {
                if (chkAutoTactico.Checked && listaPlanes.CompruebaConflicto(securityDistance * 1.08))
                {
                    listaPlanes.ResolverConflicto(securityDistance * 1.08);
                    ActualizarPosicionAviones();
                }
                relojAuto.Start();
                automoverBtn.Text = "Stop";
            }
            else if (automoverBtn.Text == "Stop")
            {
                relojAuto.Stop();
                automoverBtn.Text = "Automatic simulation";
            }
        }

        // Ejecuta un paso de simulación en cada tick del temporizador automático y lo detiene al aterrizar todos los vuelos (parámetros: sender, e; no devuelve nada)
        private void relojAuto_Tick(object sender, EventArgs e)
        {
            EjecutarPasoSimulacionCompleto();

            if (!listaPlanes.HayVuelosEnCurso())
            {
                relojAuto.Stop();
                automoverBtn.Text = "Automatic simulation";
                MessageBox.Show("Todos los vuelos han finalizado!");
            }
        }

        // Abre la tabla modal con la telemetría completa de todos los planes de vuelo (parámetros: sender, e; no devuelve nada)
        private void infoBtn_Click(object sender, EventArgs e)
        {
            FlightInformationInterface fii = new FlightInformationInterface(this.listaPlanes);
            fii.ShowDialog();
        }

        // Evalúa conflictos futuros y ofrece resolverlos automáticamente mediante ajuste de velocidades (parámetros: sender, e; no devuelve nada)
        private void conflictsBtn_Click(object sender, EventArgs e)
        {
            bool estabaAutomatico = relojAuto.Enabled;
            relojAuto.Stop();

            string mensaje = listaPlanes.PredecirConflictos(securityDistance);
            if (mensaje == "No se han detectado conflictos futuros.")
            {
                MessageBox.Show(mensaje, "Predicción de conflictos");
            }
            else
            {
                DialogResult res = MessageBox.Show(mensaje + "\n¿Desea resolver los conflictos automáticamente?", "Predicción de conflictos", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (res == DialogResult.Yes)
                {
                    if (listaPlanes.ResolverConflicto(securityDistance, true))
                    {
                        ActualizarPosicionAviones();
                        MessageBox.Show("Conflictos resueltos ajustando las velocidades de las aeronaves.");
                    }
                    else
                    {
                        MessageBox.Show("No ha sido posible resolver todos los conflictos únicamente modificando velocidades.");
                    }
                }
            }

            if (estabaAutomatico && listaPlanes.HayVuelosEnCurso())
            {
                relojAuto.Start();
            }
        }

        // Abre el editor de velocidades nominales y reinicia la simulación si se aplicó algún cambio (parámetros: sender, e; no devuelve nada)
        private void changeSpeedBtn_Click(object sender, EventArgs e)
        {
            ChangeSpeedsInterface csi = new ChangeSpeedsInterface(this.listaPlanes, this.securityDistance);
            csi.ShowDialog();
            if (csi.Instruction())
            {
                ReiniciarSimulacion();
            }
        }

        // Resalta en dorado la ruta del avión clicado y abre su ficha individual de telemetría (parámetros: sender, e; no devuelve nada)
        private void aircraftsPics_Click(object sender, EventArgs e)
        {
            PictureBox picClicado = (PictureBox)sender;
            int indice = aircraftsPics.IndexOf(picClicado);
            FlightPlan seleccionado = listaPlanes.GetFlightPlan(indice);

            avionResaltado = seleccionado;
            panel1.Invalidate();

            ClickedData fpView = new ClickedData(seleccionado);
            fpView.ShowDialog();
            panel1.Invalidate();
        }

        // Comprueba si dos aeronaves han vulnerado la distancia mínima de separación y lanza una alerta sonora/visual (sin parámetros; no devuelve nada)
        private void AlarmaConflictos()
        {
            string mensaje = listaPlanes.ComprobarConflictos(securityDistance);

            if (mensaje != "" && mensaje != ultimoAvisoConflicto)
            {
                ultimoAvisoConflicto = mensaje;
                bool estabaAutomatico = relojAuto.Enabled;
                relojAuto.Stop();

                MessageBox.Show(mensaje, "Alarm", MessageBoxButtons.OK, MessageBoxIcon.Warning);

                if (estabaAutomatico && listaPlanes.HayVuelosEnCurso())
                {
                    relojAuto.Start();
                }
            }
            else if (mensaje == "")
            {
                ultimoAvisoConflicto = "";
            }
        }

        // Comprueba si alguna aeronave activa ha penetrado en el núcleo de una tormenta o tornado y dispara alerta crítica (sin parámetros; no devuelve nada)
        private void AlarmaMeteorologica()
        {
            List<FenomenoMeteo> fenomenos = listaPlanes.GetGestorMeteorologico().GetFenomenosActivos();
            for (int i = 0; i < listaPlanes.GetIndex(); i++)
            {
                FlightPlan avion = listaPlanes.GetFlightPlan(i);
                if (avion.EnDestino()) continue;

                for (int m = 0; m < fenomenos.Count; m++)
                {
                    FenomenoMeteo f = fenomenos[m];
                    if (f.EstaFinalizado() || !f.EsZonaProhibida()) continue;

                    double dist = avion.GetCurrentPosition().Distancia(f.GetPosicion());
                    if (dist <= f.GetRadioActual())
                    {
                        string claveAlerta = avion.GetId() + "_" + f.GetId();
                        if (ultimoAvisoMeteo != claveAlerta)
                        {
                            ultimoAvisoMeteo = claveAlerta;
                            bool estabaAutomatico = relojAuto.Enabled;
                            relojAuto.Stop();

                            System.Media.SystemSounds.Hand.Play();
                            MessageBox.Show(
                                $"¡ALERTA METEOROLÓGICA SEVERA!\nLa aeronave {avion.GetCompany()} {avion.GetId()} ha penetrado en el núcleo de {f.GetTipo()} ({f.GetId()} - Fase: {f.GetFase()}).",
                                "Peligro Meteorológico",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Error);

                            if (estabaAutomatico && listaPlanes.HayVuelosEnCurso())
                            {
                                relojAuto.Start();
                            }
                        }
                        return;
                    }
                }
            }
            ultimoAvisoMeteo = "";
        }

        // Reinicia toda la simulación devolviendo los vuelos a origen y limpiando meteorología e historiales (parámetros: sender, e; no devuelve nada)
        private void restartBtn_Click(object sender, EventArgs e)
        {
            ReiniciarSimulacion();
        }

        // Retrocede la simulación al ciclo inmediatamente anterior utilizando la pila de estados Undo (parámetros: sender, e; no devuelve nada)
        private void undoBtn_Click(object sender, EventArgs e)
        {
            relojAuto.Stop();
            automoverBtn.Text = "Automatic simulation";
            avionResaltado = null;
            if (listaPlanes.Retroceder())
            {
                RegenerarCapaEstelasCompleta();
                ActualizarPosicionAviones();
            }
        }

        // Guarda el estado íntegro de la simulación actual en un fichero de texto elegido por el usuario (parámetros: sender, e; no devuelve nada)
        private void saveSimBtn_Click(object sender, EventArgs e)
        {
            bool estabaAutomatico = relojAuto.Enabled;
            relojAuto.Stop();
            SaveFileDialog dialog = new SaveFileDialog();
            dialog.Filter = "Text files (*.txt)|*.txt";
            dialog.FileName = "simulacion.txt";
            if (dialog.ShowDialog() == DialogResult.OK)
            {
                try
                {
                    listaPlanes.GuardarEnArchivo(dialog.FileName, securityDistance, cycleDuration);
                    MessageBox.Show("Simulation saved successfully.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error saving simulation: " + ex.Message);
                }
            }
            dialog.Dispose();
            if (estabaAutomatico && listaPlanes.HayVuelosEnCurso())
            {
                relojAuto.Start();
            }
        }

        // Abre la ventana no modal de informes operacionales y exportación de métricas en tiempo real (parámetros: sender, e; no devuelve nada)
        private void reportsBtn_Click(object sender, EventArgs e)
        {
            MissionReportInterface formInforme = new MissionReportInterface(
                listaPlanes, planificadorMeteo, generadorInformes, securityDistance, cycleDuration);
            formInforme.Show();
        }

        // Actualiza el filtrado visual de aeronaves ya aterrizadas y regenera la capa de estelas (parámetros: sender, e; no devuelve nada)
        private void chkOcultarAterrizados_CheckedChanged(object sender, EventArgs e)
        {
            RegenerarCapaEstelasCompleta();
            ActualizarPosicionAviones();
        }

        // Ajusta el porcentaje de frecuencia de aparición aleatoria de fenómenos meteorológicos según el deslizador (parámetros: sender, e; no devuelve nada)
        private void trackMeteoAleatoriedad_Scroll(object sender, EventArgs e)
        {
            int pct = trackMeteoAleatoriedad.Value;
            lblMeteoAleatoriedad.Text = $"Aleatoriedad Meteo: {pct}%";
            listaPlanes.GetGestorMeteorologico().SetFactorAleatoriedad(pct / 100.0);
        }

        // Gestiona el clic izquierdo para deseleccionar vuelos y el clic derecho para invocar fenómenos meteorológicos en el mapa (parámetros: sender, e; no devuelve nada)
        private void panel1_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if (avionResaltado != null)
                {
                    avionResaltado = null;
                    panel1.Invalidate();
                }
            }
            else if (e.Button == MouseButtons.Right)
            {
                PointF worldPos = ScreenToWorld(e.X, e.Y);
                clicDerechoWorldX = Math.Max(0, Math.Min(VirtualWidth, worldPos.X));
                clicDerechoWorldY = Math.Max(0, Math.Min(VirtualHeight, worldPos.Y));
                menuContextualRadar.Show(panel1, e.Location);
            }
        }

        // Genera una tormenta en las coordenadas donde el usuario pulsó botón derecho (parámetros: sender, e; no devuelve nada)
        private void provocarTormentaAquíToolStripMenuItem_Click(object sender, EventArgs e)
        {
            InvocarFenomenoEnClicDerecho("TORMENTA");
        }

        // Genera un tornado en las coordenadas donde el usuario pulsó botón derecho (parámetros: sender, e; no devuelve nada)
        private void provocarTornadoAquíToolStripMenuItem_Click(object sender, EventArgs e)
        {
            InvocarFenomenoEnClicDerecho("TORNADO");
        }

        // Genera un banco de niebla en las coordenadas donde el usuario pulsó botón derecho (parámetros: sender, e; no devuelve nada)
        private void provocarNieblaAquíToolStripMenuItem_Click(object sender, EventArgs e)
        {
            InvocarFenomenoEnClicDerecho("NIEBLA");
        }

        // =======================================================
        // MÉTODOS AUXILIARES
        // =======================================================

        // Añade un plan de vuelo a la colección y crea su correspondiente icono en el radar (parámetros: plan; no devuelve nada)
        private void AgregarVueloAlMapa(FlightPlan plan)
        {
            int index = listaPlanes.GetIndex();
            listaPlanes.AddFlightPlan(plan);
            CrearIconoAvion(index, plan);
        }

        // Advierte mediante mensaje emergente si los vuelos actuales generarán conflictos futuros (sin parámetros; no devuelve nada)
        private void VerificarConflictosFuturos()
        {
            if (securityDistance > 0 && cycleDuration > 0)
            {
                string aviso = listaPlanes.PredecirConflictos(securityDistance);
                if (aviso != "" && !aviso.Contains("No se han detectado conflictos futuros."))
                {
                    MessageBox.Show($"¡Atención! El vuelo añadido generará conflictos:\n{aviso}", "Alerta de Conflicto Futuro", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        // Detiene el temporizador y restablece vuelos, planificador táctico y capas gráficas al estado inicial (sin parámetros; no devuelve nada)
        private void ReiniciarSimulacion()
        {
            if (relojAuto.Enabled)
            {
                relojAuto.Stop();
                automoverBtn.Text = "Automatic simulation";
            }

            listaPlanes.ResetAll();
            planificadorMeteo.Reiniciar();
            avionResaltado = null;
            RegenerarCapaEstelasCompleta();
            ActualizarPosicionAviones();
        }

        // Habilita o deshabilita todos los botones y controles operativos de la simulación (parámetros: estado; no devuelve nada)
        private void HabilitarBotonesSimulacion(bool estado)
        {
            moverBtn.Enabled = estado;
            automoverBtn.Enabled = estado;
            infoBtn.Enabled = estado;
            conflictsBtn.Enabled = estado;
            changeSpeedBtn.Enabled = estado;
            restartBtn.Enabled = estado;
            saveSimBtn.Enabled = estado;
            undoBtn.Enabled = estado && listaPlanes.PuedeDeshacer();
            chkAutoTactico.Enabled = estado;
            chkOcultarAterrizados.Enabled = estado;
            reportsBtn.Enabled = estado;
        }

        // Ejecuta un ciclo completo combinando guardado Undo sincronizado, meteorología, replanificación táctica y avance de vuelos (sin parámetros; no devuelve nada)
        private void EjecutarPasoSimulacionCompleto()
        {
            if (!listaPlanes.HayVuelosEnCurso())
            {
                return;
            }

            // Guardamos la instantánea ANTES de mover ni generar fenómenos meteorológicos
            listaPlanes.GuardarEstado();

            if (chkAutoTactico.Checked)
            {
                planificadorMeteo.EjecutarCicloAutonomo(listaPlanes, securityDistance, cycleDuration, VirtualWidth, VirtualHeight);
            }
            else
            {
                listaPlanes.GetGestorMeteorologico().ActualizarCiclo(cycleDuration, VirtualWidth, VirtualHeight);
            }

            listaPlanes.Mover(cycleDuration, false);
            ActualizarCapaEstelasIncremental();
            ActualizarPosicionAviones();
        }

        // Calcula el tamaño en píxeles del icono del avión proporcional al escalado del espacio aéreo virtual (sin parámetros; devuelve: int)
        private int CalcularTamanoIconoAvion()
        {
            if (panel1.Width <= 0 || panel1.Height <= 0) return 20;
            double escalaX = panel1.Width / VirtualWidth;
            double escalaY = panel1.Height / VirtualHeight;
            double escala = Math.Min(escalaX, escalaY);
            int tam = (int)Math.Round(24.0 * escala);
            return Math.Max(14, Math.Min(36, tam));
        }

        // Verifica que el Bitmap de estelas exista y coincida con las dimensiones actuales del panel radar (sin parámetros; no devuelve nada)
        private void AsegurarCapaEstelas()
        {
            if (panel1.Width <= 0 || panel1.Height <= 0) return;

            if (capaEstelas == null || capaEstelas.Width != panel1.Width || capaEstelas.Height != panel1.Height)
            {
                RegenerarCapaEstelasCompleta();
            }
        }

        // Redibuja desde cero todas las estelas históricas en la capa Bitmap fuera de pantalla (sin parámetros; no devuelve nada)
        private void RegenerarCapaEstelasCompleta()
        {
            if (panel1.Width <= 0 || panel1.Height <= 0) return;

            if (capaEstelas != null)
            {
                capaEstelas.Dispose();
            }
            capaEstelas = new Bitmap(panel1.Width, panel1.Height);

            int n = listaPlanes.GetIndex();
            indicesUltimoPuntoPintado = new int[n];

            using (Graphics g = Graphics.FromImage(capaEstelas))
            using (Pen penEstela = new Pen(Color.Green, 2))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

                bool ocultarAterrizados = (chkOcultarAterrizados != null && chkOcultarAterrizados.Checked);

                for (int i = 0; i < n; i++)
                {
                    FlightPlan plan = listaPlanes.GetFlightPlan(i);
                    List<Position> estela = plan.GetHistorialRecorrido();
                    indicesUltimoPuntoPintado[i] = (estela != null && estela.Count > 0) ? estela.Count - 1 : 0;

                    if (ocultarAterrizados && plan.EnDestino()) continue;

                    if (estela != null && estela.Count >= 2)
                    {
                        for (int h = 0; h < estela.Count - 1; h++)
                        {
                            Point pA = WorldToScreen(estela[h].GetX(), estela[h].GetY());
                            Point pB = WorldToScreen(estela[h + 1].GetX(), estela[h + 1].GetY());
                            g.DrawLine(penEstela, pA, pB);
                        }
                    }
                }
            }
        }

        // Dibuja de forma incremental únicamente los nuevos segmentos recorridos desde el ciclo anterior (sin parámetros; no devuelve nada)
        private void ActualizarCapaEstelasIncremental()
        {
            AsegurarCapaEstelas();
            if (capaEstelas == null) return;

            int n = listaPlanes.GetIndex();
            if (indicesUltimoPuntoPintado.Length != n)
            {
                RegenerarCapaEstelasCompleta();
                return;
            }

            bool ocultarAterrizados = (chkOcultarAterrizados != null && chkOcultarAterrizados.Checked);

            using (Graphics g = Graphics.FromImage(capaEstelas))
            using (Pen penEstela = new Pen(Color.Green, 2))
            {
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;

                for (int i = 0; i < n; i++)
                {
                    FlightPlan plan = listaPlanes.GetFlightPlan(i);
                    List<Position> estela = plan.GetHistorialRecorrido();
                    if (estela == null || estela.Count < 2) continue;

                    if (ocultarAterrizados && plan.EnDestino())
                    {
                        RegenerarCapaEstelasCompleta();
                        return;
                    }

                    int inicio = Math.Max(0, indicesUltimoPuntoPintado[i]);
                    for (int h = inicio; h < estela.Count - 1; h++)
                    {
                        Point pA = WorldToScreen(estela[h].GetX(), estela[h].GetY());
                        Point pB = WorldToScreen(estela[h + 1].GetX(), estela[h + 1].GetY());
                        g.DrawLine(penEstela, pA, pB);
                    }
                    indicesUltimoPuntoPintado[i] = estela.Count - 1;
                }
            }
        }

        // Crea el fenómeno meteorológico solicitado en la posición del clic derecho y refresca el radar (parámetros: tipo; no devuelve nada)
        private void InvocarFenomenoEnClicDerecho(string tipo)
        {
            FenomenoMeteo creado = listaPlanes.GetGestorMeteorologico().GenerarFenomenoEnPosicion(
                tipo, clicDerechoWorldX, clicDerechoWorldY);

            if (creado != null)
            {
                panel1.Invalidate();
                AlarmaMeteorologica();
            }
        }

        // Pausa la simulación si está en curso y abre el gestor de base de datos de compañías y usuarios (parámetros: sender, e; no devuelve nada)
        private void companiesDatabaseToolStripMenuItem_Click(object sender, EventArgs e)
        {
            bool estabaAutomatico = relojAuto.Enabled;
            relojAuto.Stop();

            CompaniesInterface form = new CompaniesInterface();
            form.ShowDialog();

            if (estabaAutomatico && listaPlanes.HayVuelosEnCurso())
            {
                relojAuto.Start();
            }
        }

        // Amplía el icono de la aeronave al situar el cursor encima y resalta en blanco su trayectoria directa (parámetros: sender, e; no devuelve nada)
        private void aircraftsPics_MouseHover(object sender, EventArgs e)
        {
            PictureBox picencima = (PictureBox)sender;
            int indice = aircraftsPics.IndexOf(picencima);
            if (indice < 0 || indice >= listaPlanes.GetIndex()) return;

            int nuevotamano = 40;
            Point screenpos = WorldToScreen(listaPlanes.GetFlightPlan(indice).GetCurrentPosition().GetX(), listaPlanes.GetFlightPlan(indice).GetCurrentPosition().GetY());
            picencima.Size = new Size(nuevotamano, nuevotamano);
            picencima.Location = new Point(screenpos.X - nuevotamano / 2, screenpos.Y - nuevotamano / 2);
            this.avionhover = indice;
            panel1.Invalidate();
        }

        // Restaura el tamaño normal del icono de la aeronave y elimina el resaltado de ruta al retirar el cursor (parámetros: sender, e; no devuelve nada)
        private void aircraftsPics_MouseLeave(object sender, EventArgs e)
        {
            PictureBox picfuera = (PictureBox)sender;
            int indice = aircraftsPics.IndexOf(picfuera);
            if (indice < 0 || indice >= listaPlanes.GetIndex()) return;

            int tamnormal = CalcularTamanoIconoAvion();
            Point screenpos = WorldToScreen(listaPlanes.GetFlightPlan(indice).GetCurrentPosition().GetX(), listaPlanes.GetFlightPlan(indice).GetCurrentPosition().GetY());
            picfuera.Size = new Size(tamnormal, tamnormal);
            picfuera.Location = new Point(screenpos.X - tamnormal / 2, screenpos.Y - tamnormal / 2);
            this.avionhover = -1;
            panel1.Invalidate();
        }
    }
}