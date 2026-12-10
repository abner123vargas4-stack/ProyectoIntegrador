
using System;
using System.Drawing;
using System.Windows.Forms;

namespace ProyectoIntegrador.Formularios
{
    public partial class FormDetallesGato : Form
    {

        public FormDetallesGato(
            string nombre,
            string codigo,
            Image fotografia,
            string sexo,
            string edad,
            string esterilizacion,
            string descripcion)
        {
            InitializeComponent();
            ConstruirInterfaz();

            PictureBox foto = (PictureBox)this.Controls.Find("fotoGato", true)[0]; ;
            foto.Image = fotografia;

            ((Label)this.Controls.Find("lblNombre", true)[0]).Text = nombre;
            ((Label)this.Controls.Find("lblCodigo", true)[0]).Text = "Código: " + codigo;
            ((Label)this.Controls.Find("lblSexo", true)[0]).Text = "Sexo: " + sexo;
            ((Label)this.Controls.Find("lblEdad", true)[0]).Text = "Edad: " + edad;
            ((Label)this.Controls.Find("lblEsterilizacion", true)[0]).Text = "Esterilización: " + esterilizacion;
            ((Label)this.Controls.Find("lblDescripcion", true)[0]).Text = descripcion;
        }


        private void ConstruirInterfaz()
        {
            this.Text = "Detalles del gatito - Mishin";
            this.Size = new Size(900, 650);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = Color.White;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Font = new Font("Segoe UI", 10);


            // ENCABEZADO
            Panel encabezado = new Panel();
            encabezado.Size = new Size(900, 110);
            encabezado.Location = new Point(0, 0);
            encabezado.BackColor = Color.FromArgb(1, 7, 54);

            Label titulo = new Label();
            titulo.Text = "Detalles del gatito";
            titulo.Font = new Font("Segoe UI", 25, FontStyle.Bold);
            titulo.ForeColor = Color.White;
            titulo.AutoSize = true;
            titulo.Location = new Point(30, 20);

            Label subtitulo = new Label();
            subtitulo.Text = "Conoce más sobre tu próximo compañero";
            subtitulo.Font = new Font("Segoe UI", 11);
            subtitulo.ForeColor = Color.LightGray;
            subtitulo.AutoSize = true;
            subtitulo.Location = new Point(35, 68);

            encabezado.Controls.Add(titulo);
            encabezado.Controls.Add(subtitulo);

            this.Controls.Add(encabezado);


            // FOTOGRAFÍA DEL GATITO
            Panel panelFoto = new Panel();
            panelFoto.Size = new Size(350, 390);
            panelFoto.Location = new Point(35, 140);
            panelFoto.BackColor = Color.FromArgb(240, 242, 247);

            PictureBox fotoGato = new PictureBox();
            fotoGato.Name = "fotoGato";
            fotoGato.Size = new Size(320, 360);
            fotoGato.Location = new Point(15, 15);
            fotoGato.SizeMode = PictureBoxSizeMode.Zoom;
            fotoGato.BackColor = Color.White;

            panelFoto.Controls.Add(fotoGato);
            this.Controls.Add(panelFoto);


            // INFORMACIÓN DEL GATITO
            Panel panelDatos = new Panel();
            panelDatos.Size = new Size(450, 390);
            panelDatos.Location = new Point(410, 140);
            panelDatos.BackColor = Color.FromArgb(240, 242, 247);

            Label lblNombre = new Label();
            lblNombre.Name = "lblNombre";
            lblNombre.Text = "Nombre del gatito";
            lblNombre.Font = new Font("Segoe UI", 22, FontStyle.Bold);
            lblNombre.ForeColor = Color.FromArgb(1, 7, 54);
            lblNombre.Location = new Point(20, 20);
            lblNombre.AutoSize = true;

            Label lblCodigo = new Label();
            lblCodigo.Name = "lblCodigo";
            lblCodigo.Text = "Código: GAT001";
            lblCodigo.Font = new Font("Segoe UI", 10);
            lblCodigo.ForeColor = Color.Gray;
            lblCodigo.Location = new Point(25, 65);
            lblCodigo.AutoSize = true;

            panelDatos.Controls.Add(lblNombre);
            panelDatos.Controls.Add(lblCodigo);

            this.Controls.Add(panelDatos);


            // DATOS PRINCIPALES

            Label lblSexo = new Label();
            lblSexo.Name = "lblSexo";
            lblSexo.Text = "Sexo: No especificado";
            lblSexo.Font = new Font("Segoe UI", 11);
            lblSexo.Location = new Point(25, 115);
            lblSexo.AutoSize = true;

            Label lblEdad = new Label();
            lblEdad.Name = "lblEdad";
            lblEdad.Text = "Edad: No especificada";
            lblEdad.Font = new Font("Segoe UI", 11);
            lblEdad.Location = new Point(25, 155);
            lblEdad.AutoSize = true;

            Label lblEsterilizacion = new Label();
            lblEsterilizacion.Name = "lblEsterilizacion";
            lblEsterilizacion.Text = "Esterilización: No especificada";
            lblEsterilizacion.Font = new Font("Segoe UI", 11);
            lblEsterilizacion.Location = new Point(25, 195);
            lblEsterilizacion.AutoSize = true;

            panelDatos.Controls.Add(lblSexo);
            panelDatos.Controls.Add(lblEdad);
            panelDatos.Controls.Add(lblEsterilizacion);


            // DESCRIPCIÓN DEL GATITO

            Label lblDescripcionTitulo = new Label();
            lblDescripcionTitulo.Text = "Sobre este gatito:";
            lblDescripcionTitulo.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            lblDescripcionTitulo.ForeColor = Color.FromArgb(1, 7, 54);
            lblDescripcionTitulo.Location = new Point(25, 245);
            lblDescripcionTitulo.AutoSize = true;

            Label lblDescripcion = new Label();
            lblDescripcion.Name = "lblDescripcion";
            lblDescripcion.Text = "Aquí aparecerá la historia y personalidad del gatito.";
            lblDescripcion.Font = new Font("Segoe UI", 10);
            lblDescripcion.ForeColor = Color.DimGray;
            lblDescripcion.Location = new Point(25, 280);
            lblDescripcion.Size = new Size(400, 85);

            panelDatos.Controls.Add(lblDescripcionTitulo);
            panelDatos.Controls.Add(lblDescripcion);


            // BOTÓN VOLVER

            Button btnVolver = new Button();
            btnVolver.Text = "Volver al catálogo";
            btnVolver.Size = new Size(180, 42);
            btnVolver.Location = new Point(35, 555);
            btnVolver.BackColor = Color.FromArgb(1, 7, 54);
            btnVolver.ForeColor = Color.White;
            btnVolver.FlatStyle = FlatStyle.Flat;
            btnVolver.Cursor = Cursors.Hand;
            btnVolver.Click += (sender, e) => this.Close();

            this.Controls.Add(btnVolver);


            // BOTÓN SOLICITAR ADOPCIÓN
            Button btnSolicitar = new Button();
            btnSolicitar.Text = "Solicitar adopción";
            btnSolicitar.Size = new Size(200, 45);
            btnSolicitar.Location = new Point(410, 555);
            btnSolicitar.BackColor = Color.FromArgb(35, 150, 100);
            btnSolicitar.ForeColor = Color.White;
            btnSolicitar.FlatStyle = FlatStyle.Flat;
            btnSolicitar.FlatAppearance.BorderSize = 0;
            btnSolicitar.Font = new Font("Segoe UI", 10, FontStyle.Bold);
            btnSolicitar.Cursor = Cursors.Hand;

            btnSolicitar.Click += (sender, e) =>
            {
                MessageBox.Show(
                    "¡Gracias por tu interés! Próximamente podrás completar tu solicitud de adopción.",
                    "Solicitud de adopción",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            };

            this.Controls.Add(btnSolicitar);

        }
    }
}
