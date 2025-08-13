using System;
using System.Windows.Forms;

namespace Vfs.NewUIUploadSync
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm()); // Ensure this runs
        }
    }


}