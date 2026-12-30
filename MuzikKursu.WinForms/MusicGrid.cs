using System.Data;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraGrid.Views.Grid.ViewInfo;
using MuzikKursu.Domain;

namespace MuzikKursu.WinForms;

// GridControl gerçek DevExpress tablosudur. DataTable yalnız ekrandaki satırları taşır;
// kalıcı veriler ve kurallar eski SQLite backend'de kalır.
internal sealed class MusicGrid : GridControl
{
    // SUNUM NOTU: DataTable ekrandaki geçici liste, kalıcı veriler SQLite'ta
    private readonly DataTable table = new();
    public GridView View { get; }
    public DataRowCollection Rows => table.Rows;

    public MusicGrid(string[] headers)
    {
        Dock = DockStyle.Fill;
        LookAndFeel.UseDefaultLookAndFeel = false;
        LookAndFeel.Style = DevExpress.LookAndFeel.LookAndFeelStyle.Flat;
        foreach (string header in headers)
            table.Columns.Add(header, header == "ID" ? typeof(int) : typeof(string));

        // SUNUM NOTU: DevExpress GridControl tablo için, GridView satır ve sütun görünümü için
        View = new GridView(this);
        MainView = View;
        ViewCollection.Add(View);
        // SUNUM NOTU: DataSource ile DataTable'ı tabloya bağlama
        DataSource = table;

        // SUNUM NOTU: Tablo sadece okunabilir, değişiklikler düzenleme formundan yapılıyor
        View.OptionsBehavior.Editable = false;
        View.OptionsBehavior.ReadOnly = true;
        View.OptionsView.ShowGroupPanel = false;
        View.OptionsView.ShowIndicator = false;
        View.OptionsView.EnableAppearanceEvenRow = true;
        View.OptionsSelection.EnableAppearanceFocusedCell = false;
        View.RowHeight = 34;
        View.ColumnPanelRowHeight = 42;
        // SUNUM NOTU: Tablo başlığında ve satırlarda ortak tema renkleri
        View.Appearance.HeaderPanel.BackColor = Theme.Navy;
        View.Appearance.HeaderPanel.ForeColor = Color.White;
        View.Appearance.HeaderPanel.Font = Theme.BoldFont;
        View.Appearance.HeaderPanel.Options.UseBackColor = true;
        View.Appearance.HeaderPanel.Options.UseForeColor = true;
        View.Appearance.HeaderPanel.Options.UseFont = true;
        View.Appearance.Row.Font = Theme.NormalFont;
        View.Appearance.EvenRow.BackColor = Theme.Background;
        View.Appearance.FocusedRow.BackColor = Color.FromArgb(239, 224, 230);
        View.Appearance.FocusedRow.ForeColor = Theme.Navy;
        View.Appearance.FocusedRow.Options.UseBackColor = true;
        View.Appearance.FocusedRow.Options.UseForeColor = true;

        // Sütunları açıkça tanımla; veri bağlama henüz tamamlanmamış olabilir.
        View.OptionsBehavior.AutoPopulateColumns = false;
        int index = 0;
        foreach (string header in headers)
        {
            var column = View.Columns.AddField(header);
            column.Caption = header;
            // SUNUM NOTU: ID sütununu kullanıcıdan gizleme, işlemlerde gerçek ID kullanılacak
            column.Visible = header != "ID";
            if (column.Visible) column.VisibleIndex = index++;
            if (new[] { "Öğrenci", "Kurs", "Ad soyad", "E-posta", "Eğitmen" }.Contains(header))
                column.Width = 135;
            if (new[] { "Ücret", "Ödenen", "Kalan", "Kalan borç", "Tutar" }.Contains(header))
                column.Width = 110;
        }
    }

    public int SelectedId()
    {
        if (View.FocusedRowHandle < 0 || !table.Columns.Contains("ID"))
            throw new DomainException("Önce listeden bir kayıt seçin.");
        // SUNUM NOTU: Seçili satırın ID'sini GridView'dan alma, sıra numarasına göre değil ID ile işlem
        var id = View.GetFocusedRowCellValue("ID");
        if (id is null || id == DBNull.Value)
            throw new DomainException("Önce listeden bir kayıt seçin.");
        return Convert.ToInt32(id);
    }

    public void ClearSelection()
    {
        View.ClearSelection();
        View.FocusedRowHandle = InvalidRowHandle;
    }

    public bool IsDataRowAtCursor()
    {
        GridHitInfo hit = View.CalcHitInfo(PointToClient(Cursor.Position));
        return hit.InRow || hit.InRowCell;
    }
}
