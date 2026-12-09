using System;
using System.Data;
using System.Threading.Tasks;
using System.Net.Mail;
using System.Text.RegularExpressions;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Data.SqlClient;
using ProyectoIntegrador.Servicios;

namespace ProyectoIntegrador
{
    public partial class FrmSolicitudes : Form
    {
        private bool operacionEnCurso;
        private string? notificacionPendiente;
        private Label? avisoTemporal;
        private System.Windows.Forms.Timer? temporizadorAviso;

        private void MostrarNotificacion(string mensaje)
        {
            if (operacionEnCurso)
            {
                notificacionPendiente = mensaje;
                return;
            }

            if (IsDisposed || Disposing)
                return;

            if (avisoTemporal == null)
            {
                avisoTemporal = new Label
                {
                    AutoSize = false,
                    Height = 52,
                    BackColor = Color.FromArgb(22, 76, 53),
                    ForeColor = Color.White,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Segoe UI", 10, FontStyle.Bold),
                    Visible = false
                };
                Controls.Add(avisoTemporal);
                Resize += (s, e) => PosicionarNotificacion();
                temporizadorAviso = new System.Windows.Forms.Timer { Interval = 3000 };
                temporizadorAviso.Tick += (s, e) => OcultarNotificacion();
                Disposed += (s, e) => temporizadorAviso?.Dispose();
            }

            avisoTemporal.Text = "✓  " + mensaje;
            PosicionarNotificacion();
            avisoTemporal.BringToFront();
            avisoTemporal.Visible = true;
            temporizadorAviso?.Stop();
            temporizadorAviso?.Start();
        }

        private void PosicionarNotificacion()
        {
            if (avisoTemporal == null)
                return;

            avisoTemporal.Width = Math.Min(420, Math.Max(1, ClientSize.Width - 40));
            avisoTemporal.Location = new Point(
                Math.Max(0, ClientSize.Width - avisoTemporal.Width - 20),
                Math.Max(0, ClientSize.Height - avisoTemporal.Height - 20));
        }

        private void OcultarNotificacion()
        {
            temporizadorAviso?.Stop();
            if (avisoTemporal != null)
                avisoTemporal.Visible = false;
        }


        private bool IniciarOperacion()
        {
            if (operacionEnCurso)
                return false;

            operacionEnCurso = true;
            UseWaitCursor = true;

            foreach (Control control in ControlesOperacion())
                control.Enabled = false;

            return true;
        }

        private Control[] ControlesOperacion()
        {
            return new Control[]
            {
                pnlContenido, pnelSuperior, pnelMenu,
                pnlTarjetaDonantes, pnlTarjetaInicio,
                pnlNuevaSolicitud, pnlHistorialSolicitudes,
                pnlGestionDonaciones, pnlListaDonantes
            };
        }

        private void FinalizarOperacion()
        {
            foreach (Control control in ControlesOperacion())
                control.Enabled = true;

            UseWaitCursor = false;
            operacionEnCurso = false;
            ActualizarBotonesHistorial();

            if (notificacionPendiente is string mensaje)
            {
                notificacionPendiente = null;
                MostrarNotificacion(mensaje);
            }
        }

        private async Task<DataTable> LeerTabla(SqlCommand comando)
        {
            if (comando.Connection.State != ConnectionState.Open)
                await comando.Connection.OpenAsync();

            using (SqlDataReader lector = await comando.ExecuteReaderAsync())
            {
                DataTable tabla = new DataTable();

                for (int i = 0; i < lector.FieldCount; i++)
                    tabla.Columns.Add(lector.GetName(i), lector.GetFieldType(i));

                while (await lector.ReadAsync())
                {
                    object[] valores = new object[lector.FieldCount];
                    lector.GetValues(valores);
                    tabla.Rows.Add(valores);
                }

                return tabla;
            }
        }

        private async Task ActualizarHistorial()
        {
            if (!IniciarOperacion())
                return;

            try
            {
                await CargarSolicitudes();
            }
            finally
            {
                FinalizarOperacion();
            }
        }

        private string MensajeError(Exception error)
        {
            if (error is SqlException sql)
            {
                switch (sql.Number)
                {
                    case -2:
                        return "SQL Server tardó demasiado en responder. Verifique la conexión y vuelva a consultar los registros.";
                    case 53:
                    case 26:
                    case 40:
                    case 2:
                    case 18456:
                    case 4060:
                        return "No se pudo acceder a la base de datos. Verifique que SQL Server esté activo y que la conexión sea correcta.";
                    case 2601:
                    case 2627:
                        return "Ya existe un registro con esos datos.";
                    case 547:
                        return "La operación no cumple las restricciones de la base de datos.";
                }
            }

            return error.Message;
        }

        private string PrepararBusqueda(string texto)
        {
            string resultado = "";

            foreach (char caracter in texto.Trim())
            {
                resultado += caracter switch
                {
                    '\'' => "''",
                    '[' => "[[]",
                    ']' => "[]]",
                    '%' => "[%]",
                    '*' => "[*]",
                    _ => caracter.ToString()
                };
            }

            return resultado;
        }

        private bool ValidarNombre(string nombre)
        {
            nombre = nombre.Trim();
            return nombre.Length > 0 && nombre.Length <= 100 &&
                Regex.IsMatch(nombre, @"^[\p{L}\p{M}]+(?:[ '\-’][\p{L}\p{M}]+)*$");
        }

        private bool ValidarTelefono(string telefono)
        {
            telefono = telefono.Trim();
            return string.IsNullOrWhiteSpace(telefono) ||
                Regex.IsMatch(telefono, @"^\+?[0-9]{7,15}$");
        }

