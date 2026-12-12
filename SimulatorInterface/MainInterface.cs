using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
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
        Image planeImage = Image.FromFile("plane.png");
        
        // Tamaño del plano lógico (las coordenadas reales de los aviones irán dentro de este rango)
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

        public MainInterface()
        {
            InitializeComponent();
        }

        private void MainInterface_Load(object sender, EventArgs e)
        {
            this.WindowState = FormWindowState.Maximized;

            // Deshabilitamos los controles hasta que la simulación se inicie formalmente
            HabilitarBotonesSimulacion(false);

            panel1.Paint += panel1_Paint;
            panel1.Resize += panel1_Resize;
        }

        // Convierte una coordenada del plano virtual a píxeles en pantalla
        private Point WorldToScreen(double worldX, double worldY)
        {
            // Evitamos división por cero si el panel no se ha renderizado aún
            if (panel1.Width == 0 || panel1.Height == 0) return new Point(0, 0);

            int screenX = Convert.ToInt32((worldX / VirtualWidth) * panel1.Width);
            int screenY = Convert.ToInt32((worldY / VirtualHeight) * panel1.Height);
            return new Point(screenX, screenY);
        }

        // Convierte píxeles de pantalla en coordenadas del plano virtual
        private PointF ScreenToWorld(int screenX, int screenY)
        {
            if (panel1.Width == 0 || panel1.Height == 0) return new PointF(0, 0);
            float worldX = (float)((screenX / (double)panel1.Width) * VirtualWidth);
            float worldY = (float)((screenY / (double)panel1.Height) * VirtualHeight);
            return new PointF(worldX, worldY);
        }

        // Escala distancias horizontales
        private float ScaleDistanceX(double distance)
        {
            if (panel1.Width == 0) return (float)distance;
            return (float)((distance / VirtualWidth) * panel1.Width);
        }

        // Escala distancias verticales
        private float ScaleDistanceY(double distance)
        {
            if (panel1.Height == 0) return (float)distance;
            return (float)((distance / VirtualHeight) * panel1.Height);
        }

        // =======================================================
        // OPCIONES DEL MENÚ SUPERIOR (CARGA DE DATOS)
        // =======================================================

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

                for (int i=0; i<aircraftsPics.Count; i++)
                {
                    panel1.Controls.Remove(aircraftsPics[i]);
                    aircraftsPics[i].Dispose();
                }

                aircraftsPics.Clear();

                // Crear los iconos de los vuelos cargados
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
                // Funcionamiento original: añadir nuevos aviones
                int vuelosDespues = listaPlanes.GetIndex();

                if (vuelosDespues>vuelosAntes)
                {
                    for (int i=vuelosAntes; i<vuelosDespues; i++)
                    {
                        CrearIconoAvion(i,listaPlanes.GetFlightPlan(i));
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

        private void addSecurityDistanceAndCycleDurationToolStripMenuItem_Click(object sender, EventArgs e)
        {
            SecurityCiclesInterface form = new SecurityCiclesInterface();
            form.ShowDialog();

            if (form.DameSecurityDistance() != 0 && form.DameCycleDuration() != 0)
            {
                securityDistance = form.DameSecurityDistance();
                cycleDuration = form.DameCycleDuration();
                panel1.Invalidate();
                MessageBox.Show("Security distance and cycle duration have been set.");
                VerificarConflictosFuturos();
            }
        }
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

                // Se han superado las validaciones: desbloqueamos los controles
                HabilitarBotonesSimulacion(true);

                AlarmaConflictos();
                panel1.Invalidate();
            }
        }

        private void testerToolStripMenuItem_Click_1(object sender, EventArgs e)
        {
            AgregarVueloAlMapa(new FlightPlan("TEST1", "AIRLINE1", 100, 100, 900, 900, 100));
            AgregarVueloAlMapa(new FlightPlan("TEST2", "AIRLINE2", 100, 900, 900, 100, 100));
            AgregarVueloAlMapa(new FlightPlan("TEST3", "AIRLINE3", 700, 900, 700, 100, 100));
            avionResaltado = null;
            RegenerarCapaEstelasCompleta();
            panel1.Invalidate();
            VerificarConflictosFuturos();
        }

        // =======================================================
        // GESTIÓN Y CREACIÓN DE AVIONES
        // =======================================================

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
            aircraftsPics[i].MouseHover+= aircraftsPics_MouseHover; //primero en rojo pq no estan creados abajo
            aircraftsPics[i].MouseLeave += aircraftsPics_MouseLeave;
        }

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

        private Image RotateImage(Image img, float angle)
        {
            // Método para rotar la imagen de los aviones y orientarlos correctamente
            Bitmap bmp = new Bitmap(img.Width, img.Height);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                // Trasladamos el origen al centro del lienzo para rotar sobre el centro de la imagen
                g.TranslateTransform(img.Width / 2f, img.Height / 2f);      // Trasladamos al centro
                g.RotateTransform(angle);                                   // Rotamos el ángulo indicado
                g.TranslateTransform(-img.Width / 2f, -img.Height / 2f);    // Deshacemos el traslado

                // Dibujamos la imagen original rotada
                g.DrawImage(img, new Point(0, 0));
            }
            return bmp;
        }

        // =======================================================
        // DIBUJO EN EL PANEL (PAINT)
        // =======================================================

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
                // Líneas verticales cada 100 unidades del mundo
                for (double x = 100; x < VirtualWidth; x += 100)
                {
                    Point p1 = WorldToScreen(x, 0);
                    Point p2 = WorldToScreen(x, VirtualHeight);
                    graphics.DrawLine(penGrid, p1, p2);
                }

                // Líneas horizontales cada 100 unidades del mundo
                for (double y = 100; y < VirtualHeight; y += 100)
                {
                    Point p1 = WorldToScreen(0, y);
                    Point p2 = WorldToScreen(VirtualWidth, y);
                    graphics.DrawLine(penGrid, p1, p2);
                }

                // 1. DIBUJO DE FENÓMENOS METEOROLÓGICOS DINÁMICOS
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

                        // Vector de desplazamiento atmosférico (vx, vy)
                        Point puntaViento = WorldToScreen(f.GetPosicion().GetX() + f.GetVx() * 6.0, f.GetPosicion().GetY() + f.GetVy() * 6.0);
                        graphics.DrawLine(penVectorViento, centroPx, puntaViento);

                        string tagMeteo = $"{f.GetId()} [{f.GetFase()}]";
                        graphics.DrawString(tagMeteo, fontLabel, Brushes.White, centroPx.X - rx * 0.6f, centroPx.Y - ry - 14);
                    }
                }

                // 2. DIBUJO DE ESTELAS PERSISTENTES, AERONAVES Y POLILÍNEAS DE DESVÍO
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

                    // Si el avión está seleccionado, dibujamos su estela resaltada en dorado encima de la capa base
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

                    // No repintar la distancia de seguridad de los vuelos que ya han llegado a destino
                    if (!enDestino)
                    {
                        graphics.DrawEllipse(Pens.Red, current.X - radioPx, current.Y - radioPy, radioPx * 2, radioPy * 2);
                    }
                }
                if (avionhover != -1 && avionhover < listaPlanes.GetIndex())
                {
                    FlightPlan planHover = listaPlanes.GetFlightPlan(avionhover);
                    Point origenhover = WorldToScreen(planHover.GetOrigen().GetX(), planHover.GetOrigen().GetY());
                    Point currenthover = WorldToScreen(planHover.GetCurrentPosition().GetX(), planHover.GetCurrentPosition().GetY());
                    Point destinohover = WorldToScreen(planHover.GetDestino().GetX(), planHover.GetDestino().GetY());
                    {
                        using(Pen penBlanca = new Pen(Color.White, 3.5f))
                        {
                            graphics.DrawLine(penBlanca, origenhover, currenthover);
                            graphics.DrawLine(penBlanca, currenthover, destinohover);
                        }
                    }
                }
            }
        }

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

        private void moverBtn_Click(object sender, EventArgs e)
        {
            EjecutarPasoSimulacionCompleto();
        }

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

        private void infoBtn_Click(object sender, EventArgs e)
        {
            FlightInformationInterface fii = new FlightInformationInterface(this.listaPlanes);
            fii.ShowDialog();
        }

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

        private void changeSpeedBtn_Click(object sender, EventArgs e)
        {
            ChangeSpeedsInterface csi = new ChangeSpeedsInterface(this.listaPlanes, this.securityDistance);
            csi.ShowDialog();
            if (csi.Instruction())
            {
                ReiniciarSimulacion();
            }
        }

        private void aircraftsPics_Click(object sender, EventArgs e)
        {
            PictureBox picClicado = (PictureBox)sender;
            int indice = aircraftsPics.IndexOf(picClicado);
            FlightPlan seleccionado = listaPlanes.GetFlightPlan(indice);

            // Si vuelves a pinchar el mismo avión, mantiene el resaltado; cambia si pinchas otro
            avionResaltado = seleccionado;
            panel1.Invalidate();

            ClickedData fpView = new ClickedData(seleccionado);
            fpView.ShowDialog();
            panel1.Invalidate();

        }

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

        private void restartBtn_Click(object sender, EventArgs e)
        {
            ReiniciarSimulacion();
        }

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

        private void reportsBtn_Click(object sender, EventArgs e)
        {
            MissionReportInterface formInforme = new MissionReportInterface(
                listaPlanes, planificadorMeteo, generadorInformes, securityDistance, cycleDuration);
            formInforme.Show(); // Ventana no modal: puedes seguir viendo cómo se actualiza el radar en vivo
        }

        private void chkOcultarAterrizados_CheckedChanged(object sender, EventArgs e)
        {
            RegenerarCapaEstelasCompleta();
            ActualizarPosicionAviones();
        }

        private void trackMeteoAleatoriedad_Scroll(object sender, EventArgs e)
        {
            int pct = trackMeteoAleatoriedad.Value;
            lblMeteoAleatoriedad.Text = $"Aleatoriedad Meteo: {pct}%";
            listaPlanes.GetGestorMeteorologico().SetFactorAleatoriedad(pct / 100.0);
        }

        private void panel1_MouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                // Solo deselecciona el avión si se hace clic izquierdo en el fondo del radar
                if (avionResaltado != null)
                {
                    avionResaltado = null;
                    panel1.Invalidate();
                }
            }
            else if (e.Button == MouseButtons.Right)
            {
                // Abre el menú meteorológico sin perder el avión que tuvieras resaltado
                PointF worldPos = ScreenToWorld(e.X, e.Y);
                clicDerechoWorldX = Math.Max(0, Math.Min(VirtualWidth, worldPos.X));
                clicDerechoWorldY = Math.Max(0, Math.Min(VirtualHeight, worldPos.Y));
                menuContextualRadar.Show(panel1, e.Location);
            }
        }

        private void provocarTormentaAquíToolStripMenuItem_Click(object sender, EventArgs e)
        {
            InvocarFenomenoEnClicDerecho("TORMENTA");
        }

        private void provocarTornadoAquíToolStripMenuItem_Click(object sender, EventArgs e)
        {
            InvocarFenomenoEnClicDerecho("TORNADO");
        }

        private void provocarNieblaAquíToolStripMenuItem_Click(object sender, EventArgs e)
        {
            InvocarFenomenoEnClicDerecho("NIEBLA");
        }

        // =======================================================
        // MÉTODOS AUXILIARES
        // =======================================================

        private void AgregarVueloAlMapa(FlightPlan plan)
        {
            int index = listaPlanes.GetIndex();
            listaPlanes.AddFlightPlan(plan);
            CrearIconoAvion(index, plan);
        }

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

        private void HabilitarBotonesSimulacion(bool estado)
        {
            moverBtn.Enabled = estado; // Mover
            automoverBtn.Enabled = estado; // Mover automático
            infoBtn.Enabled = estado; // Flight Information
            conflictsBtn.Enabled = estado; // Conflicts
            changeSpeedBtn.Enabled = estado; // Change Speeds
            restartBtn.Enabled = estado; // Restart
            saveSimBtn.Enabled = estado;
            undoBtn.Enabled = estado && listaPlanes.PuedeDeshacer();
            chkAutoTactico.Enabled = estado; // Auto Tactical
            chkOcultarAterrizados.Enabled = estado;
            reportsBtn.Enabled = estado; // Reports
        }

        private void EjecutarPasoSimulacionCompleto()
        {
            if (!listaPlanes.HayVuelosEnCurso())
            {
                return;
            }

            if (chkAutoTactico.Checked)
            {
                // 1. Evolución meteorológica estocástica y replanificación acoplada (desvíos + conflictos)
                planificadorMeteo.EjecutarCicloAutonomo(listaPlanes, securityDistance, cycleDuration, VirtualWidth, VirtualHeight);
            }
            else
            {
                // Modo manual: la atmósfera sigue evolucionando pero los aviones no se desvían automáticamente
                listaPlanes.GetGestorMeteorologico().ActualizarCiclo(cycleDuration, VirtualWidth, VirtualHeight);
            }

            // 2. Avance cinemático de aeronaves (guardando antes estado completo de vuelos + meteo para Undo)
            listaPlanes.Mover(cycleDuration);
            ActualizarCapaEstelasIncremental();
            ActualizarPosicionAviones();
        }

        // Calcula el tamaño en píxeles del icono del avión proporcional al escalado del mundo virtual
        private int CalcularTamanoIconoAvion()
        {
            if (panel1.Width <= 0 || panel1.Height <= 0) return 20;
            double escalaX = panel1.Width / VirtualWidth;
            double escalaY = panel1.Height / VirtualHeight;
            double escala = Math.Min(escalaX, escalaY);
            int tam = (int)Math.Round(24.0 * escala);
            return Math.Max(14, Math.Min(36, tam));
        }

        // Asegura que el Bitmap de estelas tenga el tamaño exacto del radar
        private void AsegurarCapaEstelas()
        {
            if (panel1.Width <= 0 || panel1.Height <= 0) return;

            if (capaEstelas == null || capaEstelas.Width != panel1.Width || capaEstelas.Height != panel1.Height)
            {
                RegenerarCapaEstelasCompleta();
            }
        }

        // Regenera desde cero todas las estelas históricas (usado en Undo, Reset, Resize o cambio de filtro)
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

        // Pinta únicamente los nuevos tramos recorridos desde el último paso (sin repintar el pasado)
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

        private void companiesDatabaseToolStripMenuItem_Click(object sender, EventArgs e)
        {
            // Pausamos la simulación automática mientras el usuario trabaja con la base de datos
            bool estabaAutomatico = relojAuto.Enabled;
            relojAuto.Stop();

            CompaniesInterface form = new CompaniesInterface();
            form.ShowDialog();

            // Si la simulación estaba en marcha, la reanudamos
            if (estabaAutomatico && listaPlanes.HayVuelosEnCurso())
            {
                relojAuto.Start();
            }
        }
        private void aircraftsPics_MouseHover(object sender, EventArgs e)
        {
            PictureBox picencima= (PictureBox)sender;   
            int indice = aircraftsPics.IndexOf(picencima);
            if (indice < 0) return;
            int nuevotamaño = 40;
            Point screenpos=WorldToScreen(listaPlanes.GetFlightPlan(indice).GetCurrentPosition().GetX(), listaPlanes.GetFlightPlan(indice).GetCurrentPosition().GetY());
            picencima.Size=new Size(nuevotamaño, nuevotamaño);
            picencima.Location = new Point(screenpos.X - nuevotamaño / 2, screenpos.Y - nuevotamaño / 2);
            this.avionhover = indice;
            panel1.Invalidate();
        }
        private void aircraftsPics_MouseLeave(object sender, EventArgs e)
        {
            PictureBox picfuera=(PictureBox)sender;
            int inidice=aircraftsPics.IndexOf(picfuera);
            if (inidice < 0) return;
            int tamnormal = CalcularTamanoIconoAvion();
            Point screenpos = WorldToScreen(listaPlanes.GetFlightPlan(inidice).GetCurrentPosition().GetX(), listaPlanes.GetFlightPlan(inidice).GetCurrentPosition().GetY());
            picfuera.Size = new Size(tamnormal, tamnormal);
            picfuera.Location = new Point(screenpos.X - tamnormal / 2, screenpos.Y - tamnormal / 2);
            this.avionhover = -1;
            panel1.Invalidate();
        }
    }
}