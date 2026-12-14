using QuanLyPhongTro.DAL;
using QuanLyPhongTro.Models;

namespace QuanLyPhongTro.Forms;

/// <summary>Xe gửi theo hợp đồng. Mỗi dòng là một xe được tính phí giữ xe.</summary>
public class FrmPhuongTien : Form
{
    record ChuXe(int? Id, string Ten);

    readonly HopDong hd;
    readonly DataGridView grid = Ui.NewGrid();
    readonly ComboBox cboChu = new() { DropDownStyle = ComboBoxStyle.DropDownList, DisplayMember = "Ten" };
    readonly TextBox txtBien = new() { MaxLength = 15 };
    readonly ComboBox cboLoai = new() { MaxLength = 30 };

    public FrmPhuongTien(HopDong hd)
    {
        this.hd = hd;
        Text = $"Phương tiện - {hd.MaHD}"; Font = Theme.Co; BackColor = Theme.Nen;
        ClientSize = new Size(760, 480);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;

        var chu = new List<ChuXe> { new(null, hd.NguoiDaiDien) };
        chu.AddRange(hd.NguoiO.Select(n => new ChuXe(n.Id, n.HoTen)));
        cboChu.DataSource = chu;
        cboLoai.Items.AddRange(new object[] { "Xe máy", "Xe điện", "Xe đạp"});
        cboLoai.Text = "Xe máy";

        Theme.StyleGrid(grid);
        grid.RowTemplate.Height = 40;
        Ui.Col(grid, "Chu", "Chủ xe", 45);
        Ui.Col(grid, "BienSoXe", "Biển số", 30);
        Ui.Col(grid, "LoaiXe", "Loại xe", 25);

        var o = Cards.Luoi(3, Cards.Truong("Chủ xe", cboChu), Cards.Truong("Biển số", txtBien), Cards.Truong("Loại xe", cboLoai));
        var btnThem = Cards.NutCongCu("Thêm"); var btnXoa = Cards.NutCongCu("Xóa");
        var nut = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 52, Padding = new Padding(0, 4, 0, 0) };
        nut.Controls.AddRange(new Control[] { btnThem, btnXoa });

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20) };
        body.Controls.Add(grid); body.Controls.Add(nut); body.Controls.Add(o);
        Controls.Add(body);

        Load += (_, _) => Nap();
        btnThem.Click += (_, _) => Them();
        btnXoa.Click += (_, _) => Xoa();
    }

    void Nap()
    {
        try { grid.DataSource = PhuongTienDAL.GetAll(hd.Id); grid.CurrentCell = null; }
        catch (Exception ex) { Ui.Loi(ex); }
    }

    void Them()
    {
        string bien = txtBien.Text.Trim().ToUpper();
        if (bien.Length == 0) { Ui.Canh("Vui lòng nhập biển số (xe đạp có thể ghi \"Không\")."); return; }
        if (cboChu.SelectedItem is not ChuXe c) return;
        try
        {
            if (bien != "KHÔNG" && PhuongTienDAL.GetAll(hd.Id).Any(x => x.BienSoXe == bien))
            { Ui.Canh("Biển số này đã có trong hợp đồng."); return; }
            PhuongTienDAL.Them(hd.Id, c.Id, bien, cboLoai.Text.Trim());
            txtBien.Clear(); Nap();
        }
        catch (Exception ex) { Ui.Loi(ex); }
    }

    void Xoa()
    {
        if (grid.CurrentRow?.DataBoundItem is not XeGui x) { Ui.Canh("Hãy chọn một xe trong danh sách."); return; }
        if (!Ui.Hoi($"Xóa xe {x.BienSoXe}?")) return;
        try { PhuongTienDAL.Xoa(x.Id, hd.Id); Nap(); }
        catch (Exception ex) { Ui.Loi(ex); }
    }
}