        private bool ValidarCorreo(string correo)
        {
            correo = correo.Trim();
            return string.IsNullOrWhiteSpace(correo) ||
                (correo.Length <= 100 && MailAddress.TryCreate(correo, out var direccion) &&
                direccion.Address == correo && Regex.IsMatch(correo, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"));
        }

        public FrmSolicitudes()
        {
            InitializeComponent();
            FormClosing += (sender, e) => { if (operacionEnCurso) e.Cancel = true; };

            AplicarEstiloMenu();
            CrearEncabezadoMenu();
            DiseñarNuevaSolicitud();
            ConfigurarFiltrosHistorial();
            DiseñarHistorial();
            DiseñarDonaciones();
            DiseñarDonantes();

            btnAprobarSolicitud.Click += async (sender, e) =>
    await CambiarEstadoSolicitud("Aprobada");

            btnRechazarSolicitud.Click += async (sender, e) =>
                await CambiarEstadoSolicitud("Rechazada");

            txtBuscarSolicitud.KeyDown += (sender, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                }
            };

            txtBuscarSolicitud.TextChanged += (sender, e) =>
    FiltrarSolicitudes();

            cmbFiltroEstado.SelectedIndexChanged += (sender, e) =>
                FiltrarSolicitudes();

            btnActualizarHistorial.Click += async (sender, e) =>
                await ActualizarHistorial();

            btnHistorial.Click += async (sender, e) => await MostrarHistorial();

            btnVolverHistorial.Click += (sender, e) =>
                MostrarNuevaSolicitud(false);

            btnGuardarSolicitud.Click += async (sender, e) => await GuardarSolicitud();

            cmbTipoSolicitud.Items.Clear();

            cmbTipoSolicitud.Items.Add("Adopción");
            cmbTipoSolicitud.Items.Add("Donación");
            cmbTipoSolicitud.Items.Add("Voluntariado");

            cmbTipoSolicitud.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbTipoSolicitud.SelectedIndex = -1;

            btnLimpiarSolicitud.Click += (sender, e) =>
            {
                LimpiarSolicitud();
            };

            CentrarMenu();

            this.Resize += (sender, e) => CentrarMenu();

            btnSolicitudesNuevas.Click += (sender, e) =>
                MostrarNuevaSolicitud(true);

            btnVolverMenu.Click += (sender, e) =>
                MostrarNuevaSolicitud(false);

            MostrarNuevaSolicitud(false);
        }
        private void DiseñarDonantes()
        {
            pnlListaDonantes.BackColor = Color.MidnightBlue;
            pnlListaDonantes.AutoScroll = true;

            lblMarcaDonantes.Text = "HOMESAFE";
            lblMarcaDonantes.Font =
                new Font("Segoe UI", 22F, FontStyle.Bold);
            lblMarcaDonantes.ForeColor = Color.White;
            lblMarcaDonantes.AutoSize = true;

            lineaDonantes.BackColor =
                Color.FromArgb(72, 72, 149);

            lblTituloDonantes.Text = "Lista de donantes";
            lblTituloDonantes.Font =
                new Font("Segoe UI", 24F, FontStyle.Bold);
            lblTituloDonantes.AutoSize = false;

            lblSubtituloDonantes.Text =
                "Registra y consulta los datos de los donantes del albergue.";

            lblSubtituloDonantes.Font =
                new Font("Segoe UI", 11F);

            lblSubtituloDonantes.ForeColor =
                Color.FromArgb(183, 185, 221);

            string[] titulos =
            {
        "Donantes registrados",
        "Con teléfono",
        "Con correo electrónico"
    };

            Color[] colores =
            {
        Color.White,
        Color.FromArgb(128, 223, 172),
        Color.FromArgb(165, 201, 255)
    };

            for (int i = 0; i < 3; i++)
            {
                Panel tarjeta = new Panel();
                tarjeta.BackColor = Color.FromArgb(41, 41, 128);

                Label titulo = new Label();
                titulo.Text = titulos[i];
                titulo.Font = new Font("Segoe UI", 11F);
                titulo.ForeColor = Color.FromArgb(183, 185, 221);
                titulo.AutoSize = true;
                titulo.Location = new Point(15, 10);

                Label valor = new Label();
                valor.Text = "0";
                valor.Font =
                    new Font("Segoe UI", 23F, FontStyle.Bold);
                valor.ForeColor = colores[i];
                valor.AutoSize = true;
                valor.Location = new Point(12, 35);

                tarjeta.Controls.Add(titulo);
                tarjeta.Controls.Add(valor);

                tarjetasDonantes[i] = tarjeta;
                valoresDonantes[i] = valor;

                pnlListaDonantes.Controls.Add(tarjeta);
            }

            tarjetaRegistroDonante.BackColor =
                Color.FromArgb(41, 41, 128);

            pnlListaDonantes.Controls.Add(tarjetaRegistroDonante);

            tarjetaRegistroDonante.Controls.AddRange(new Control[]
            {
        lblNombreDonante,
        txtNombreDonante,
        lblTelefonoDonante,
        txtTelefonoDonante,
        lblCorreoDonante,
        txtCorreoDonante,
        btnGuardarDonante,
        btnLimpiarDonante
            });

            lblRegistroDonante.Text = "Registrar nuevo donante";
            lblRegistroDonante.Font =
                new Font("Segoe UI", 15F, FontStyle.Bold);
            lblRegistroDonante.ForeColor = Color.White;
            lblRegistroDonante.AutoSize = true;
            lblRegistroDonante.Location = new Point(20, 12);

            tarjetaRegistroDonante.Controls.Add(lblRegistroDonante);

            txtNombreDonante.Multiline = false;
            txtTelefonoDonante.Multiline = false;
            txtCorreoDonante.Multiline = false;

            txtNombreDonante.MaxLength = 100;
            txtTelefonoDonante.MaxLength = 20;
            txtCorreoDonante.MaxLength = 100;

            ConfigurarCampoSolicitud(
                lblNombreDonante, txtNombreDonante,
                "Nombre completo *", 0, 0, 300);

            ConfigurarCampoSolicitud(
                lblTelefonoDonante, txtTelefonoDonante,
                "Teléfono", 0, 0, 300);

            ConfigurarCampoSolicitud(
                lblCorreoDonante, txtCorreoDonante,
                "Correo electrónico", 0, 0, 300);

            txtNombreDonante.PlaceholderText = "Ej. Juan Pérez";
            txtTelefonoDonante.PlaceholderText = "Ej. 70000001";
            txtCorreoDonante.PlaceholderText = "Ej. juan@gmail.com";

            ConfigurarBotonSolicitud(btnGuardarDonante, true);
            ConfigurarBotonSolicitud(btnLimpiarDonante, false);
            ConfigurarBotonSolicitud(btnActualizarDonantes, true);
            ConfigurarBotonSolicitud(btnVolverDonantes, false);

            btnGuardarDonante.Text = "Guardar donante";
            btnVolverDonantes.Text = "Volver al menú";

            lblObligatorioDonante.Text = "* Campo obligatorio";
            lblObligatorioDonante.Font = new Font("Segoe UI", 10F);
            lblObligatorioDonante.ForeColor =
                Color.FromArgb(183, 185, 221);

            tarjetaRegistroDonante.Controls.Add(lblObligatorioDonante);

            lblListadoDonantes.Text = "Donantes registrados (doble clic para editar)";
            lblListadoDonantes.Font =
                new Font("Segoe UI", 16F, FontStyle.Bold);
            lblListadoDonantes.ForeColor = Color.White;

            ConfigurarCampoSolicitud(
                lblBuscarDonante, txtBuscarDonante,
                "Buscar donante", 0, 0, 300);

            txtBuscarDonante.PlaceholderText =
                "Nombre, teléfono o correo...";

            txtBuscarDonante.MaxLength = 100;

            lblPieDonantes.Text = "HOMESAFE | Mishin Cine Café";
            lblPieDonantes.Font = new Font("Segoe UI", 10F);
            lblPieDonantes.ForeColor =
                Color.FromArgb(183, 185, 221);

            lblPieDonantes.TextAlign =
                ContentAlignment.MiddleCenter;

            pnlListaDonantes.Controls.AddRange(new Control[]
            {
        lblMarcaDonantes,
        lineaDonantes,
        lblSubtituloDonantes,
        lblListadoDonantes,
        lblBuscarDonante,
        txtBuscarDonante,
        lblPieDonantes
            });

            AplicarEstiloTabla(dgvDonantes);
            dgvDonantes.CellDoubleClick += EditarDonante;

            txtBuscarDonante.TextChanged += (s, e) =>
                FiltrarDonantes();

            pnlListaDonantes.Resize += (s, e) =>
                DistribuirDonantes();

            DistribuirDonantes();
        }
        private void DistribuirDonantes()
        {
            int ancho = Math.Max(780, pnlListaDonantes.ClientSize.Width);
            int alto = pnlListaDonantes.ClientSize.Height;

            int margen = 30;
            int contenido = ancho - margen * 2;
            int separacion = 15;

            lblMarcaDonantes.Location = new Point(30, 25);

            btnVolverDonantes.SetBounds(
                ancho - 190, 25, 160, 40);

            lineaDonantes.SetBounds(
                margen, 90, contenido, 1);

            lblTituloDonantes.SetBounds(
                margen, 105, contenido, 45);

            lblSubtituloDonantes.SetBounds(
                margen, 150, contenido, 25);

            int anchoTarjeta =
                (contenido - separacion * 2) / 3;

            for (int i = 0; i < 3; i++)
            {
                tarjetasDonantes[i].SetBounds(
                    margen + i * (anchoTarjeta + separacion),
                    190, anchoTarjeta, 90);
            }

            bool pantallaAmplia = contenido >= 1050;

            int altoRegistro = pantallaAmplia ? 160 : 230;

            tarjetaRegistroDonante.SetBounds(
                margen, 295, contenido, altoRegistro);

            int columnas = pantallaAmplia ? 3 : 2;

            int anchoCampo =
                (contenido - 40 - (columnas - 1) * 20)
                / columnas;

            Label[] etiquetas =
            {
        lblNombreDonante,
        lblTelefonoDonante,
        lblCorreoDonante
    };

            TextBox[] campos =
            {
        txtNombreDonante,
        txtTelefonoDonante,
        txtCorreoDonante
    };

            for (int i = 0; i < 3; i++)
            {
                int x = 20 + (i % columnas) * (anchoCampo + 20);
                int y = 50 + (i / columnas) * 65;

                int anchoActual = anchoCampo;

                if (!pantallaAmplia && i == 2)
                    anchoActual = contenido - 40;

                etiquetas[i].SetBounds(
                    x, y, anchoActual, 24);

                campos[i].SetBounds(
                    x, y + 26, anchoActual, 30);
            }

            lblObligatorioDonante.SetBounds(
                20, altoRegistro - 45, 230, 30);

            btnGuardarDonante.SetBounds(
                contenido - 200, altoRegistro - 48, 180, 36);

            btnLimpiarDonante.SetBounds(
                contenido - 330, altoRegistro - 48, 115, 36);

            int yListado = tarjetaRegistroDonante.Bottom + 15;

            lblListadoDonantes.SetBounds(
                margen, yListado, contenido, 35);

            lblBuscarDonante.SetBounds(
                margen, yListado + 40, contenido - 160, 25);

            txtBuscarDonante.SetBounds(
                margen, yListado + 67, contenido - 160, 30);

            btnActualizarDonantes.SetBounds(
                ancho - 170, yListado + 62, 140, 40);

            int yTabla = yListado + 115;

            int altoTabla = Math.Max(160, alto - yTabla - 55);

            dgvDonantes.SetBounds(
                margen, yTabla, contenido, altoTabla);

            lblPieDonantes.SetBounds(
                0, dgvDonantes.Bottom + 15, ancho, 25);

            pnlListaDonantes.AutoScrollMinSize =
                new Size(780, lblPieDonantes.Bottom + 5);
        }
        private void ActualizarContadoresDonantes()
        {
            if (valoresDonantes[0] == null)
                return;

            if (dgvDonantes.DataSource is not DataTable tabla)
                return;

            int conTelefono = 0;
            int conCorreo = 0;

            foreach (DataRow fila in tabla.Rows)
            {
                string telefono =
                    fila["Telefono"].ToString() ?? "";

                string correo =
                    fila["Correo"].ToString() ?? "";

                if (!string.IsNullOrWhiteSpace(telefono))
                    conTelefono++;

                if (!string.IsNullOrWhiteSpace(correo))
                    conCorreo++;
            }

            valoresDonantes[0].Text = tabla.Rows.Count.ToString();
            valoresDonantes[1].Text = conTelefono.ToString();
            valoresDonantes[2].Text = conCorreo.ToString();
        }
        private void FiltrarDonantes()
        {
            if (dgvDonantes.DataSource is not DataTable tabla)
                return;

            string busqueda = txtBuscarDonante.Text.Trim();

            string textoSeguro = PrepararBusqueda(busqueda);

            if (string.IsNullOrWhiteSpace(busqueda))
            {
                tabla.DefaultView.RowFilter = "";
            }
            else
            {
                tabla.DefaultView.RowFilter =
                    $"(Nombre LIKE '%{textoSeguro}%' " +
                    $"OR Telefono LIKE '%{textoSeguro}%' " +
                    $"OR Correo LIKE '%{textoSeguro}%')";
            }

            tabla.DefaultView.Sort = "ID ASC";

            dgvDonantes.ClearSelection();
        }
        private void DiseñarDonaciones()
        {
            pnlGestionDonaciones.BackColor = Color.MidnightBlue;
            pnlGestionDonaciones.AutoScroll = true;

            lblMarcaDonaciones.Text = "HOMESAFE";
            lblMarcaDonaciones.Font =
                new Font("Segoe UI", 22F, FontStyle.Bold);

            lblMarcaDonaciones.ForeColor = Color.White;
            lblMarcaDonaciones.AutoSize = true;

            lineaDonaciones.BackColor =
                Color.FromArgb(72, 72, 149);

            lblTituloDonaciones.Text = "Gestión de donaciones";
            lblTituloDonaciones.Font =
                new Font("Segoe UI", 24F, FontStyle.Bold);

            lblTituloDonaciones.AutoSize = false;

            lblSubtituloDonaciones.Text =
                "Registra las donaciones del albergue. Haz doble clic para ver sus detalles.";

            lblSubtituloDonaciones.Font =
                new Font("Segoe UI", 11F);

            lblSubtituloDonaciones.ForeColor =
                Color.FromArgb(183, 185, 221);

            string[] titulos =
            {
        "Total de donaciones",
        "Dinero recaudado",
        "Monetarias",
        "Materiales"
    };

            Color[] colores =
            {
        Color.White,
        Color.FromArgb(128, 223, 172),
        Color.FromArgb(250, 204, 105),
        Color.FromArgb(165, 201, 255)
    };

            for (int i = 0; i < 4; i++)
            {
                Panel tarjeta = new Panel();
                tarjeta.BackColor = Color.FromArgb(41, 41, 128);

                Label titulo = new Label();
                titulo.Text = titulos[i];
                titulo.Font = new Font("Segoe UI", 11F);
                titulo.ForeColor = Color.FromArgb(183, 185, 221);
                titulo.AutoSize = true;
                titulo.Location = new Point(15, 10);

                Label valor = new Label();
                valor.Text = "0";
                valor.Font = new Font("Segoe UI", 23F, FontStyle.Bold);
                valor.ForeColor = colores[i];
                valor.AutoSize = true;
                valor.Location = new Point(12, 35);

                tarjeta.Controls.Add(titulo);
                tarjeta.Controls.Add(valor);

                tarjetasDonaciones[i] = tarjeta;
                valoresDonaciones[i] = valor;

                pnlGestionDonaciones.Controls.Add(tarjeta);
            }

            tarjetaRegistroDonacion.BackColor =
                Color.FromArgb(41, 41, 128);

            pnlGestionDonaciones.Controls.Add(tarjetaRegistroDonacion);

            Control[] campos =
            {
        lblDonante,
        cmbDonante,
        lblTipoDonacion,
        cmbTipoDonacion,
        lblMontoDonacion,
        nudMontoDonacion,
        lblFechaDonacion,
        dtpFechaDonacion,
        lblDescripcionDonacion,
        txtDescripcionDonacion,
        btnGuardarDonacion,
        btnLimpiarDonacion
    };

            foreach (Control campo in campos)
            {
                tarjetaRegistroDonacion.Controls.Add(campo);
            }

            lblRegistroDonacion.Text = "Registrar nueva donación";
            lblRegistroDonacion.Font =
                new Font("Segoe UI", 15F, FontStyle.Bold);

            lblRegistroDonacion.ForeColor = Color.White;
            lblRegistroDonacion.AutoSize = true;
            lblRegistroDonacion.Location = new Point(20, 12);

            tarjetaRegistroDonacion.Controls.Add(lblRegistroDonacion);

            ConfigurarCampoSolicitud(
                lblDonante, cmbDonante,
                "Donante *", 0, 0, 300);

            ConfigurarCampoSolicitud(
                lblTipoDonacion, cmbTipoDonacion,
                "Tipo de donación *", 0, 0, 300);

            ConfigurarCampoSolicitud(
                lblMontoDonacion, nudMontoDonacion,
                "Monto (Bs)", 0, 0, 300);

            ConfigurarCampoSolicitud(
                lblFechaDonacion, dtpFechaDonacion,
                "Fecha y hora", 0, 0, 300);

            ConfigurarCampoSolicitud(
                lblDescripcionDonacion, txtDescripcionDonacion,
                "Descripción de la donación", 0, 0, 500);

            cmbDonante.DropDownStyle = ComboBoxStyle.DropDownList;

            txtDescripcionDonacion.Multiline = true;
            txtDescripcionDonacion.MaxLength = 200;
            txtDescripcionDonacion.ScrollBars = ScrollBars.Vertical;

            nudMontoDonacion.DecimalPlaces = 2;
            nudMontoDonacion.ThousandsSeparator = true;

            ConfigurarBotonSolicitud(btnGuardarDonacion, true);
            ConfigurarBotonSolicitud(btnLimpiarDonacion, false);
            ConfigurarBotonSolicitud(btnActualizarDonaciones, true);
            ConfigurarBotonSolicitud(btnVolverDonaciones, false);

            btnGuardarDonacion.Text = "Guardar donación";
            btnVolverDonaciones.Text = "Volver al menú";

            lblContadorDonacion.Font = new Font("Segoe UI", 9F);
            lblContadorDonacion.ForeColor =
                Color.FromArgb(183, 185, 221);

            lblContadorDonacion.TextAlign =
                ContentAlignment.MiddleRight;

            lblContadorDonacion.Text =
                $"{txtDescripcionDonacion.TextLength} / 200";

            txtDescripcionDonacion.TextChanged += (s, e) =>
            {
                lblContadorDonacion.Text =
                    $"{txtDescripcionDonacion.TextLength} / 200";
            };

            tarjetaRegistroDonacion.Controls.Add(lblContadorDonacion);

            lblHistorialDonaciones.Text = "Historial de donaciones";
            lblHistorialDonaciones.Font =
                new Font("Segoe UI", 16F, FontStyle.Bold);

            lblHistorialDonaciones.ForeColor = Color.White;

            ConfigurarCampoSolicitud(
                lblBuscarDonacion, txtBuscarDonacion,
                "Buscar donación", 0, 0, 300);

            ConfigurarCampoSolicitud(
                lblFiltroDonacion, cmbFiltroDonacion,
                "Tipo de donación", 0, 0, 200);

            txtBuscarDonacion.PlaceholderText =
                "Nombre, teléfono o correo...";

            txtBuscarDonacion.MaxLength = 100;

            cmbFiltroDonacion.DropDownStyle =
                ComboBoxStyle.DropDownList;

            cmbFiltroDonacion.Items.AddRange(new object[]
            {
        "Todas",
        "Monetaria",
        "Material"
            });

            cmbFiltroDonacion.SelectedIndex = 0;

            lblPieDonaciones.Text = "HOMESAFE | Mishin Cine Café";
            lblPieDonaciones.Font = new Font("Segoe UI", 10F);
            lblPieDonaciones.ForeColor = Color.FromArgb(183, 185, 221);
            lblPieDonaciones.TextAlign = ContentAlignment.MiddleCenter;

            pnlGestionDonaciones.Controls.AddRange(new Control[]
            {
        lblMarcaDonaciones,
        lineaDonaciones,
        lblSubtituloDonaciones,
        lblHistorialDonaciones,
        lblBuscarDonacion,
        txtBuscarDonacion,
        lblFiltroDonacion,
        cmbFiltroDonacion,
        lblPieDonaciones
            });

            AplicarEstiloTabla(dgvDonaciones);
            dgvDonaciones.CellDoubleClick += AbrirDetalleDonacion;

            txtBuscarDonacion.TextChanged += (s, e) =>
                FiltrarDonaciones();

            cmbFiltroDonacion.SelectedIndexChanged += (s, e) =>
                FiltrarDonaciones();

            cmbTipoDonacion.SelectedIndexChanged += (s, e) =>
                ActualizarCamposDonacion();

            pnlGestionDonaciones.Resize += (s, e) =>
                DistribuirDonaciones();

            ActualizarCamposDonacion();
            DistribuirDonaciones();
        }
        private void DistribuirDonaciones()
        {
            int ancho = Math.Max(780, pnlGestionDonaciones.ClientSize.Width);
            int alto = Math.Max(900, pnlGestionDonaciones.ClientSize.Height);

            int margen = 30;
            int contenido = ancho - margen * 2;
            int separacion = 15;

            lblMarcaDonaciones.Location = new Point(30, 25);

            btnVolverDonaciones.SetBounds(
                ancho - 190, 25, 160, 40);

            lineaDonaciones.SetBounds(
                margen, 90, contenido, 1);

            lblTituloDonaciones.SetBounds(
                margen, 105, contenido, 45);

            lblSubtituloDonaciones.SetBounds(
                margen, 150, contenido, 25);

            int anchoTarjeta = (contenido - separacion * 3) / 4;

            for (int i = 0; i < 4; i++)
            {
                tarjetasDonaciones[i].SetBounds(
                    margen + i * (anchoTarjeta + separacion),
                    190, anchoTarjeta, 90);
            }

            bool pantallaAmplia = contenido >= 1050;

            int altoRegistro = pantallaAmplia ? 250 : 320;

            tarjetaRegistroDonacion.SetBounds(
                margen, 295, contenido, altoRegistro);

            int columnas = pantallaAmplia ? 4 : 2;
            int anchoCampo = (contenido - 40 -
                (columnas - 1) * 20) / columnas;

            Label[] etiquetas =
            {
        lblDonante,
        lblTipoDonacion,
        lblMontoDonacion,
        lblFechaDonacion
    };

            Control[] campos =
            {
        cmbDonante,
        cmbTipoDonacion,
        nudMontoDonacion,
        dtpFechaDonacion
    };

            for (int i = 0; i < 4; i++)
            {
                int x = 20 + (i % columnas) * (anchoCampo + 20);
                int y = 50 + (i / columnas) * 70;

                etiquetas[i].SetBounds(x, y, anchoCampo, 24);
                campos[i].SetBounds(x, y + 26, anchoCampo, 30);
            }

            int yDescripcion = pantallaAmplia ? 115 : 185;

            lblDescripcionDonacion.SetBounds(
                20, yDescripcion, contenido - 40, 24);

            txtDescripcionDonacion.SetBounds(
                20, yDescripcion + 26, contenido - 40, 45);

            lblContadorDonacion.SetBounds(
                20, yDescripcion + 72, 150, 20);

            btnGuardarDonacion.SetBounds(
                contenido - 200, altoRegistro - 50, 180, 36);

            btnLimpiarDonacion.SetBounds(
                contenido - 330, altoRegistro - 50, 115, 36);

            int yHistorial = tarjetaRegistroDonacion.Bottom + 15;

            lblHistorialDonaciones.SetBounds(
                margen, yHistorial, contenido, 35);

            int anchoBusqueda = contenido - 390;

            lblBuscarDonacion.SetBounds(
                margen, yHistorial + 40, anchoBusqueda, 25);

            txtBuscarDonacion.SetBounds(
                margen, yHistorial + 67, anchoBusqueda, 30);

            lblFiltroDonacion.SetBounds(
                margen + anchoBusqueda + 20,
                yHistorial + 40, 210, 25);

            cmbFiltroDonacion.SetBounds(
                margen + anchoBusqueda + 20,
                yHistorial + 67, 210, 30);

            btnActualizarDonaciones.SetBounds(
                ancho - 170, yHistorial + 62, 140, 40);

            int yTabla = yHistorial + 115;

            int altoTabla = Math.Max(150, alto - yTabla - 50);

            dgvDonaciones.SetBounds(
                margen, yTabla, contenido, altoTabla);

            lblPieDonaciones.SetBounds(
                0, dgvDonaciones.Bottom + 15, ancho, 25);

            pnlGestionDonaciones.AutoScrollMinSize =
                new Size(780, lblPieDonaciones.Bottom + 5);
        }
        private void ActualizarCamposDonacion()
        {
            string tipo =
                cmbTipoDonacion.SelectedItem?.ToString() ?? "";

            bool monetaria = tipo == "Monetaria";

            nudMontoDonacion.Enabled = monetaria;

            if (!monetaria)
            {
                nudMontoDonacion.Value = 0;
            }

            lblDescripcionDonacion.Text = tipo == "Material"
                ? "Descripción de la donación *"
                : "Descripción de la donación";
        }
        private void ActualizarContadoresDonaciones()
        {
            if (valoresDonaciones[0] == null)
                return;

            if (dgvDonaciones.DataSource is not DataTable tabla)
                return;

            int monetarias = 0;
            int materiales = 0;
            decimal totalDinero = 0;

            foreach (DataRow fila in tabla.Rows)
            {
                string tipo = fila["Tipo"].ToString() ?? "";

                if (tipo == "Monetaria")
                {
                    monetarias++;

                    if (fila["Monto"] != DBNull.Value)
                    {
                        totalDinero += Convert.ToDecimal(fila["Monto"]);
                    }
                }
                else if (tipo == "Material")
                {
                    materiales++;
                }
            }

            valoresDonaciones[0].Text = tabla.Rows.Count.ToString();
            valoresDonaciones[1].Text = $"{totalDinero:N2} Bs";
            valoresDonaciones[2].Text = monetarias.ToString();
            valoresDonaciones[3].Text = materiales.ToString();
        }
        private void FiltrarDonaciones()
        {
            if (dgvDonaciones.DataSource is not DataTable tabla)
                return;

            string busqueda = txtBuscarDonacion.Text.Trim();

            string tipo =
                cmbFiltroDonacion.SelectedItem?.ToString() ?? "Todas";

            string textoSeguro = PrepararBusqueda(busqueda);

            string filtro = "";

            if (!string.IsNullOrWhiteSpace(busqueda))
            {
                filtro =
                    $"(Donante LIKE '%{textoSeguro}%' " +
                    $"OR Telefono LIKE '%{textoSeguro}%' " +
                    $"OR Correo LIKE '%{textoSeguro}%')";
            }

            if (tipo != "Todas")
            {
                if (filtro != "")
                    filtro += " AND ";

                filtro += $"Tipo = '{tipo}'";
            }

            tabla.DefaultView.RowFilter = filtro;
            tabla.DefaultView.Sort = "ID ASC";

            dgvDonaciones.ClearSelection();
        }


        private async void AbrirDetalleDonacion(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.RowIndex >= dgvDonaciones.Rows.Count)
                return;

            if (dgvDonaciones.Rows[e.RowIndex].DataBoundItem is not DataRowView fila)
                return;

            if (!IniciarOperacion())
                return;

            try
            {
                int id = Convert.ToInt32(fila["ID"]);
                DataTable tabla;

                using (SqlConnection conexion = Conexion.ObtenerConexion())
                {
                    string consulta = @"
                        SELECT d.id_donacion AS ID, don.nombre AS Donante,
                               don.telefono AS Telefono, don.email AS Correo,
                               d.tipo_donacion AS Tipo, d.monto AS Monto,
                               d.fecha_hora AS Fecha, d.descripcion AS Descripcion
                        FROM DONACION d
                        INNER JOIN DONADOR don ON d.id_donador = don.id_donador
                        WHERE d.id_donacion = @id";

                    using (SqlCommand comando = new SqlCommand(consulta, conexion))
                    {
                        comando.Parameters.Add("@id", SqlDbType.Int).Value = id;
                        tabla = await LeerTabla(comando);
                    }
                }

                if (IsDisposed || Disposing)
                    return;

                if (tabla.Rows.Count == 0)
                {
                    MessageBox.Show("No se encontró la donación.", "HOMESAFE",
                        MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                MostrarDetalleDonacion(tabla.Rows[0]);
            }
            catch (Exception ex)
            {
                if (!IsDisposed && !Disposing)
                    MessageBox.Show("Error al consultar la donación:\n" + MensajeError(ex),
                        "HOMESAFE", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                if (!IsDisposed && !Disposing)
                    FinalizarOperacion();
            }
        }

        private void MostrarDetalleDonacion(DataRow datos)
        {
            using (Form ventana = new Form())
            {
                ventana.Text = "HOMESAFE - Detalles de donación";
                ventana.ClientSize = new Size(780, 630);
                ventana.StartPosition = FormStartPosition.CenterParent;
                ventana.FormBorderStyle = FormBorderStyle.FixedDialog;
                ventana.MaximizeBox = false;
                ventana.MinimizeBox = false;
                ventana.ShowInTaskbar = false;
                ventana.BackColor = Color.MidnightBlue;
                ventana.ForeColor = Color.White;
                ventana.AutoScroll = true;
                ventana.AutoScaleMode = AutoScaleMode.Font;

                Label marca = new Label();
                marca.Text = "HOMESAFE";
                marca.Font = new Font("Segoe UI", 22F, FontStyle.Bold);
                marca.AutoSize = true;
                marca.Location = new Point(25, 20);

                Panel linea = new Panel();
                linea.BackColor = Color.FromArgb(72, 72, 149);
                linea.SetBounds(25, 70, 730, 1);

                Label titulo = new Label();
                titulo.Text = "Detalles de donación";
                titulo.Font = new Font("Segoe UI", 24F, FontStyle.Bold);
                titulo.AutoSize = true;
                titulo.Location = new Point(25, 85);

                Label identificador = new Label();
                identificador.Text = $"Donación #{datos["ID"]}";
                identificador.Font = new Font("Segoe UI", 11F);
                identificador.ForeColor = Color.FromArgb(183, 185, 221);
                identificador.AutoSize = true;
                identificador.Location = new Point(28, 135);

                Panel tarjeta = new Panel();
                tarjeta.BackColor = Color.FromArgb(41, 41, 128);
                tarjeta.SetBounds(25, 170, 730, 365);

                AgregarCampoDetalle(tarjeta, "Nombre del donante",
                    ObtenerDatoDetalle(datos, "Donante"), 20, 15, 690);
                AgregarCampoDetalle(tarjeta, "Teléfono",
                    ObtenerDatoDetalle(datos, "Telefono"), 20, 80, 330);
                AgregarCampoDetalle(tarjeta, "Correo electrónico",
                    ObtenerDatoDetalle(datos, "Correo"), 370, 80, 340);

                string tipo = ObtenerDatoDetalle(datos, "Tipo");
                TextBox campoTipo = AgregarCampoDetalle(tarjeta, "Tipo de donación",
                    tipo, 20, 145, 210);

                if (tipo == "Monetaria")
                {
                    campoTipo.BackColor = Color.FromArgb(212, 237, 218);
                    campoTipo.ForeColor = Color.FromArgb(21, 100, 55);
                }
                else if (tipo == "Material")
                {
                    campoTipo.BackColor = Color.FromArgb(219, 234, 254);
                    campoTipo.ForeColor = Color.FromArgb(30, 64, 175);
                }

                string monto = tipo == "Material" ? "No aplica" :
                    datos.IsNull("Monto") ? "No registrado" :
                    $"{Convert.ToDecimal(datos["Monto"]):N2} Bs";

                AgregarCampoDetalle(tarjeta, "Monto", monto, 250, 145, 200);
                AgregarCampoDetalle(tarjeta, "Fecha y hora",
                    ObtenerDatoDetalle(datos, "Fecha"), 470, 145, 240);

                string descripcion = datos["Descripcion"].ToString() ?? "";
                AgregarCampoDetalle(tarjeta, "Descripción de la donación",
                    string.IsNullOrWhiteSpace(descripcion) ? "Sin descripción." : descripcion,
                    20, 215, 690, 100);

                Button cerrar = new Button();
                cerrar.Text = "Cerrar";
                cerrar.SetBounds(595, 550, 160, 40);
                ConfigurarBotonSolicitud(cerrar, true);
                cerrar.DialogResult = DialogResult.Cancel;
                ventana.CancelButton = cerrar;

                Label pie = new Label();
                pie.Text = "HOMESAFE | Mishin Cine Café";
                pie.Font = new Font("Segoe UI", 10F);
                pie.ForeColor = Color.FromArgb(183, 185, 221);
                pie.TextAlign = ContentAlignment.MiddleCenter;
                pie.SetBounds(25, 600, 730, 25);

                ventana.Controls.AddRange(new Control[]
                {
                    marca, linea, titulo, identificador, tarjeta, cerrar, pie
                });
                ventana.ActiveControl = cerrar;
                ventana.ShowDialog(this);
            }
        }

        private async void AbrirDetalleSolicitud(
    object? sender, DataGridViewCellEventArgs e)
        {
            if (!IniciarOperacion())
                return;

            try
            {
                if (e.RowIndex < 0)
                    return;

                DataGridViewRow fila =
                    dgvHistorialSolicitudes.Rows[e.RowIndex];

                int idSolicitud = Convert.ToInt32(
                    fila.Cells["id_solicitud"].Value);

                try
                {
                    DataTable tabla = new DataTable();

                    using (SqlConnection conexion = Conexion.ObtenerConexion())
                    {
                        string consulta = @"
                    SELECT
                        id_solicitud,
                        nombre_solicitante,
                        telefono,
                        correo,
                        tipo_solicitud,
                        fecha_solicitud,
                        estado,
                        descripcion,
                        observacion_admin,
                        fecha_respuesta
                    FROM SOLICITUD
                    WHERE id_solicitud = @id";

                        using (SqlCommand comando =
                            new SqlCommand(consulta, conexion))
                        {
                            comando.Parameters.Add("@id", SqlDbType.Int)
                                .Value = idSolicitud;

                            tabla = await LeerTabla(comando);
                        }
                    }

                    if (tabla.Rows.Count == 0)
                    {
                        MessageBox.Show(
                            "No se encontró la solicitud.",
                            "HOMESAFE",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);

                        return;
                    }

                    MostrarDetalleSolicitud(tabla.Rows[0]);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        "Error al consultar la solicitud:\n" + MensajeError(ex),
                        "HOMESAFE",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
            finally
            {
                FinalizarOperacion();
            }
        }


        private void DiseñarHistorial()
        {
            pnlHistorialSolicitudes.BackColor = Color.MidnightBlue;
            pnlHistorialSolicitudes.AutoScroll = true;

            lblMarcaHistorial.Text = "HOMESAFE";
            lblMarcaHistorial.Font = new Font("Segoe UI", 22F, FontStyle.Bold);
            lblMarcaHistorial.ForeColor = Color.White;
            lblMarcaHistorial.AutoSize = true;

            lineaHistorial.BackColor = Color.FromArgb(72, 72, 149);

            lblTituloHistorial.Text = "Historial de solicitudes";
            lblTituloHistorial.Font = new Font("Segoe UI", 24F, FontStyle.Bold);
            lblTituloHistorial.ForeColor = Color.White;

            lblSubtituloHistorial.Text =
    "Consulta y administra las solicitudes del albergue. " +
    "Haz doble clic en un registro para ver sus detalles.";

            lblSubtituloHistorial.Font = new Font("Segoe UI", 11F);
            lblSubtituloHistorial.ForeColor = Color.FromArgb(183, 185, 221);

            string[] titulos =
            {
        "Total de solicitudes",
        "Pendientes",
        "Aprobadas",
        "Rechazadas"
    };

            Color[] colores =
            {
        Color.White,
        Color.FromArgb(250, 204, 105),
        Color.FromArgb(128, 223, 172),
        Color.FromArgb(255, 146, 146)
    };

            for (int i = 0; i < 4; i++)
            {
                Panel tarjeta = new Panel();
                tarjeta.BackColor = Color.FromArgb(41, 41, 128);

                Label titulo = new Label();
                titulo.Text = titulos[i];
                titulo.Font = new Font("Segoe UI", 11F);
                titulo.ForeColor = Color.FromArgb(183, 185, 221);
                titulo.AutoSize = true;
                titulo.Location = new Point(15, 10);

                Label valor = new Label();
                valor.Text = "0";
                valor.Font = new Font("Segoe UI", 26F, FontStyle.Bold);
                valor.ForeColor = colores[i];
                valor.AutoSize = true;
                valor.Location = new Point(12, 35);

                tarjeta.Controls.Add(titulo);
                tarjeta.Controls.Add(valor);

                tarjetasHistorial[i] = tarjeta;
                valoresHistorial[i] = valor;

                pnlHistorialSolicitudes.Controls.Add(tarjeta);
            }

            ConfigurarCampoSolicitud(
                lblBuscarSolicitud, txtBuscarSolicitud,
                "Buscar solicitud", 0, 0, 300);

            ConfigurarCampoSolicitud(
                lblFiltroEstado, cmbFiltroEstado,
                "Estado de solicitud", 0, 0, 200);

            ConfigurarCampoSolicitud(
                lblObservacionAdmin, txtObservacionAdmin,
                "Observación del administrador", 0, 0, 500);

            txtBuscarSolicitud.Multiline = false;
            txtBuscarSolicitud.MaxLength = 100;

            txtObservacionAdmin.Multiline = true;
            txtObservacionAdmin.MaxLength = 250;
            txtObservacionAdmin.ScrollBars = ScrollBars.Vertical;

            ConfigurarBotonSolicitud(btnActualizarHistorial, true);
            ConfigurarBotonSolicitud(btnVolverHistorial, false);
            ConfigurarBotonSolicitud(btnAprobarSolicitud, true);
            ConfigurarBotonSolicitud(btnRechazarSolicitud, true);

            btnAprobarSolicitud.BackColor = Color.FromArgb(35, 123, 80);
            btnAprobarSolicitud.FlatAppearance.MouseOverBackColor =
                Color.FromArgb(45, 150, 100);

            btnRechazarSolicitud.BackColor = Color.FromArgb(163, 50, 66);
            btnRechazarSolicitud.FlatAppearance.MouseOverBackColor =
                Color.FromArgb(190, 65, 80);

            lblContadorObservacion.Font = new Font("Segoe UI", 9F);
            lblContadorObservacion.ForeColor = Color.FromArgb(183, 185, 221);
            lblContadorObservacion.TextAlign = ContentAlignment.MiddleRight;
            lblContadorObservacion.Text =
                $"{txtObservacionAdmin.TextLength} / 250 caracteres";

            txtObservacionAdmin.TextChanged += (s, e) =>
            {
                lblContadorObservacion.Text =
                    $"{txtObservacionAdmin.TextLength} / 250 caracteres";
            };

            lblPieHistorial.Text = "HOMESAFE | Mishin Cine Café";
            lblPieHistorial.Font = new Font("Segoe UI", 10F);
            lblPieHistorial.ForeColor = Color.FromArgb(183, 185, 221);
            lblPieHistorial.TextAlign = ContentAlignment.MiddleCenter;

            pnlHistorialSolicitudes.Controls.Add(lblMarcaHistorial);
            pnlHistorialSolicitudes.Controls.Add(lineaHistorial);
            pnlHistorialSolicitudes.Controls.Add(lblSubtituloHistorial);
            pnlHistorialSolicitudes.Controls.Add(lblContadorObservacion);
            pnlHistorialSolicitudes.Controls.Add(lblPieHistorial);

            AplicarEstiloTabla(dgvHistorialSolicitudes);

            dgvHistorialSolicitudes.CellFormatting += ColorearEstadoHistorial;
            dgvHistorialSolicitudes.CellDoubleClick += AbrirDetalleSolicitud;

            dgvHistorialSolicitudes.SelectionChanged += (s, e) =>
            {
                txtObservacionAdmin.Clear();
                ActualizarBotonesHistorial();
            };

            pnlHistorialSolicitudes.Resize += (s, e) =>
                DistribuirHistorial();

            DistribuirHistorial();
            ActualizarBotonesHistorial();
        }

        private void MostrarDetalleSolicitud(DataRow datos)
        {
            using (Form ventana = new Form())
            {
                ventana.Text = "HOMESAFE - Detalles de solicitud";
                ventana.ClientSize = new Size(780, 710);
                ventana.StartPosition = FormStartPosition.CenterParent;
                ventana.FormBorderStyle = FormBorderStyle.FixedDialog;
                ventana.MaximizeBox = false;
                ventana.MinimizeBox = false;
                ventana.ShowInTaskbar = false;
                ventana.BackColor = Color.MidnightBlue;
                ventana.ForeColor = Color.White;
                ventana.AutoScroll = true;

                Label marca = new Label();
                marca.Text = "HOMESAFE";
                marca.Font = new Font("Segoe UI", 22F, FontStyle.Bold);
                marca.AutoSize = true;
                marca.Location = new Point(25, 20);

                Panel linea = new Panel();
                linea.BackColor = Color.FromArgb(72, 72, 149);
                linea.SetBounds(25, 70, 730, 1);

                Label titulo = new Label();
                titulo.Text = "Detalles de solicitud";
                titulo.Font = new Font("Segoe UI", 24F, FontStyle.Bold);
                titulo.AutoSize = true;
                titulo.Location = new Point(25, 85);

                Label identificador = new Label();
                identificador.Text =
                    $"Solicitud #{datos["id_solicitud"]}";

                identificador.Font = new Font("Segoe UI", 11F);
                identificador.ForeColor = Color.FromArgb(183, 185, 221);
                identificador.AutoSize = true;
                identificador.Location = new Point(28, 135);

                Panel tarjeta = new Panel();
                tarjeta.BackColor = Color.FromArgb(41, 41, 128);
                tarjeta.SetBounds(25, 170, 730, 445);

                AgregarCampoDetalle(
                    tarjeta, "Nombre completo",
                    ObtenerDatoDetalle(datos, "nombre_solicitante"),
                    20, 15, 690);

                AgregarCampoDetalle(
                    tarjeta, "Teléfono",
                    ObtenerDatoDetalle(datos, "telefono"),
                    20, 80, 330);

                AgregarCampoDetalle(
                    tarjeta, "Correo electrónico",
                    ObtenerDatoDetalle(datos, "correo"),
                    370, 80, 340);

                AgregarCampoDetalle(
                    tarjeta, "Tipo de solicitud",
                    ObtenerDatoDetalle(datos, "tipo_solicitud"),
                    20, 145, 220);

                AgregarCampoDetalle(
                    tarjeta, "Fecha de solicitud",
                    ObtenerDatoDetalle(datos, "fecha_solicitud"),
                    260, 145, 230);

                TextBox campoEstado = AgregarCampoDetalle(
                    tarjeta, "Estado",
                    ObtenerDatoDetalle(datos, "estado"),
                    510, 145, 200);

                switch (campoEstado.Text)
                {
                    case "Pendiente":
                        campoEstado.BackColor =
                            Color.FromArgb(255, 243, 205);

                        campoEstado.ForeColor =
                            Color.FromArgb(133, 100, 4);
                        break;

                    case "Aprobada":
                        campoEstado.BackColor =
                            Color.FromArgb(212, 237, 218);

                        campoEstado.ForeColor =
                            Color.FromArgb(21, 100, 55);
                        break;

                    case "Rechazada":
                        campoEstado.BackColor =
                            Color.FromArgb(248, 215, 218);

                        campoEstado.ForeColor =
                            Color.FromArgb(150, 35, 45);
                        break;
                }

                AgregarCampoDetalle(
                    tarjeta, "Descripción de la solicitud",
                    ObtenerDatoDetalle(datos, "descripcion"),
                    20, 210, 690, 65);

                AgregarCampoDetalle(
                    tarjeta, "Observación del administrador",
                    ObtenerDatoDetalle(datos, "observacion_admin"),
                    20, 310, 690, 65);

                Label fechaRespuesta = new Label();
                fechaRespuesta.Text =
                    "Fecha de respuesta: " +
                    ObtenerDatoDetalle(datos, "fecha_respuesta");

                fechaRespuesta.Font = new Font("Segoe UI", 10F);
                fechaRespuesta.ForeColor =
                    Color.FromArgb(183, 185, 221);

                fechaRespuesta.AutoSize = true;
                fechaRespuesta.Location = new Point(20, 415);

                tarjeta.Controls.Add(fechaRespuesta);

                Button cerrar = new Button();
                cerrar.Text = "Cerrar";
                cerrar.SetBounds(595, 630, 160, 40);

                ConfigurarBotonSolicitud(cerrar, true);

                cerrar.DialogResult = DialogResult.Cancel;

                ventana.CancelButton = cerrar;

                Label pie = new Label();
                pie.Text = "HOMESAFE | Mishin Cine Café";
                pie.Font = new Font("Segoe UI", 10F);
                pie.ForeColor = Color.FromArgb(183, 185, 221);
                pie.TextAlign = ContentAlignment.MiddleCenter;
                pie.SetBounds(25, 680, 730, 25);

                ventana.Controls.Add(marca);
                ventana.Controls.Add(linea);
                ventana.Controls.Add(titulo);
                ventana.Controls.Add(identificador);
                ventana.Controls.Add(tarjeta);
                ventana.Controls.Add(cerrar);
                ventana.Controls.Add(pie);

                ventana.ActiveControl = cerrar;
                ventana.ShowDialog(this);
            }
        }
        private TextBox AgregarCampoDetalle(
    Panel panel,
    string titulo,
    string valor,
    int x,
    int y,
    int ancho,
    int alto = 30)
        {
            Label etiqueta = new Label();
            etiqueta.Text = titulo;
            etiqueta.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            etiqueta.ForeColor = Color.White;
            etiqueta.SetBounds(x, y, ancho, 23);

            TextBox campo = new TextBox();
            campo.Text = valor;
            campo.Font = new Font("Segoe UI", 11F);
            campo.BackColor = Color.White;
            campo.ForeColor = Color.FromArgb(35, 35, 65);
            campo.BorderStyle = BorderStyle.FixedSingle;
            campo.ReadOnly = true;
            campo.Multiline = alto > 30;

            if (campo.Multiline)
            {
                campo.ScrollBars = ScrollBars.Vertical;
                campo.WordWrap = true;
            }

            campo.SetBounds(x, y + 25, ancho, alto);

            panel.Controls.Add(etiqueta);
            panel.Controls.Add(campo);

            return campo;
        }
        private string ObtenerDatoDetalle(DataRow datos, string columna)
        {
            if (datos.IsNull(columna) ||
                string.IsNullOrWhiteSpace(datos[columna].ToString()))
            {
                switch (columna)
                {
                    case "descripcion":
                        return "Sin descripción.";

                    case "observacion_admin":
                        return "Sin observaciones.";

                    case "fecha_respuesta":
                        return "Sin respuesta registrada.";

                    default:
                        return "No registrado";
                }
            }

            if (datos[columna] is DateTime fecha)
            {
                return fecha.ToString("dd/MM/yyyy HH:mm");
            }

            return datos[columna].ToString() ?? "No registrado";
        }

        private void DistribuirHistorial()
        {
            int ancho = Math.Max(780, pnlHistorialSolicitudes.ClientSize.Width);
            int alto = Math.Max(730, pnlHistorialSolicitudes.ClientSize.Height);

            int margen = 30;
            int contenido = ancho - margen * 2;
            int separacion = 15;

            lblMarcaHistorial.Location = new Point(30, 25);

            btnVolverHistorial.SetBounds(
                ancho - 190, 25, 160, 40);

            lineaHistorial.SetBounds(
                margen, 90, contenido, 1);

            lblTituloHistorial.SetBounds(
                margen, 105, contenido, 45);

            lblSubtituloHistorial.SetBounds(
                margen, 150, contenido, 25);

            int anchoTarjeta = (contenido - separacion * 3) / 4;

            for (int i = 0; i < 4; i++)
            {
                tarjetasHistorial[i].SetBounds(
                    margen + i * (anchoTarjeta + separacion),
                    195,
                    anchoTarjeta,
                    95);
            }

            int anchoBusqueda = contenido - 390;

            lblBuscarSolicitud.SetBounds(
                margen, 310, anchoBusqueda, 25);

            txtBuscarSolicitud.SetBounds(
                margen, 340, anchoBusqueda, 30);

            lblFiltroEstado.SetBounds(
                margen + anchoBusqueda + 20,
                310, 210, 25);

            cmbFiltroEstado.SetBounds(
                margen + anchoBusqueda + 20,
                340, 210, 30);

            btnActualizarHistorial.SetBounds(
                ancho - 170, 335, 140, 40);

            int altoTabla = Math.Max(160, alto - 625);

            dgvHistorialSolicitudes.SetBounds(
                margen, 390, contenido, altoTabla);

            int yObservacion = dgvHistorialSolicitudes.Bottom + 15;

            lblObservacionAdmin.SetBounds(
                margen, yObservacion, contenido, 25);

            txtObservacionAdmin.SetBounds(
                margen, yObservacion + 30, contenido, 55);

            lblContadorObservacion.SetBounds(
                margen, yObservacion + 88, contenido, 20);

            btnRechazarSolicitud.SetBounds(
                ancho - 350, yObservacion + 115, 150, 40);

            btnAprobarSolicitud.SetBounds(
                ancho - 180, yObservacion + 115, 150, 40);

            lblPieHistorial.SetBounds(
                0, yObservacion + 170, ancho, 25);

            pnlHistorialSolicitudes.AutoScrollMinSize =
                new Size(780, lblPieHistorial.Bottom + 10);
        }
        private void ActualizarBotonesHistorial()
        {
            bool pendiente = false;

            if (dgvHistorialSolicitudes.SelectedRows.Count > 0 &&
                dgvHistorialSolicitudes.Columns.Contains("estado"))
            {
                string estado = dgvHistorialSolicitudes
                    .SelectedRows[0]
                    .Cells["estado"]
                    .Value?.ToString() ?? "";

                pendiente = estado == "Pendiente";
            }

            btnAprobarSolicitud.Enabled = pendiente;
            btnRechazarSolicitud.Enabled = pendiente;
            txtObservacionAdmin.Enabled = pendiente;
        }
        private void ActualizarContadoresHistorial()
        {
            if (valoresHistorial[0] == null)
                return;

            if (dgvHistorialSolicitudes.DataSource is not DataTable tabla)
                return;

            int pendientes = 0;
            int aprobadas = 0;
            int rechazadas = 0;

            foreach (DataRow fila in tabla.Rows)
            {
                string estado = fila["estado"].ToString() ?? "";

                switch (estado)
                {
                    case "Pendiente":
                        pendientes++;
                        break;

                    case "Aprobada":
                        aprobadas++;
                        break;

                    case "Rechazada":
                        rechazadas++;
                        break;
                }
            }

            valoresHistorial[0].Text = tabla.Rows.Count.ToString();
            valoresHistorial[1].Text = pendientes.ToString();
            valoresHistorial[2].Text = aprobadas.ToString();
            valoresHistorial[3].Text = rechazadas.ToString();
        }

        private void DiseñarNuevaSolicitud()
        {
            pnlNuevaSolicitud.BackColor = Color.MidnightBlue;
            pnlNuevaSolicitud.AutoScroll = true;

            tarjetaNuevaSolicitud.Size = new Size(760, 560);
            tarjetaNuevaSolicitud.BackColor = Color.FromArgb(41, 41, 128);

            pnlNuevaSolicitud.Controls.Add(tarjetaNuevaSolicitud);

            Control[] controles =
            {
        lblNuevaSolicitud,
        lblNombreSolicitante,
        txtNombreSolicitante,
        lblTelefono,
        txtTelefonoSolicitante,
        lblCorreo,
        txtCorreoSolicitante,
        lblSolicitud,
        cmbTipoSolicitud,
        lblFechaSolicitud,
        dtpFechaSolicitud,
        lblDescripcionSolicitud,
        txtDescripcionSolicitud,
        btnGuardarSolicitud,
        btnLimpiarSolicitud
    };

            foreach (Control control in controles)
            {
                tarjetaNuevaSolicitud.Controls.Add(control);
            }

            lblMarcaSolicitud.Text = "HOMESAFE";
            lblMarcaSolicitud.Font = new Font("Segoe UI", 22F, FontStyle.Bold);
            lblMarcaSolicitud.ForeColor = Color.White;
            lblMarcaSolicitud.AutoSize = true;
            lblMarcaSolicitud.Location = new Point(30, 25);

            lineaSolicitud.BackColor = Color.FromArgb(72, 72, 149);

            lblNuevaSolicitud.Text = "Nueva solicitud";
            lblNuevaSolicitud.Font = new Font("Segoe UI", 24F, FontStyle.Bold);
            lblNuevaSolicitud.SetBounds(30, 20, 700, 45);

            lblSubtituloSolicitud.Text =
                "Complete la información para registrar una solicitud.";

            lblSubtituloSolicitud.Font = new Font("Segoe UI", 11F);
            lblSubtituloSolicitud.ForeColor = Color.FromArgb(183, 185, 221);
            lblSubtituloSolicitud.SetBounds(30, 65, 700, 25);

            lblSeccionSolicitante.Text = "Información del solicitante";
            lblSeccionSolicitante.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            lblSeccionSolicitante.ForeColor = Color.White;
            lblSeccionSolicitante.SetBounds(30, 105, 700, 28);

            ConfigurarCampoSolicitud(
                lblNombreSolicitante, txtNombreSolicitante,
                "Nombre completo *", 30, 145, 700);

            ConfigurarCampoSolicitud(
                lblTelefono, txtTelefonoSolicitante,
                "Teléfono", 30, 215, 335);

            ConfigurarCampoSolicitud(
                lblCorreo, txtCorreoSolicitante,
                "Correo electrónico", 395, 215, 335);

            lblSeccionSolicitud.Text = "Información de la solicitud";
            lblSeccionSolicitud.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            lblSeccionSolicitud.ForeColor = Color.White;
            lblSeccionSolicitud.SetBounds(30, 285, 700, 28);

            ConfigurarCampoSolicitud(
                lblSolicitud, cmbTipoSolicitud,
                "Tipo de solicitud *", 30, 325, 335);

            ConfigurarCampoSolicitud(
                lblFechaSolicitud, dtpFechaSolicitud,
                "Fecha de solicitud", 395, 325, 335);

            ConfigurarCampoSolicitud(
                lblDescripcionSolicitud, txtDescripcionSolicitud,
                "Descripción de la solicitud", 30, 395, 700);

            txtDescripcionSolicitud.Multiline = true;
            txtDescripcionSolicitud.Height = 55;
            txtDescripcionSolicitud.ScrollBars = ScrollBars.Vertical;
            txtDescripcionSolicitud.MaxLength = 250;

            txtNombreSolicitante.MaxLength = 100;
            txtTelefonoSolicitante.MaxLength = 20;
            txtCorreoSolicitante.MaxLength = 100;

            txtNombreSolicitante.Multiline = false;
            txtTelefonoSolicitante.Multiline = false;
            txtCorreoSolicitante.Multiline = false;

            dtpFechaSolicitud.Format = DateTimePickerFormat.Custom;
            dtpFechaSolicitud.CustomFormat = "dd/MM/yyyy";

            lblContadorDescripcion.Font = new Font("Segoe UI", 9F);
            lblContadorDescripcion.ForeColor = Color.FromArgb(183, 185, 221);
            lblContadorDescripcion.TextAlign = ContentAlignment.MiddleRight;
            lblContadorDescripcion.SetBounds(570, 478, 160, 20);

            lblContadorDescripcion.Text =
                $"{txtDescripcionSolicitud.TextLength} / 250";

            txtDescripcionSolicitud.TextChanged += (s, e) =>
            {
                lblContadorDescripcion.Text =
                    $"{txtDescripcionSolicitud.TextLength} / 250";
            };

            lblCamposObligatorios.Text = "* Campos obligatorios";
            lblCamposObligatorios.Font = new Font("Segoe UI", 9F);
            lblCamposObligatorios.ForeColor = Color.FromArgb(183, 185, 221);
            lblCamposObligatorios.SetBounds(30, 478, 300, 20);

            ConfigurarBotonSolicitud(btnGuardarSolicitud, true);
            ConfigurarBotonSolicitud(btnLimpiarSolicitud, false);
            ConfigurarBotonSolicitud(btnVolverMenu, false);

            btnGuardarSolicitud.Text = "Guardar solicitud";
            btnGuardarSolicitud.SetBounds(550, 510, 180, 36);

            btnLimpiarSolicitud.SetBounds(425, 510, 110, 36);

            btnVolverMenu.Text = "Volver al menú";
            btnVolverMenu.Size = new Size(160, 40);

            lblPieSolicitud.Text = "HOMESAFE | Mishin Cine Café";
            lblPieSolicitud.Font = new Font("Segoe UI", 10F);
            lblPieSolicitud.ForeColor = Color.FromArgb(183, 185, 221);
            lblPieSolicitud.TextAlign = ContentAlignment.MiddleCenter;

            tarjetaNuevaSolicitud.Controls.Add(lblSubtituloSolicitud);
            tarjetaNuevaSolicitud.Controls.Add(lblSeccionSolicitante);
            tarjetaNuevaSolicitud.Controls.Add(lblSeccionSolicitud);
            tarjetaNuevaSolicitud.Controls.Add(lblContadorDescripcion);
            tarjetaNuevaSolicitud.Controls.Add(lblCamposObligatorios);

            pnlNuevaSolicitud.Controls.Add(lblMarcaSolicitud);
            pnlNuevaSolicitud.Controls.Add(lineaSolicitud);
            pnlNuevaSolicitud.Controls.Add(lblPieSolicitud);

            txtNombreSolicitante.TabIndex = 0;
            txtTelefonoSolicitante.TabIndex = 1;
            txtCorreoSolicitante.TabIndex = 2;
            cmbTipoSolicitud.TabIndex = 3;
            dtpFechaSolicitud.TabIndex = 4;
            txtDescripcionSolicitud.TabIndex = 5;
            btnGuardarSolicitud.TabIndex = 6;
            btnLimpiarSolicitud.TabIndex = 7;

            pnlNuevaSolicitud.Resize += (s, e) =>
                CentrarNuevaSolicitud();

            CentrarNuevaSolicitud();
        }

        private void ConfigurarCampoSolicitud(
    Label etiqueta, Control campo,
    string texto, int x, int y, int ancho)
        {
            etiqueta.Text = texto;
            etiqueta.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            etiqueta.ForeColor = Color.White;
            etiqueta.AutoSize = false;
            etiqueta.SetBounds(x, y, ancho, 24);

            campo.Font = new Font("Segoe UI", 12F);
            campo.BackColor = Color.White;
            campo.ForeColor = Color.FromArgb(35, 35, 65);
            campo.SetBounds(x, y + 27, ancho, 30);

            if (campo is TextBox caja)
            {
                caja.BorderStyle = BorderStyle.FixedSingle;
            }

            if (campo is ComboBox combo)
            {
                combo.FlatStyle = FlatStyle.Flat;
            }
        }

        private void ConfigurarBotonSolicitud(
            Button boton, bool principal)
        {
            boton.FlatStyle = FlatStyle.Flat;
            boton.FlatAppearance.BorderSize = principal ? 0 : 1;

            boton.FlatAppearance.BorderColor =
                Color.FromArgb(100, 100, 170);

            boton.BackColor = principal
                ? Color.FromArgb(65, 65, 165)
                : Color.FromArgb(41, 41, 128);

            boton.FlatAppearance.MouseOverBackColor =
                Color.FromArgb(85, 85, 190);

            boton.ForeColor = Color.White;
            boton.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            boton.Cursor = Cursors.Hand;
            boton.UseVisualStyleBackColor = false;
        }
        private void CentrarNuevaSolicitud()
        {
            int ancho = pnlNuevaSolicitud.ClientSize.Width;
            int alto = pnlNuevaSolicitud.ClientSize.Height;

            int x = Math.Max(20,
                (ancho - tarjetaNuevaSolicitud.Width) / 2);

            int y = Math.Max(110,
                100 + (alto - 150 - tarjetaNuevaSolicitud.Height) / 2);

            tarjetaNuevaSolicitud.Location = new Point(x, y);

            btnVolverMenu.Location = new Point(
                Math.Max(20, ancho - btnVolverMenu.Width - 30), 25);

            lineaSolicitud.SetBounds(
                30, 90, Math.Max(0, ancho - 60), 1);

            lblPieSolicitud.SetBounds(
                0,
                Math.Max(alto - 35, tarjetaNuevaSolicitud.Bottom + 15),
                ancho,
                25);
        }
        private void AplicarEstiloMenu()
        {
            BackColor = Color.MidnightBlue;
            DoubleBuffered = true;

            MinimumSize = new Size(850, 680);
            Text = "HOMESAFE - Gestión de Solicitudes";

            ConfigurarTarjeta(pnlContenido, picHistorial, btnHistorial);
            ConfigurarTarjeta(pnelSuperior, picSolicitudesNuevas, btnSolicitudesNuevas);
            ConfigurarTarjeta(pnelMenu, picGestionDonaciones, btnGestionDonaciones);
            ConfigurarTarjeta(pnlTarjetaDonantes, picListaDonantes, btnListaDonantes);

            btnSolicitudesNuevas.Text = "Nueva solicitud";

            btnInicio.FlatStyle = FlatStyle.Flat;
            btnInicio.FlatAppearance.BorderSize = 0;
            btnInicio.BackColor = Color.FromArgb(48, 48, 128);
            btnInicio.ForeColor = Color.White;
            btnInicio.Cursor = Cursors.Hand;
            btnInicio.UseVisualStyleBackColor = false;

            picHistorial.Cursor = Cursors.Hand;
            picGestionDonaciones.Cursor = Cursors.Hand;
            picListaDonantes.Cursor = Cursors.Hand;
            picSolicitudesNuevas.Cursor = Cursors.Hand;
            picInicio.Cursor = Cursors.Hand;

            picGestionDonaciones.Click += (s, e) =>
                btnGestionDonaciones.PerformClick();

            picListaDonantes.Click += (s, e) =>
                btnListaDonantes.PerformClick();

            picInicio.Click += (s, e) =>
                btnInicio.PerformClick();
        }


        private void CrearEncabezadoMenu()
        {
            lblMarcaMenu.Text = "HOMESAFE";
            lblMarcaMenu.Font = new Font("Segoe UI", 22F, FontStyle.Bold);
            lblMarcaMenu.ForeColor = Color.White;
            lblMarcaMenu.AutoSize = true;
            lblMarcaMenu.Location = new Point(30, 25);

            lineaMenu.BackColor = Color.FromArgb(72, 72, 149);
            lineaMenu.Height = 1;

            lblTituloMenu.Text = "Gestión de solicitudes";
            lblTituloMenu.Font = new Font("Segoe UI", 26F, FontStyle.Bold);
            lblTituloMenu.ForeColor = Color.White;
            lblTituloMenu.TextAlign = ContentAlignment.MiddleCenter;

            lblSubtituloMenu.Text = "Panel de administración del albergue";
            lblSubtituloMenu.Font = new Font("Segoe UI", 12F);
            lblSubtituloMenu.ForeColor = Color.FromArgb(183, 185, 221);
            lblSubtituloMenu.TextAlign = ContentAlignment.MiddleCenter;

            lblPieMenu.Text = "HOMESAFE | Mishin Cine Café";
            lblPieMenu.Font = new Font("Segoe UI", 10F);
            lblPieMenu.ForeColor = Color.FromArgb(183, 185, 221);
            lblPieMenu.TextAlign = ContentAlignment.MiddleCenter;

            Controls.Add(lblMarcaMenu);
            Controls.Add(lineaMenu);
            Controls.Add(lblTituloMenu);
            Controls.Add(lblSubtituloMenu);
            Controls.Add(lblPieMenu);

            MinimumSize = new Size(850, 780);
        }

        private void ConfigurarTarjeta(
    Panel panel, PictureBox imagen, Button boton)
        {
            panel.Size = new Size(300, 210);
            panel.BackColor = Color.FromArgb(41, 41, 128);

            imagen.Size = new Size(100, 100);
            imagen.Location = new Point(100, 20);
            imagen.BackColor = Color.Transparent;
            imagen.SizeMode = PictureBoxSizeMode.Zoom;

            boton.Size = new Size(260, 50);
            boton.Location = new Point(20, 140);
            boton.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            boton.ForeColor = Color.White;
            boton.BackColor = Color.FromArgb(65, 65, 165);
            boton.FlatStyle = FlatStyle.Flat;
            boton.FlatAppearance.BorderSize = 0;
            boton.FlatAppearance.MouseOverBackColor =
                Color.FromArgb(85, 85, 190);
            boton.FlatAppearance.MouseDownBackColor =
                Color.FromArgb(50, 50, 140);

            boton.UseVisualStyleBackColor = false;
            boton.Cursor = Cursors.Hand;
        }
        private void btnSolicitudesNuevas_Click(object? sender, EventArgs e)
        {

        }

        private void btnHistorial_Click(object? sender, EventArgs e)
        {

        }

        private void btnAprobarSolicitud_Click(object? sender, EventArgs e)
        {

        }

        private void cmbFiltroEstado_SelectedIndexChanged(object? sender, EventArgs e)
        {

        }
        private void CentrarMenu()
        {
            int ancho = 300;
            int alto = 210;
            int separacion = 24;

            int anchoTotal = ancho * 2 + separacion;
            int altoTotal = alto * 2 + separacion;

            int x = (ClientSize.Width - anchoTotal) / 2;
            int y = 190 + Math.Max(0,
                (ClientSize.Height - 240 - altoTotal) / 2);

            pnlContenido.Location = new Point(x, y);

            pnelSuperior.Location = new Point(
                x + ancho + separacion, y);

            pnelMenu.Location = new Point(
                x, y + alto + separacion);

            pnlTarjetaDonantes.Location = new Point(
                x + ancho + separacion,
                y + alto + separacion);

            pnlTarjetaInicio.Location = new Point(
                ClientSize.Width - pnlTarjetaInicio.Width - 20, 15);

            lineaMenu.SetBounds(
                30, 90, Math.Max(0, ClientSize.Width - 60), 1);

            lblTituloMenu.SetBounds(
                0, 105, ClientSize.Width, 50);

            lblSubtituloMenu.SetBounds(
                0, 155, ClientSize.Width, 30);

            lblPieMenu.SetBounds(
                0, ClientSize.Height - 40,
                ClientSize.Width, 30);
        }

        private void MostrarMenu()
        {
            MostrarPanel(null);
        }

        private void MostrarPanel(Panel? panel)
        {
            OcultarNotificacion();
            bool menu = panel == null;

            pnlContenido.Visible = menu;
            pnelSuperior.Visible = menu;
            pnelMenu.Visible = menu;
            pnlTarjetaDonantes.Visible = menu;
            pnlTarjetaInicio.Visible = menu;

            lblMarcaMenu.Visible = menu;
            lblTituloMenu.Visible = menu;
            lblSubtituloMenu.Visible = menu;
            lblPieMenu.Visible = menu;
            lineaMenu.Visible = menu;

            pnlNuevaSolicitud.Visible = panel == pnlNuevaSolicitud;
            pnlHistorialSolicitudes.Visible = panel == pnlHistorialSolicitudes;
            pnlGestionDonaciones.Visible = panel == pnlGestionDonaciones;
            pnlListaDonantes.Visible = panel == pnlListaDonantes;

            if (panel != null)
                panel.BringToFront();
        }

        private void MostrarNuevaSolicitud(bool mostrar)
        {
            if (mostrar)
                MostrarPanel(pnlNuevaSolicitud);
            else
                MostrarMenu();
        }

        private async Task MostrarHistorial()
        {
            if (!IniciarOperacion())
                return;

            try
            {
                MostrarPanel(pnlHistorialSolicitudes);
                await CargarSolicitudes();
            }
            finally
            {
                FinalizarOperacion();
            }
        }

        private void btnInicio_Click(object? sender, EventArgs e)
        {
            this.Close();
        }

        private async void btnGestionDonaciones_Click(object? sender, EventArgs e)
        {
            if (!IniciarOperacion())
                return;

            try
            {
                MostrarPanel(pnlGestionDonaciones);
                await CargarDonantes();
                await CargarDonaciones();
            }
            finally
            {
                FinalizarOperacion();
            }
        }

        private void btnVolverDonaciones_Click(object? sender, EventArgs e)
        {
            MostrarMenu();
        }

        private async void btnListaDonantes_Click(object? sender, EventArgs e)
        {
            if (!IniciarOperacion())
                return;

            try
            {
                MostrarPanel(pnlListaDonantes);
                await CargarListaDonantes();
            }
            finally
            {
                FinalizarOperacion();
            }
        }

        private void btnVolverDonantes_Click(object? sender, EventArgs e)
        {
            MostrarMenu();
        }

        private void picSolicitudesNuevas_Click(object? sender, EventArgs e)
        {
            MostrarNuevaSolicitud(true);
        }

        private async Task GuardarSolicitud()
        {
            if (operacionEnCurso)
                return;

            if (cmbTipoSolicitud.SelectedIndex == -1)
            {
                MessageBox.Show("Seleccione un tipo de solicitud.");
                cmbTipoSolicitud.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(txtNombreSolicitante.Text))
            {
                MessageBox.Show("Ingrese el nombre del solicitante.");
                txtNombreSolicitante.Focus();
                return;
            }

            if (txtNombreSolicitante.Text.Trim().Length > 100 ||
                txtTelefonoSolicitante.Text.Trim().Length > 20 ||
                txtCorreoSolicitante.Text.Trim().Length > 100 ||
                txtDescripcionSolicitud.Text.Trim().Length > 250)
            {
                MessageBox.Show("Uno de los campos supera la longitud permitida.");
                return;
            }
            if (!ValidarNombre(txtNombreSolicitante.Text))
            {
                MessageBox.Show("Ingrese un nombre válido.");
                txtNombreSolicitante.Focus();
                return;
            }

            if (!ValidarTelefono(txtTelefonoSolicitante.Text))
            {
                MessageBox.Show("Ingrese un número de teléfono válido.");
                txtTelefonoSolicitante.Focus();
                return;
            }

            if (!ValidarCorreo(txtCorreoSolicitante.Text))
            {
                MessageBox.Show("Ingrese un correo electrónico válido.");
                txtCorreoSolicitante.Focus();
                return;
            }

            if (dtpFechaSolicitud.Value.Date > DateTime.Today)
            {
                MessageBox.Show("La fecha de solicitud no puede ser futura.");
                dtpFechaSolicitud.Focus();
                return;
            }

            if (!IniciarOperacion())
                return;

            try
            {
                try
                {
                    using (SqlConnection conexion = Conexion.ObtenerConexion())
                    {
                        string consulta = @"
                    INSERT INTO SOLICITUD
                    (
                        tipo_solicitud,
                        fecha_solicitud,
                        nombre_solicitante,
                        telefono,
                        correo,
                        descripcion
                    )
                    VALUES
                    (
                        @tipo,
                        @fecha,
                        @nombre,
                        @telefono,
                        @correo,
                        @descripcion
                    );";

                        using (SqlCommand comando = new SqlCommand(consulta, conexion))
                        {
                            comando.Parameters.Add("@tipo", SqlDbType.VarChar, 50)
                                .Value = cmbTipoSolicitud.Text;

                            comando.Parameters.Add("@fecha", SqlDbType.DateTime)
                                .Value = dtpFechaSolicitud.Value;

                            comando.Parameters.Add("@nombre", SqlDbType.VarChar, 100)
                                .Value = txtNombreSolicitante.Text.Trim();

                            comando.Parameters.Add("@telefono", SqlDbType.VarChar, 20)
                                .Value = string.IsNullOrWhiteSpace(txtTelefonoSolicitante.Text)
                                    ? DBNull.Value
                                    : txtTelefonoSolicitante.Text.Trim();

                            comando.Parameters.Add("@correo", SqlDbType.VarChar, 100)
                                .Value = string.IsNullOrWhiteSpace(txtCorreoSolicitante.Text)
                                    ? DBNull.Value
                                    : txtCorreoSolicitante.Text.Trim();

                            comando.Parameters.Add("@descripcion", SqlDbType.VarChar, 250)
                                .Value = string.IsNullOrWhiteSpace(txtDescripcionSolicitud.Text)
                                    ? DBNull.Value
                                    : txtDescripcionSolicitud.Text.Trim();

                            await conexion.OpenAsync();
                            int filas = await comando.ExecuteNonQueryAsync();

                            if (filas > 0)
                            {
                                MostrarNotificacion("Solicitud registrada correctamente.");

                                LimpiarSolicitud();
                            }
                        }
                    }
                }
                catch (SqlException ex)
                {
                    MessageBox.Show(
                        "Error al guardar la solicitud:\n" + MensajeError(ex),
                        "Error de SQL Server",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error
                    );
                }
            }
            finally
            {
                FinalizarOperacion();
            }
        }

        private void LimpiarSolicitud()
        {
            txtNombreSolicitante.Clear();
            txtTelefonoSolicitante.Clear();
            txtCorreoSolicitante.Clear();
            txtDescripcionSolicitud.Clear();

            cmbTipoSolicitud.SelectedIndex = -1;
            dtpFechaSolicitud.Value = DateTime.Now;

            txtNombreSolicitante.Focus();
        }

        private async Task CargarSolicitudes()
        {
            try
            {
                using (SqlConnection conexion = Conexion.ObtenerConexion())
                {
                    string consulta = @"
    SELECT
        id_solicitud,
        nombre_solicitante,
        telefono,
        correo,
        tipo_solicitud,
        fecha_solicitud,
        estado
    FROM SOLICITUD
    ORDER BY id_solicitud ASC";

                    using (SqlCommand comando = new SqlCommand(consulta, conexion))
                    {
                        DataTable tabla = await LeerTabla(comando);


                        dgvHistorialSolicitudes.DataSource = tabla;
                        ConfigurarTablaSolicitudes();
                        ActualizarContadoresHistorial();
                        ActualizarBotonesHistorial();
                        FiltrarSolicitudes();

                        ObtenerColumna(dgvHistorialSolicitudes, "id_solicitud").MinimumWidth = 45;

                        ObtenerColumna(dgvHistorialSolicitudes, "nombre_solicitante").MinimumWidth = 150;

                        ObtenerColumna(dgvHistorialSolicitudes, "telefono").MinimumWidth = 120;

                        ObtenerColumna(dgvHistorialSolicitudes, "correo").MinimumWidth = 200;

                        ObtenerColumna(dgvHistorialSolicitudes, "tipo_solicitud").MinimumWidth = 110;

                        ObtenerColumna(dgvHistorialSolicitudes, "fecha_solicitud").MinimumWidth = 145;

                        ObtenerColumna(dgvHistorialSolicitudes, "estado").MinimumWidth = 100;

                        dgvHistorialSolicitudes.ScrollBars = ScrollBars.Both;

                        dgvHistorialSolicitudes.ShowCellToolTips = true;
                        dgvHistorialSolicitudes.ClearSelection();
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error al cargar solicitudes:\n" + MensajeError(ex),
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }
        private void ColorearEstadoHistorial(
    object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0)
                return;

            if (dgvHistorialSolicitudes.Columns[e.ColumnIndex].Name != "estado")
                return;

            string estado = e.Value?.ToString() ?? "";

            switch (estado)
            {
                case "Pendiente":
                    e.CellStyle.BackColor = Color.FromArgb(255, 243, 205);
                    e.CellStyle.ForeColor = Color.FromArgb(133, 100, 4);
                    break;

                case "Aprobada":
                    e.CellStyle.BackColor = Color.FromArgb(212, 237, 218);
                    e.CellStyle.ForeColor = Color.FromArgb(21, 100, 55);
                    break;

                case "Rechazada":
                    e.CellStyle.BackColor = Color.FromArgb(248, 215, 218);
                    e.CellStyle.ForeColor = Color.FromArgb(150, 35, 45);
                    break;
            }
        }
        private DataGridViewColumn ObtenerColumna(DataGridView tabla, string nombre)
        {
            return tabla.Columns[nombre] ??
                throw new InvalidOperationException("No se encontró la columna: " + nombre);
        }

        private void ConfigurarTablaSolicitudes()
        {
            ObtenerColumna(dgvHistorialSolicitudes, "id_solicitud").HeaderText = "ID";
            ObtenerColumna(dgvHistorialSolicitudes, "nombre_solicitante").HeaderText = "Solicitante";
            ObtenerColumna(dgvHistorialSolicitudes, "telefono").HeaderText = "Teléfono";
            ObtenerColumna(dgvHistorialSolicitudes, "correo").HeaderText = "Correo electrónico";
            ObtenerColumna(dgvHistorialSolicitudes, "tipo_solicitud").HeaderText = "Tipo";
            ObtenerColumna(dgvHistorialSolicitudes, "fecha_solicitud").HeaderText = "Fecha";
            ObtenerColumna(dgvHistorialSolicitudes, "estado").HeaderText = "Estado";

            ObtenerColumna(dgvHistorialSolicitudes, "fecha_solicitud")
                .DefaultCellStyle.Format = "dd/MM/yyyy HH:mm";

            dgvHistorialSolicitudes.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;

            ObtenerColumna(dgvHistorialSolicitudes, "id_solicitud").FillWeight = 35;
            ObtenerColumna(dgvHistorialSolicitudes, "nombre_solicitante").FillWeight = 130;
            ObtenerColumna(dgvHistorialSolicitudes, "telefono").FillWeight = 90;
            ObtenerColumna(dgvHistorialSolicitudes, "correo").FillWeight = 180;
            ObtenerColumna(dgvHistorialSolicitudes, "tipo_solicitud").FillWeight = 100;
            ObtenerColumna(dgvHistorialSolicitudes, "fecha_solicitud").FillWeight = 120;
            ObtenerColumna(dgvHistorialSolicitudes, "estado").FillWeight = 90;


            foreach (DataGridViewColumn columna in dgvHistorialSolicitudes.Columns)
            {
                columna.SortMode = DataGridViewColumnSortMode.NotSortable;
            }

            dgvHistorialSolicitudes.ColumnHeadersDefaultCellStyle.SelectionBackColor =
                Color.FromArgb(41, 41, 128);

            dgvHistorialSolicitudes.ColumnHeadersDefaultCellStyle.SelectionForeColor =
                Color.White;

            dgvHistorialSolicitudes.ClearSelection();
        }
        private void AplicarEstiloTabla(DataGridView tabla)
        {
            tabla.BackgroundColor = Color.White;
            tabla.BorderStyle = BorderStyle.None;
            tabla.CellBorderStyle =
                DataGridViewCellBorderStyle.SingleHorizontal;

            tabla.GridColor = Color.FromArgb(225, 225, 240);

            tabla.EnableHeadersVisualStyles = false;
            tabla.RowHeadersVisible = false;

            tabla.ColumnHeadersBorderStyle =
                DataGridViewHeaderBorderStyle.None;

            tabla.ColumnHeadersDefaultCellStyle.BackColor =
                Color.FromArgb(41, 41, 128);

            tabla.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;

            tabla.ColumnHeadersDefaultCellStyle.Font =
                new Font("Segoe UI", 10F, FontStyle.Bold);

            tabla.ColumnHeadersHeightSizeMode =
                DataGridViewColumnHeadersHeightSizeMode.DisableResizing;

            tabla.ColumnHeadersHeight = 42;

            tabla.DefaultCellStyle.Font =
                new Font("Segoe UI", 10F);

            tabla.DefaultCellStyle.BackColor = Color.White;

            tabla.DefaultCellStyle.ForeColor =
                Color.FromArgb(35, 35, 65);

            tabla.DefaultCellStyle.SelectionBackColor =
                Color.FromArgb(65, 65, 165);

            tabla.DefaultCellStyle.SelectionForeColor = Color.White;

            tabla.DefaultCellStyle.NullValue = "No registrado";

            tabla.AlternatingRowsDefaultCellStyle.BackColor =
                Color.FromArgb(240, 240, 250);

            tabla.RowTemplate.Height = 38;

            foreach (DataGridViewRow fila in tabla.Rows)
            {
                fila.Height = 38;
            }

            tabla.ReadOnly = true;
            tabla.AllowUserToAddRows = false;
            tabla.AllowUserToDeleteRows = false;
            tabla.AllowUserToResizeRows = false;

            tabla.MultiSelect = false;

            tabla.SelectionMode =
                DataGridViewSelectionMode.FullRowSelect;

            tabla.ClipboardCopyMode =
                DataGridViewClipboardCopyMode.EnableWithoutHeaderText;

            tabla.AutoSizeColumnsMode =
                DataGridViewAutoSizeColumnsMode.Fill;
        }

        private void FiltrarSolicitudes()
        {
            if (dgvHistorialSolicitudes.DataSource is not DataTable tabla)
                return;

            string busqueda = txtBuscarSolicitud.Text.Trim();

            string estado =
                cmbFiltroEstado.SelectedItem?.ToString() ?? "Todos";

            string textoSeguro = PrepararBusqueda(busqueda);

            string filtro = "";

            if (!string.IsNullOrWhiteSpace(busqueda))
            {
                filtro =
                    $"(nombre_solicitante LIKE '%{textoSeguro}%' " +
                    $"OR telefono LIKE '%{textoSeguro}%' " +
                    $"OR correo LIKE '%{textoSeguro}%')";
            }

            if (estado != "Todos")
            {
                if (filtro != "")
                    filtro += " AND ";

                filtro += $"estado = '{estado.Replace("'", "''")}'";
            }

            tabla.DefaultView.RowFilter = filtro;
            tabla.DefaultView.Sort = "id_solicitud ASC";

            dgvHistorialSolicitudes.ClearSelection();
        }
        private void ConfigurarFiltrosHistorial()
        {
            cmbFiltroEstado.Items.Clear();

            cmbFiltroEstado.Items.AddRange(new object[]
            {
        "Todos",
        "Pendiente",
        "Aprobada",
        "Rechazada"
            });

            cmbFiltroEstado.DropDownStyle =
                ComboBoxStyle.DropDownList;

            cmbFiltroEstado.SelectedIndex = 0;

            txtBuscarSolicitud.Multiline = false;

            txtBuscarSolicitud.PlaceholderText =
                "Nombre, teléfono o correo...";

            lblBuscarSolicitud.Text = "Buscar solicitud";

            txtObservacionAdmin.MaxLength = 250;
        }

        private async Task CambiarEstadoSolicitud(string nuevoEstado)
        {
            if (operacionEnCurso)
                return;

            if (dgvHistorialSolicitudes.SelectedRows.Count == 0)
            {
                MessageBox.Show("Seleccione una solicitud.");
                return;
            }

            DataGridViewRow fila = dgvHistorialSolicitudes.SelectedRows[0];

            int idSolicitud = Convert.ToInt32(
                fila.Cells["id_solicitud"].Value
            );

            string estadoActual = Convert.ToString(
                fila.Cells["estado"].Value
            ) ?? "";

            if (estadoActual != "Pendiente")
            {
                MessageBox.Show(
                    "Solo se pueden aprobar o rechazar solicitudes pendientes."
                );
                return;
            }

            string observacion = txtObservacionAdmin.Text.Trim();

            if (observacion.Length > 250)
            {
                MessageBox.Show(
                    "La observación no puede superar los 250 caracteres."
                );
                return;
            }

            DialogResult respuesta = MessageBox.Show(
                $"¿Desea marcar la solicitud #{idSolicitud} como {nuevoEstado}?",
                "Confirmar decisión",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question
            );

            if (respuesta != DialogResult.Yes)
                return;

            if (!IniciarOperacion())
                return;

            try
            {
                try
                {
                    int filasAfectadas;
                    using (SqlConnection conexion = Conexion.ObtenerConexion())
                    {
                        string consulta = @"
                    UPDATE SOLICITUD
                    SET estado = @estado,
                        observacion_admin = @observacion,
                        fecha_respuesta = GETDATE()
                    WHERE id_solicitud = @id
                      AND estado = 'Pendiente';";

                        using (SqlCommand comando = new SqlCommand(consulta, conexion))
                        {
                            comando.Parameters.Add("@estado", SqlDbType.VarChar, 20)
                                .Value = nuevoEstado;

                            comando.Parameters.Add("@observacion", SqlDbType.VarChar, 250)
                                .Value = string.IsNullOrWhiteSpace(observacion)
                                    ? DBNull.Value
                                    : observacion;

                            comando.Parameters.Add("@id", SqlDbType.Int)
                                .Value = idSolicitud;

                            await conexion.OpenAsync();

                            filasAfectadas = await comando.ExecuteNonQueryAsync();

                        }
                    }

                    if (filasAfectadas == 0)
                    {
                        MessageBox.Show("La solicitud ya fue procesada o no existe.");
                        await CargarSolicitudes();
                        return;
                    }

                    MostrarNotificacion($"Solicitud {nuevoEstado.ToLower()} correctamente.");

                    txtObservacionAdmin.Clear();
                    await CargarSolicitudes();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        "Error al actualizar la solicitud:\n" + MensajeError(ex),
                        "Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error
                    );
                }
            }
            finally
            {
                FinalizarOperacion();
            }
        }

        private async Task CargarDonantes()
        {
            try
            {
                using (SqlConnection conexion = Conexion.ObtenerConexion())
                {
                    await conexion.OpenAsync();

                    string consulta = "SELECT id_donador, nombre FROM DONADOR ORDER BY nombre";

                    using (SqlCommand comando = new SqlCommand(consulta, conexion))
                    {
                        DataTable tabla = await LeerTabla(comando);

                        cmbDonante.DataSource = tabla;
                        cmbDonante.DisplayMember = "nombre";
                        cmbDonante.ValueMember = "id_donador";
                        cmbDonante.SelectedIndex = -1;
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error al cargar los donantes: " + MensajeError(ex),
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private async void btnGuardarDonacion_Click(object? sender, EventArgs e)
        {
            if (operacionEnCurso)
                return;

            if (cmbDonante.SelectedIndex == -1 ||
                cmbDonante.SelectedValue == null ||
                cmbDonante.SelectedValue is DataRowView)
            {
                MessageBox.Show("Selecciona un donante.");
                return;
            }

            if (cmbTipoDonacion.SelectedIndex == -1)
            {
                MessageBox.Show("Selecciona el tipo de donación.");
                return;
            }

            string tipo = cmbTipoDonacion.Text.Trim();
            string descripcion = txtDescripcionDonacion.Text.Trim();
            decimal monto = nudMontoDonacion.Value;

            if (tipo != "Monetaria" && tipo != "Material")
            {
                MessageBox.Show("Selecciona un tipo de donación válido.");
                return;
            }

            if (tipo == "Monetaria" && monto <= 0)
            {
                MessageBox.Show("Ingresa un monto mayor a cero.");
                return;
            }

            if (tipo == "Material" && string.IsNullOrWhiteSpace(descripcion))
            {
                MessageBox.Show("Describe los materiales donados.");
                return;
            }

            if (descripcion.Length > 200)
            {
                MessageBox.Show("La descripción no puede superar los 200 caracteres.");
                return;
            }

            if (dtpFechaDonacion.Value > DateTime.Now)
            {
                MessageBox.Show("La fecha de donación no puede ser futura.");
                dtpFechaDonacion.Focus();
                return;
            }

            if (!IniciarOperacion())
                return;

            try
            {
                try
                {
                    int idDonador = Convert.ToInt32(cmbDonante.SelectedValue);

                    using (SqlConnection conexion = Conexion.ObtenerConexion())
                    {
                        await conexion.OpenAsync();

                        string consulta = @"
                    INSERT INTO DONACION
                    (fecha_hora, tipo_donacion, monto, descripcion, id_donador)
                    VALUES
                    (@fecha, @tipo, @monto, @descripcion, @idDonador)";

                        using (SqlCommand comando = new SqlCommand(consulta, conexion))
                        {
                            comando.Parameters.Add("@fecha", SqlDbType.DateTime).Value =
                                dtpFechaDonacion.Value;

                            comando.Parameters.Add("@tipo", SqlDbType.VarChar, 50).Value =
                                tipo;

                            SqlParameter parametroMonto =
                                comando.Parameters.Add("@monto", SqlDbType.Decimal);

                            parametroMonto.Precision = 10;
                            parametroMonto.Scale = 2;
                            parametroMonto.Value =
                                tipo == "Monetaria" ? monto : DBNull.Value;

                            comando.Parameters.Add("@descripcion", SqlDbType.VarChar, 200).Value =
                                string.IsNullOrWhiteSpace(descripcion)
                                ? DBNull.Value
                                : descripcion;

                            comando.Parameters.Add("@idDonador", SqlDbType.Int).Value =
                                idDonador;

                            await comando.ExecuteNonQueryAsync();
                        }
                    }

                    MostrarNotificacion("Donación registrada correctamente.");

                    cmbDonante.SelectedIndex = -1;
                    cmbTipoDonacion.SelectedIndex = -1;
                    nudMontoDonacion.Value = 0;
                    dtpFechaDonacion.Value = DateTime.Now;
                    txtDescripcionDonacion.Clear();

                    await CargarDonaciones();
                }
                catch (Exception ex)
                {
                    MessageBox.Show(
                        "Error al guardar la donación: " + MensajeError(ex),
                        "Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                }
            }
            finally
            {
                FinalizarOperacion();
            }
        }

        private void btnLimpiarDonacion_Click(object? sender, EventArgs e)
        {
            cmbDonante.SelectedIndex = -1;
            cmbTipoDonacion.SelectedIndex = -1;
            nudMontoDonacion.Value = 0;
            dtpFechaDonacion.Value = DateTime.Now;
            txtDescripcionDonacion.Clear();
        }

        private async Task CargarDonaciones()
        {
            try
            {
                using (SqlConnection conexion = Conexion.ObtenerConexion())
                {
                    await conexion.OpenAsync();

                    string consulta = @"
                SELECT
                    d.id_donacion AS ID,
                    don.nombre AS Donante,
                    don.telefono AS Telefono,
                    don.email AS Correo,
                    d.tipo_donacion AS Tipo,
                    d.monto AS Monto,
                    d.fecha_hora AS Fecha,
                    d.descripcion AS Descripcion
                FROM DONACION d
                INNER JOIN DONADOR don
                    ON d.id_donador = don.id_donador
                ORDER BY d.id_donacion ASC";

                    using (SqlCommand comando = new SqlCommand(consulta, conexion))
                    {
                        DataTable tabla = await LeerTabla(comando);

                        dgvDonaciones.DataSource = tabla;
                    }


                    ObtenerColumna(dgvDonaciones, "Telefono").HeaderText =
                        "Teléfono";

                    ObtenerColumna(dgvDonaciones, "Correo").HeaderText =
                        "Correo electrónico";

                    ObtenerColumna(dgvDonaciones, "Descripcion").HeaderText =
                        "Descripción";

                    ObtenerColumna(dgvDonaciones, "Monto").HeaderText =
                        "Monto (Bs)";

                    ObtenerColumna(dgvDonaciones, "Monto")
                        .DefaultCellStyle.Format = "N2";

                    ObtenerColumna(dgvDonaciones, "Monto")
                        .DefaultCellStyle.NullValue = "—";

                    ObtenerColumna(dgvDonaciones, "Fecha")
                        .DefaultCellStyle.Format = "dd/MM/yyyy HH:mm";

                    ObtenerColumna(dgvDonaciones, "ID").MinimumWidth = 45;
                    ObtenerColumna(dgvDonaciones, "ID").FillWeight = 35;

                    ObtenerColumna(dgvDonaciones, "Donante").MinimumWidth = 130;
                    ObtenerColumna(dgvDonaciones, "Telefono").MinimumWidth = 120;

                    ObtenerColumna(dgvDonaciones, "Correo").MinimumWidth = 190;
                    ObtenerColumna(dgvDonaciones, "Correo").FillWeight = 170;

                    ObtenerColumna(dgvDonaciones, "Tipo").MinimumWidth = 100;
                    ObtenerColumna(dgvDonaciones, "Monto").MinimumWidth = 100;
                    ObtenerColumna(dgvDonaciones, "Fecha").MinimumWidth = 145;
                    ObtenerColumna(dgvDonaciones, "Descripcion").MinimumWidth = 150;

                    foreach (DataGridViewColumn columna in dgvDonaciones.Columns)
                    {
                        columna.SortMode =
                            DataGridViewColumnSortMode.NotSortable;
                    }

                    dgvDonaciones.ColumnHeadersDefaultCellStyle.SelectionBackColor =
                        Color.FromArgb(41, 41, 128);

                    dgvDonaciones.ColumnHeadersDefaultCellStyle.SelectionForeColor =
                        Color.White;

                    dgvDonaciones.ScrollBars = ScrollBars.Both;
                    dgvDonaciones.ShowCellToolTips = true;

                    ActualizarContadoresDonaciones();
                    FiltrarDonaciones();

                    dgvDonaciones.ClearSelection();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error al cargar las donaciones: " + MensajeError(ex),
                    "HOMESAFE",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private async void btnActualizarDonaciones_Click(object? sender, EventArgs e)
        {
            if (!IniciarOperacion())
                return;

            try
            {
                await CargarDonaciones();
            }
            finally
            {
                FinalizarOperacion();
            }
        }

        private void nudMontoDonacion_Enter(object? sender, EventArgs e)
        {
            nudMontoDonacion.Select(0, nudMontoDonacion.Text.Length);
        }

        private async void btnGuardarDonante_Click(object? sender, EventArgs e)
        {
            if (operacionEnCurso)
                return;

            string nombre = txtNombreDonante.Text.Trim();
            string telefono = txtTelefonoDonante.Text.Trim();
            string correo = txtCorreoDonante.Text.Trim();

            if (string.IsNullOrWhiteSpace(nombre))
            {
                MessageBox.Show("Ingresa el nombre del donante.");
                txtNombreDonante.Focus();
                return;
            }

            if (nombre.Length > 100 || telefono.Length > 20 || correo.Length > 100)
            {
                MessageBox.Show("Uno de los campos supera la longitud permitida.");
                return;
            }

            if (!ValidarNombre(txtNombreDonante.Text))
            {
                MessageBox.Show("Ingrese un nombre válido.");
                txtNombreDonante.Focus();
                return;
            }

            if (!ValidarTelefono(txtTelefonoDonante.Text))
            {
                MessageBox.Show("Ingrese un número de teléfono válido.");
                txtTelefonoDonante.Focus();
                return;
            }

            if (!ValidarCorreo(txtCorreoDonante.Text))
            {
                MessageBox.Show("Ingrese un correo electrónico válido.");
                txtCorreoDonante.Focus();
                return;
            }

            if (!IniciarOperacion())
                return;

            try
            {
                try
                {
                    using (SqlConnection conexion = Conexion.ObtenerConexion())
                    {
                        await conexion.OpenAsync();

                        string consulta = @"
                    INSERT INTO DONADOR (nombre, telefono, email)
                    SELECT @nombre, @telefono, @correo
                    WHERE NOT EXISTS
                    (
                        SELECT 1 FROM DONADOR WITH (UPDLOCK, HOLDLOCK)
                        WHERE (@telefono IS NOT NULL AND telefono = @telefono)
                           OR (@correo IS NOT NULL AND LOWER(email) = LOWER(@correo))
                    );";

                        using (SqlCommand comando = new SqlCommand(consulta, conexion))
                        {
                            comando.Parameters.Add("@nombre", SqlDbType.VarChar, 100).Value = nombre;
                            comando.Parameters.Add("@telefono", SqlDbType.VarChar, 20).Value =
                                string.IsNullOrWhiteSpace(telefono) ? DBNull.Value : telefono;
                            comando.Parameters.Add("@correo", SqlDbType.VarChar, 100).Value =
                                string.IsNullOrWhiteSpace(correo) ? DBNull.Value : correo;

                            int filas = await comando.ExecuteNonQueryAsync();

                            if (filas == 0)
                            {
                                MessageBox.Show("Ya existe un donante registrado con ese teléfono o correo electrónico. Verifique sus datos en la lista de donantes.", "HOMESAFE", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                                return;
                            }
                        }
                    }

                    MostrarNotificacion("Donante registrado correctamente.");

                    txtNombreDonante.Clear();
                    txtTelefonoDonante.Clear();
                    txtCorreoDonante.Clear();

                    await CargarListaDonantes();

                }
                catch (Exception ex)
                {
                    MessageBox.Show("Error al guardar el donante: " + MensajeError(ex));
                }
            }
            finally
            {
                FinalizarOperacion();
            }
        }

        private void btnLimpiarDonante_Click(object? sender, EventArgs e)
        {
            txtNombreDonante.Clear();
            txtTelefonoDonante.Clear();
            txtCorreoDonante.Clear();
            txtNombreDonante.Focus();
        }

        private async Task CargarListaDonantes()
        {
            try
            {
                using (SqlConnection conexion = Conexion.ObtenerConexion())
                {
                    await conexion.OpenAsync();

                    string consulta = @"
                SELECT
                    id_donador AS ID,
                    nombre AS Nombre,
                    telefono AS Telefono,
                    email AS Correo
                FROM DONADOR
                ORDER BY id_donador ASC";

                    using (SqlCommand comando = new SqlCommand(consulta, conexion))
                    {
                        DataTable tabla = await LeerTabla(comando);

                        dgvDonantes.DataSource = tabla;
                    }


                    dgvDonantes.ReadOnly = true;
                    dgvDonantes.AllowUserToAddRows = false;
                    dgvDonantes.AllowUserToDeleteRows = false;
                    dgvDonantes.MultiSelect = false;

                    dgvDonantes.SelectionMode =
                        DataGridViewSelectionMode.FullRowSelect;

                    dgvDonantes.AutoSizeColumnsMode =
                        DataGridViewAutoSizeColumnsMode.Fill;

                    ObtenerColumna(dgvDonantes, "Nombre").HeaderText =
                        "Nombre completo";

                    ObtenerColumna(dgvDonantes, "Telefono").HeaderText =
                        "Teléfono";

                    ObtenerColumna(dgvDonantes, "Correo").HeaderText =
                        "Correo electrónico";

                    ObtenerColumna(dgvDonantes, "ID").MinimumWidth = 45;
                    ObtenerColumna(dgvDonantes, "ID").FillWeight = 20;

                    ObtenerColumna(dgvDonantes, "Nombre").MinimumWidth = 150;
                    ObtenerColumna(dgvDonantes, "Nombre").FillWeight = 130;

                    ObtenerColumna(dgvDonantes, "Telefono").MinimumWidth = 120;
                    ObtenerColumna(dgvDonantes, "Telefono").FillWeight = 80;

                    ObtenerColumna(dgvDonantes, "Correo").MinimumWidth = 200;
                    ObtenerColumna(dgvDonantes, "Correo").FillWeight = 160;

                    ObtenerColumna(dgvDonantes, "Telefono")
                        .DefaultCellStyle.NullValue = "No registrado";

                    ObtenerColumna(dgvDonantes, "Correo")
                        .DefaultCellStyle.NullValue = "No registrado";

                    foreach (DataGridViewColumn columna in dgvDonantes.Columns)
                    {
                        columna.SortMode =
                            DataGridViewColumnSortMode.NotSortable;
                    }

                    dgvDonantes.ColumnHeadersDefaultCellStyle.SelectionBackColor =
                        Color.FromArgb(41, 41, 128);

                    dgvDonantes.ColumnHeadersDefaultCellStyle.SelectionForeColor =
                        Color.White;

                    dgvDonantes.ScrollBars = ScrollBars.Both;
                    dgvDonantes.ShowCellToolTips = true;

                    ActualizarContadoresDonantes();
                    FiltrarDonantes();

                    dgvDonantes.ClearSelection();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Error al cargar los donantes: " + MensajeError(ex),
                    "HOMESAFE",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
        }

        private async void EditarDonante(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || operacionEnCurso)
                return;

            if (dgvDonantes.Rows[e.RowIndex].DataBoundItem is not DataRowView fila)
                return;

            int id = Convert.ToInt32(fila["ID"]);
            string nombreOriginal = fila["Nombre"].ToString() ?? "";
            string telefonoOriginal = fila["Telefono"].ToString() ?? "";
            string correoOriginal = fila["Correo"].ToString() ?? "";

            if (!IniciarOperacion())
                return;

            try
            {
                using (Form ventana = new Form())
                {
                    ventana.Text = "HOMESAFE - Editar donante";
                    ventana.ClientSize = new Size(600, 440);
                    ventana.StartPosition = FormStartPosition.CenterParent;
                    ventana.FormBorderStyle = FormBorderStyle.FixedDialog;
                    ventana.MaximizeBox = false;
                    ventana.MinimizeBox = false;
                    ventana.ShowInTaskbar = false;
                    ventana.BackColor = Color.MidnightBlue;
                    ventana.ForeColor = Color.White;
                    ventana.AutoScaleMode = AutoScaleMode.Font;

                    Label marca = new Label();
                    marca.Text = "HOMESAFE";
                    marca.Font = new Font("Segoe UI", 22F, FontStyle.Bold);
                    marca.SetBounds(25, 15, 550, 45);
                    ventana.Controls.Add(marca);

                    Panel linea = new Panel();
                    linea.BackColor = Color.FromArgb(72, 72, 149);
                    linea.SetBounds(25, 65, 550, 1);
                    ventana.Controls.Add(linea);

                    Label titulo = new Label();
                    titulo.Text = $"Editar donante #{id}";
                    titulo.Font = new Font("Segoe UI", 20F, FontStyle.Bold);
                    titulo.SetBounds(25, 75, 550, 40);
                    ventana.Controls.Add(titulo);

                    Panel tarjeta = new Panel();
                    tarjeta.BackColor = Color.FromArgb(41, 41, 128);
                    tarjeta.SetBounds(25, 125, 550, 250);
                    ventana.Controls.Add(tarjeta);

                    TextBox nombre = new TextBox();
                    TextBox telefono = new TextBox();
                    TextBox correo = new TextBox();
                    Label lblNombre = new Label();
                    Label lblTelefono = new Label();
                    Label lblCorreo = new Label();
                    ConfigurarCampoSolicitud(lblNombre, nombre, "Nombre completo *", 20, 15, 510);
                    ConfigurarCampoSolicitud(lblTelefono, telefono, "Teléfono", 20, 85, 510);
                    ConfigurarCampoSolicitud(lblCorreo, correo, "Correo electrónico", 20, 155, 510);
                    tarjeta.Controls.AddRange(new Control[] { lblNombre, nombre, lblTelefono, telefono, lblCorreo, correo });
                    nombre.MaxLength = 100;
                    telefono.MaxLength = 20;
                    correo.MaxLength = 100;
                    nombre.Text = nombreOriginal;
                    telefono.Text = telefonoOriginal;
                    correo.Text = correoOriginal;

                    Button guardar = new Button();
                    Button cancelar = new Button();
                    guardar.Text = "Guardar cambios";
                    cancelar.Text = "Cancelar";
                    ConfigurarBotonSolicitud(guardar, true);
                    ConfigurarBotonSolicitud(cancelar, false);
                    guardar.SetBounds(395, 385, 180, 36);
                    cancelar.SetBounds(265, 385, 115, 36);
                    cancelar.DialogResult = DialogResult.Cancel;
                    ventana.Controls.AddRange(new Control[] { guardar, cancelar });
                    ventana.AcceptButton = guardar;
                    ventana.CancelButton = cancelar;
                    bool guardando = false;
                    ventana.FormClosing += (s, args) => { if (guardando) args.Cancel = true; };

                    guardar.Click += async (s, args) =>
                    {
                        if (guardando)
                            return;

                        string n = nombre.Text.Trim();
                        string t = telefono.Text.Trim();
                        string c = correo.Text.Trim();

                        if (!ValidarNombre(n) || !ValidarTelefono(t) || !ValidarCorreo(c))
                        {
                            MessageBox.Show(ventana, "Verifique el nombre, teléfono y correo electrónico.", "HOMESAFE", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }

                        if (n == nombreOriginal && t == telefonoOriginal && c == correoOriginal)
                        {
                            MessageBox.Show(ventana, "No se realizaron cambios.");
                            return;
                        }

                        if (MessageBox.Show(ventana, "¿Desea guardar los cambios?", "HOMESAFE", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                            return;

                        guardando = true;
                        tarjeta.Enabled = false;
                        guardar.Enabled = false;
                        cancelar.Enabled = false;
                        ventana.UseWaitCursor = true;
                        bool actualizado = false;

                        try
                        {
                            using (SqlConnection conexion = Conexion.ObtenerConexion())
                            {
                                await conexion.OpenAsync();
                                string consulta = @"
                                    UPDATE DONADOR WITH (UPDLOCK, HOLDLOCK)
                                    SET nombre = @nombre, telefono = @telefono, email = @correo
                                    WHERE id_donador = @id
                                    AND NOT EXISTS
                                    (
                                        SELECT 1 FROM DONADOR WITH (UPDLOCK, HOLDLOCK)
                                        WHERE id_donador <> @id
                                        AND ((@telefono IS NOT NULL AND telefono = @telefono)
                                        OR (@correo IS NOT NULL AND LOWER(email) = LOWER(@correo)))
                                    );";
                                using (SqlCommand comando = new SqlCommand(consulta, conexion))
                                {
                                    comando.Parameters.Add("@id", SqlDbType.Int).Value = id;
                                    comando.Parameters.Add("@nombre", SqlDbType.VarChar, 100).Value = n;
                                    comando.Parameters.Add("@telefono", SqlDbType.VarChar, 20).Value = string.IsNullOrWhiteSpace(t) ? DBNull.Value : t;
                                    comando.Parameters.Add("@correo", SqlDbType.VarChar, 100).Value = string.IsNullOrWhiteSpace(c) ? DBNull.Value : c;
                                    actualizado = await comando.ExecuteNonQueryAsync() > 0;
                                }
                            }
                            if (!actualizado)
                                MessageBox.Show(ventana, "El teléfono o correo ya pertenece a otro donante, o el registro ya no existe.", "HOMESAFE", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show(ventana, "Error al editar el donante: " + MensajeError(ex));
                        }
                        finally
                        {
                            guardando = false;
                            tarjeta.Enabled = true;
                            guardar.Enabled = true;
                            cancelar.Enabled = true;
                            ventana.UseWaitCursor = false;
                        }

                        if (actualizado)
                        {
                            ventana.DialogResult = DialogResult.OK;
                            ventana.Close();
                        }
                    };

                    if (ventana.ShowDialog(this) == DialogResult.OK)
                    {
                        await CargarListaDonantes();
                        MostrarNotificacion("Donante actualizado correctamente.");
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al abrir la edición: " + MensajeError(ex));
            }
            finally
            {
                FinalizarOperacion();
            }
        }

        private async void btnActualizarDonantes_Click(object? sender, EventArgs e)
        {
            if (!IniciarOperacion())
                return;

            try
            {
                await CargarListaDonantes();
            }
            finally
            {
                FinalizarOperacion();
            }
        }

        private async void picHistorial_Click(object? sender, EventArgs e)
        {
            await MostrarHistorial();
        }


    }
}
