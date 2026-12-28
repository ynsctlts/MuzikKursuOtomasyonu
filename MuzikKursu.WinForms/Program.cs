using MuzikKursu.Infrastructure;

namespace MuzikKursu.WinForms;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        try
        {
            var factory = new StoreFactory();
            factory.Initialize();
            System.Windows.Forms.Application.Run(new Form1(factory));
        }
        catch (Exception ex)
        {
            MessageBox.Show("Uygulama başlatılamadı: " + ex.Message, "Müzik Kursu",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
