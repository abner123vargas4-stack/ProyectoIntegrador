using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Text;
using System.Text;
using System.Windows.Forms;

namespace ProyectoIntegrador.Formularios
{
    public partial class FrmMenuPrincipal : Form
    {
        public FrmMenuPrincipal()
        {
            InitializeComponent();
        }

        private void FrmMenuPrincipal_Load(object sender, EventArgs e)
        {
            
        }

        private void btnAdopcion_Click(object sender, EventArgs e)
        {
            CentroDeAdopcion.FormCentroAdopciones formulario =
                new CentroDeAdopcion.FormCentroAdopciones();

            formulario.Show();
            this.Hide();
        }

        private void btnAlmacen_Click(object sender, EventArgs e)
        {
            almacen almacenForm = new almacen();
            almacenForm.Show();
            this.Hide();
        }


        private void btnDonaciones_Click(object sender, EventArgs e)
        {
            ProyectoIntegrador.FrmSolicitudes solicitudes = new ProyectoIntegrador.FrmSolicitudes();
            solicitudes.ShowDialog(this);
        }

    }
}
