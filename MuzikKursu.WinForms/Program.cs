using MuzikKursu.Infrastructure;

namespace MuzikKursu.WinForms;

internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if (args.Length == 2 && args[0] == "--ui-smoke") return UiSmokeTest.Run(args[1]);
        try
        {
            // SUNUM NOTU: Uygulamanın başında SQLite bağlantısını hazırlama, migration ile tabloları kurma
            var factory = new StoreFactory();
            factory.Initialize();
            // SUNUM NOTU: Factory'yi ana forma gönderme ve uygulamayı başlatma
            System.Windows.Forms.Application.Run(new Form1(factory));
            return 0;
        }
        catch (Exception ex)
        {
            MessageBox.Show("Uygulama başlatılamadı: " + ex.Message, "Müzik Kursu",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return 1;
        }
    }
}
