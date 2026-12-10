

using ProyectoIntegrador.Formularios;
using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ProyectoIntegrador.CentroDeAdopcion
{
    public partial class FormCentroAdopciones : Form
    {
        public FormCentroAdopciones()
        {
            InitializeComponent();

            ConstruirInterfaz();
        }


        private void ConstruirInterfaz()
        {
            this.Controls.Clear();

            this.Text = "Centro de Adopciones - Mishin";
            this.Size = new Size(1184, 711);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.FromArgb(1, 7, 54);
            this.Font = new Font("Segoe UI", 10);

            // ENCABEZADO
            Panel encabezado = new Panel();
            encabezado.Dock = DockStyle.Top;
            encabezado.Height = 120;
            encabezado.BackColor = Color.FromArgb(1, 7, 54);

            Label titulo = new Label();
            titulo.Text = "Centro de Adopciones";
            titulo.Font = new Font("Segoe UI", 25, FontStyle.Bold);
            titulo.ForeColor = Color.White;
            titulo.AutoSize = true;
            titulo.Location = new Point(35, 20);

            Label subtitulo = new Label();
            subtitulo.Text = "Encuentra a tu nuevo compañero de vida";
            subtitulo.Font = new Font("Segoe UI", 11);
            subtitulo.ForeColor = Color.LightGray;
            subtitulo.AutoSize = true;
            subtitulo.Location = new Point(40, 75);

            Button volver = new Button();
            volver.Text = "Volver al inicio";
            volver.Size = new Size(145, 40);
            volver.Location = new Point(990, 38);
            volver.BackColor = Color.White;
            volver.ForeColor = Color.FromArgb(1, 7, 54);
            volver.FlatStyle = FlatStyle.Flat;
            volver.Cursor = Cursors.Hand;
            volver.Click += (sender, e) => VolverAlInicio();

            encabezado.Controls.Add(titulo);
            encabezado.Controls.Add(subtitulo);
            encabezado.Controls.Add(volver);

            this.Controls.Add(encabezado);

            // CONTENEDOR DEL CATÁLOGO
            FlowLayoutPanel catalogo = new FlowLayoutPanel();
            catalogo.Name = "flpCatalogo";
            catalogo.Location = new Point(25, 185);
            catalogo.Size = new Size(1115, 455);
            catalogo.BackColor = Color.FromArgb(1, 7, 54);
            catalogo.AutoScroll = true;
            catalogo.WrapContents = true;
            catalogo.FlowDirection = FlowDirection.LeftToRight;
            catalogo.Padding = new Padding(10);

            this.Controls.Add(catalogo);


            // BOTONES DE ADMINISTRACIÓN
            Button btnAgregar = new Button();
            btnAgregar.Text = "+ Añadir gato";
            btnAgregar.Size = new Size(140, 38);
            btnAgregar.Location = new Point(790, 135);
            btnAgregar.BackColor = Color.White;
            btnAgregar.ForeColor = Color.FromArgb(1, 7, 54);
            btnAgregar.FlatStyle = FlatStyle.Flat;
            btnAgregar.Cursor = Cursors.Hand;

            Button btnQuitar = new Button();
            btnQuitar.Text = "- Quitar gato";
            btnQuitar.Size = new Size(140, 38);
            btnQuitar.Location = new Point(945, 135);
            btnQuitar.BackColor = Color.FromArgb(170, 45, 55);
            btnQuitar.ForeColor = Color.White;
            btnQuitar.FlatStyle = FlatStyle.Flat;
            btnQuitar.Cursor = Cursors.Hand;

            this.Controls.Add(btnAgregar);
            this.Controls.Add(btnQuitar);


            // CREAR TARJETAS DE GATITOS

            CrearTarjeta(
                "Mamy",
                "GAT001",
                Properties.Resources.GAT001,
                "Hembra",
                "Por confirmar",
                "Por confirmar",
                "Rescatada junto a sus crías recién nacidas. Fue acogida en Mishin para recibir cuidados y encontrar un hogar seguro."
            );
            CrearTarjeta(
                "Taranjosito",
                "GAT002",
                Properties.Resources.GAT002,
                "Por confirmar",
                "Por confirmar",
                "Por confirmar",
                "Información sobre su historia y personalidad pendiente de confirmar."
            );
            CrearTarjeta(
                "Nena de Mamy",
                "GAT003",
                Properties.Resources.GAT003,
                "Hembra",
                "Por confirmar",
                "Por confirmar",
                "Es una de las crías de Mamy. Su información sobre personalidad y cuidados está pendiente de completar."
            );




            CrearTarjeta(
                "Bebe beis",
                "GAT004",
                Properties.Resources.GAT004,
                "Por confirmar",
                "Por confirmar",
                "Por confirmar",
                "Información sobre su historia, personalidad y cuidados pendiente de confirmar."
            );
            CrearTarjeta(
                "Batman",
                "GAT005",
                Properties.Resources.GAT005,
                "Por confirmar",
                "Por confirmar",
                "Por confirmar",
                "Información sobre su historia, personalidad y cuidados pendiente de confirmar."
            );
            CrearTarjeta(
                "Bebote (Lémur)",
                "GAT006",
                Properties.Resources.GAT006,
                "Por confirmar",
                "Por confirmar",
                "Por confirmar",
                "Información sobre su historia, personalidad y cuidados pendiente de confirmar."
            );




            CrearTarjeta(
                "Figaro",
                "GAT007",
                Properties.Resources.GAT007,
                "Por confirmar",
                "Por confirmar",
                "Por confirmar",
                "Información sobre su historia, personalidad y cuidados pendiente de confirmar."
            );
            CrearTarjeta(
                "Bebote de Mamy",
                "GAT008",
                Properties.Resources.GAT008,
                "Por confirmar",
                "Por confirmar",
                "Por confirmar",
                "No se deja agarrar fácilmente, pero es un buen apoyo emocional para otros gatos. Necesita paciencia y un hogar que respete su espacio."
            );
            CrearTarjeta(
                "Cleo",
                "GAT009",
                Properties.Resources.GAT009,
                "Hembra",
                "1 año",
                "Por confirmar",
                "Es una gata que forma parte de la familia de Mishin. Tiene una hija adoptiva y una hijita muy amorosa. Su historia refleja el vínculo que puede formarse entre gatos."
            );




            CrearTarjeta(
                "Pulguita",
                "GAT010",
                Properties.Resources.GAT010,
                "Por confirmar",
                "Por confirmar",
                "Por confirmar",
                "Pulguita ya fue adoptada. Su ficha puede conservarse como parte del historial de Mishin."
            );
            CrearTarjeta(
                "Luna",
                "GAT011",
                Properties.Resources.GAT011,
                "Por confirmar",
                "Por confirmar",
                "Por confirmar",
                "Información sobre su historia, personalidad y cuidados pendiente de confirmar."
            );
            CrearTarjeta(
                "Che",
                "GAT012",
                Properties.Resources.GAT012,
                "Por confirmar",
                "Por confirmar",
                "Por confirmar",
                "Información sobre su historia, personalidad y cuidados pendiente de confirmar."
            );


            CrearTarjeta(
                "Golda",
                "GAT013",
                Properties.Resources.GAT013,
                "Por confirmar",
                "2 años",
                "Por confirmar",
                "Forma parte de los gatitos rescatados junto a la familia de Cleo. Su historia y personalidad están pendientes de completar."
            );

            CrearTarjeta(
                "Cerquilla",
                "GAT014",
                Properties.Resources.GAT014,
                "Hembra",
                "Entre 2 y 4 años",
                "Por confirmar",
                "Es una gatita muy tranquila, le encanta el Churu y suele recibir molestias de las otras gatas. Necesita un hogar tranquilo y cariñoso."
            );
            CrearTarjeta(
                "Picolino",
                "GAT015",
                Properties.Resources.GAT015,
                "Macho",
                "9 meses",
                "Sí",
                "Es un gato de gran tamaño, muy manso y tranquilo. Está esterilizado y puede ser un excelente compañero."
            );




            CrearTarjeta(
                "Malita Mayor",
                "GAT016",
                Properties.Resources.GAT016,
                "Por confirmar",
                "9 meses",
                "Sí",
                "Es una gatita de 9 meses, esterilizada y vacunada. Está bajo el cuidado de Mishin y busca un hogar responsable."
            );
            CrearTarjeta(
                "Pelusa",
                "GAT017",
                Properties.Resources.GAT017,
                "Por confirmar",
                "9 meses",
                "Sí",
                "Es una gatita de 9 meses, esterilizada y vacunada. Se encuentra bajo el cuidado de Mishin."
            );
            CrearTarjeta(
                "Negrita",
                "GAT018",
                Properties.Resources.GAT018,
                "Hembra",
                "9 meses",
                "Sí",
                "Es una gatita de 9 meses, esterilizada y vacunada. Se encuentra bajo el cuidado de Mishin."
            );




            CrearTarjeta(
                "Negrito",
                "GAT019",
                Properties.Resources.GAT019,
                "Macho",
                "Por confirmar",
                "Por confirmar",
                "Información sobre su edad, personalidad y cuidados pendiente de confirmar."
            );
            CrearTarjeta(
                "Clefy",
                "GAT020",
                Properties.Resources.GAT020,
                "Por confirmar",
                "Por confirmar",
                "Por confirmar",
                "Información sobre su historia, personalidad y cuidados pendiente de confirmar."
            );
            CrearTarjeta(
                "Orejones",
                "GAT021",
                Properties.Resources.GAT021,
                "Por confirmar",
                "2 meses y medio",
                "No aplica por ahora",
                "Forma parte de un grupo de cuatro bebés. Son gatitos juguetones que todavía necesitan cuidados y atención mientras crecen."
            );



            CrearTarjeta(
                "Señora Gata Chismosa",
                "GAT022",
                Properties.Resources.GAT022,
                "Hembra",
                "Por confirmar",
                "Por confirmar",
                "Es conocida como la Señora Gata Chismosa. Suele observar lo que sucede desde el balcón."
            );
            CrearTarjeta(
                "Mamita",
                "GAT023",
                Properties.Resources.GAT023,
                "Hembra",
                "Por confirmar",
                "Por confirmar",
                "Es una mamá muy amorosa y cuidadosa. Tuvo cinco bebés, es muy limpia y los atiende constantemente. Sus crías estarán disponibles para adopción cuando cumplan tres meses."
            );
            CrearTarjeta(
                "Gatito rescatado",
                "GAT024",
                Properties.Resources.GAT024,
                "Por confirmar",
                "Por confirmar",
                "Por confirmar",
                "Información sobre su nombre, historia y características pendiente de identificar."
            );



        }

        private void CrearTarjeta(
            string nombre,
            string codigo,
            Image fotografia,
            string sexo,
            string edad,
            string esterilizacion,
            string descripcion)

        {
            FlowLayoutPanel catalogo = this.Controls
                .Find("flpCatalogo", true)
                .FirstOrDefault() as FlowLayoutPanel;

            if (catalogo == null)
                return;

            Panel tarjeta = new Panel();
            tarjeta.Size = new Size(245, 300);
            tarjeta.BackColor = Color.White;
            tarjeta.Margin = new Padding(12);

            PictureBox foto = new PictureBox();
            foto.Size = new Size(215, 165);
            foto.Location = new Point(15, 12);
            foto.SizeMode = PictureBoxSizeMode.Zoom;
            foto.Image = fotografia;

            Label lblNombre = new Label();
            lblNombre.Text = nombre;
            lblNombre.Font = new Font("Segoe UI", 13, FontStyle.Bold);
            lblNombre.ForeColor = Color.FromArgb(1, 7, 54);
            lblNombre.Location = new Point(15, 185);
            lblNombre.AutoSize = true;

            Label lblCodigo = new Label();
            lblCodigo.Text = codigo;
            lblCodigo.Font = new Font("Segoe UI", 9);
            lblCodigo.ForeColor = Color.Gray;
            lblCodigo.Location = new Point(15, 215);
            lblCodigo.AutoSize = true;

            Button btnDetalles = new Button();
            btnDetalles.Text = "Ver detalles";
            btnDetalles.Size = new Size(110, 35);
            btnDetalles.Location = new Point(15, 250);
            btnDetalles.BackColor = Color.FromArgb(1, 7, 54);
            btnDetalles.ForeColor = Color.White;
            btnDetalles.FlatStyle = FlatStyle.Flat;

            btnDetalles.Cursor = Cursors.Hand;

            btnDetalles.Click += (sender, e) =>
            {
                FormDetallesGato detalles = new FormDetallesGato(
                    nombre,
                    codigo,
                    fotografia,
                    sexo,
                    edad,
                    esterilizacion,
                    descripcion
                );

                detalles.ShowDialog();
            };

            tarjeta.Controls.Add(foto);
            tarjeta.Controls.Add(lblNombre);
            tarjeta.Controls.Add(lblCodigo);
            tarjeta.Controls.Add(btnDetalles);

            catalogo.Controls.Add(tarjeta);
        }

        private void VolverAlInicio()
        {
            ProyectoIntegrador.Formularios.FrmMenuPrincipal menu =
                Application.OpenForms
                .OfType<ProyectoIntegrador.Formularios.FrmMenuPrincipal>()
                .FirstOrDefault();

            if (menu != null)
            {
                menu.Show();
                this.Close();
            }
        }
        // MÉTODOS PARA CONSERVAR LOS EVENTOS DEL DISEÑADOR

        private void FormCentroAdopciones_Load(object sender, EventArgs e) { }

        private void buttonVolverInicio1_Click(object sender, EventArgs e)
        {
            VolverAlInicio();
        }

        private void buttonAdoptar1_Click(object sender, EventArgs e) { }

        private void button3_Click(object sender, EventArgs e) { }

        private void label11_Click(object sender, EventArgs e) { }

        private void button4_Click(object sender, EventArgs e) { }

        private void pictureBox4_Click(object sender, EventArgs e) { }

        private void flpGatosfondo_Paint(object sender, PaintEventArgs e) { }
    }
}
