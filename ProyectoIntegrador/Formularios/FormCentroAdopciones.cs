
using System;
using System.Linq;
using System.Windows.Forms;

namespace ProyectoIntegrador.CentroDeAdopcion
{
    public partial class FormCentroAdopciones : Form
    {
        public FormCentroAdopciones()
        {
            InitializeComponent();
        }

        private void FormCentroAdopciones_Load(object sender, EventArgs e)
        {

        }

        private void buttonVolverInicio1_Click(object sender, EventArgs e)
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

        private void buttonAdoptar1_Click(object sender, EventArgs e)
        {
            ProyectoIntegrador.Formularios.FormSolicitudAdopcion formulario =
                new ProyectoIntegrador.Formularios.FormSolicitudAdopcion();

            formulario.ShowDialog();
        }

        private void button3_Click(object sender, EventArgs e)
        {

        }

        private void label11_Click(object sender, EventArgs e)
        {

        }

        private void button4_Click(object sender, EventArgs e)
        {

        }

        private void pictureBox4_Click(object sender, EventArgs e)
        {

        }
    }
}
