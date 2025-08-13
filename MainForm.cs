using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Vfs.NewUIUploadSync
{
    public partial class MainForm : Form
    {
        public MainForm()
        {
            InitializeComponent();
        }
        private void btnExport_Click(object sender, EventArgs e)
        {
            FileSyncApp exportForm = new FileSyncApp(); // Create an instance of ExportForm
            this.Hide(); // Hide current form
            exportForm.ShowDialog(); // Show the export screen
            this.Show(); // Show the main form again when ExportForm closes
        }

        private void btnImport_Click(object sender, EventArgs e)
        {

            FileSyncImport importForm = new FileSyncImport(); 
            this.Hide(); 
            importForm.ShowDialog(); 
            this.Show();
        }

    }
}
