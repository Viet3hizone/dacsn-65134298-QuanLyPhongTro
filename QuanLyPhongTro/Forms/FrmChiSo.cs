using QuanLyPhongTro.DAL;
using QuanLyPhongTro.Models;

namespace QuanLyPhongTro.Forms;

public class FrmChiSo : Form
{
    readonly DataGridView grid = Ui.NewGrid();
    readonly DateTimePicker dtpThang = new() { Format = DateTimePickerFormat.Custom, CustomFormat = "MM/yyyy", ShowUpDown = true, Width = 140 };
    List<ChiSo> ds = new();

    public FrmChiSo()
    {
        Text = "Chỉ số điện nước"; Font = Theme.Co; BackColor = Theme.Nen;
        var title = new Label { Text = Text, Dock = DockStyle.Top, Height = 64, Padding = new Padding(30, 14, 0, 0),
            Font = new Font("Segoe UI", 18, FontStyle.Bold), ForeColor = Theme.Chinh };

        Theme.StyleGrid(grid);
        grid.RowTemplate.Height = 46;
        Ui.Col(grid, "MaPhong", "Phòng", 20);
        Ui.Col(grid, "DienCu", "Điện cũ", 20);
        Ui.Col(grid, "DienMoi", "Điện mới", 20);
        Ui.Col(grid, "NuocCu", "Nước cũ", 20);
        Ui.Col(grid, "NuocMoi", "Nước mới", 20);
        Ui.Col(grid, "DienCongThem", "Điện công tơ cũ", 20);
        Ui.Col(grid, "NuocCongThem", "Nước công tơ cũ", 20);
        grid.ReadOnly = false;
        grid.EditMode = DataGridViewEditMode.EditOnEnter;
        grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
        foreach (DataGridViewColumn col in grid.Columns) col.ReadOnly = true;
        foreach (int i in new[] { 2, 4 })
        {
            grid.Columns[i].ReadOnly = false;
            grid.Columns[i].DefaultCellStyle.BackColor = Color.FromArgb(255, 251, 230);
            grid.Columns[i].DefaultCellStyle.DataSourceNullValue = null;
        }
        grid.DataBindingComplete += (_, _) =>
        {
            foreach (DataGridViewRow r in grid.Rows)
                if (r.DataBoundItem is ChiSo { Khoa: true }) { r.ReadOnly = true; r.DefaultCellStyle.ForeColor = Theme.ChuPhu; }
        };
        grid.DataError += (_, e) => { Ui.Canh("Chỉ số phải là số nguyên."); e.ThrowException = false; };

        var btnLuu = Cards.NutCongCu("Lưu chỉ số", 130);
        var btnThay = Cards.NutCongCu("Thay công tơ", 140);
        var toolbar = Cards.ThanhCongCu(new Control[] { new Label { Text = "Tháng:", AutoSize = true, Margin = new Padding(0, 10, 8, 0) }, dtpThang, btnLuu, btnThay }, Array.Empty<Control>());
        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(30, 0, 30, 20) };
        body.Controls.Add(grid);
        Controls.Add(body); Controls.Add(toolbar); Controls.Add(title);

        Load += (_, _) => Nap();
        dtpThang.ValueChanged += (_, _) => Nap();
        btnLuu.Click += (_, _) => Luu();
        btnThay.Click += (_, _) => Thay();
    }

    void Nap()
    {
        try { ds = HoaDonDAL.GetChiSo(Session.ChuTroId, dtpThang.Value.Month, dtpThang.Value.Year); grid.DataSource = ds; }
        catch (Exception ex) { Ui.Loi(ex); }
    }

    void Thay()
    {
        if (grid.CurrentRow?.DataBoundItem is not ChiSo s) { Ui.Canh("Hãy chọn một phòng."); return; }
        if (s.Khoa) { Ui.Canh("Tháng này đã thu tiền hoặc đã có tháng sau. Hãy chọn tháng sau để ghi thay công tơ."); return; }
        var d = dtpThang.Value;
        using var f = new FrmThayCongTo(s, d.ToString("MM/yyyy"));
        if (f.ShowDialog(this) != DialogResult.OK || f.Ket is not { } k) return;
        try
        {
            HoaDonDAL.ThayCongTo(s, d.Month, d.Year, k.Loai, k.SoChot, k.SoDau, k.LyDo);
            Ui.Thong("Đã ghi thay công tơ. Hãy nhập lại chỉ số điện và nước của phòng này rồi bấm Lưu chỉ số.");
            Nap();
        }
        catch (Exception ex) { Ui.Loi(ex); }
    }

    void Luu()
    {
        if (!grid.EndEdit()) return;
        var d = dtpThang.Value;
        if (d.Year * 12 + d.Month > DateTime.Today.Year * 12 + DateTime.Today.Month) { Ui.Canh("Không ghi chỉ số cho tháng tương lai."); return; }
        var ghi = ds.Where(s => !s.Khoa && (s.DienMoi != null || s.NuocMoi != null)).ToList();
        var sai = ghi.FirstOrDefault(s => s.DienMoi == null || s.NuocMoi == null || s.DienMoi < s.DienCu || s.NuocMoi < s.NuocCu);
        if (sai != null) { Ui.Canh($"Phòng {sai.MaPhong}: nhập đủ điện, nước và số mới không được nhỏ hơn số cũ."); return; }
        try { Ui.Thong($"Đã lưu {HoaDonDAL.LuuChiSo(ghi, d.Month, d.Year)} phòng. Phòng đổi chỉ số cần lập lại hóa đơn."); Nap(); }
        catch (Exception ex) { Ui.Loi(ex); }
    }
}