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
            // SUNUM NOTU: Burada SQLite bağlantısını hazırlıyorum; Initialize migration'ları uygulayıp tablo şemasını kurar.
            var factory = new StoreFactory();
            factory.Initialize();
            // SUNUM NOTU: Ana pencereyi açıyorum ve veritabanı bağlantı fabrikasını ekrana aktarıyorum.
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
