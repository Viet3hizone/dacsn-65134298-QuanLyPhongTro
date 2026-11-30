using System.Globalization;
using QuanLyPhongTro.DAL;
using QuanLyPhongTro.Models;

namespace QuanLyPhongTro.Forms;

/// <summary>Chủ trọ thiết lập đơn giá điện (bậc thang), nước, rác, giữ xe... Hợp đồng mới sẽ chốt theo biểu giá này.</summary>
public class FrmDichVu : Form
{
    static readonly CultureInfo VN = new("vi-VN");
    const int CotPhamVi = 2, CotDonGia = 4;

    readonly DataGridView grid = Ui.NewGrid();
    readonly TextBox txtTen = new(), txtGia = new(), txtDonVi = new(), txtTu = new(), txtDen = new(), txtPhat = new();
    readonly ComboBox cboLoai = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    List<DichVu> ds = new();
    bool dangNap;

    public FrmDichVu()
    {
        Text = "Dịch vụ & đơn giá";
        Font = Theme.Co;
        BackColor = Theme.Nen;

        var title = new Label
        {
            Text = "Dịch vụ & đơn giá",
            Dock = DockStyle.Top,
            Height = 64,
            Padding = new Padding(30, 14, 0, 0),
            Font = new Font("Segoe UI", 18, FontStyle.Bold),
            ForeColor = Theme.Chinh,
            UseMnemonic = false
        };

        cboLoai.Items.AddRange(LoaiDV.Texts);
        cboLoai.SelectedIndex = 0;

        // Bảng
        Theme.StyleGrid(grid);
        grid.RowTemplate.Height = 46;
        Ui.Col(grid, "TenDichVu", "Khoản thu", 22);
        Ui.Col(grid, "LoaiText", "Loại", 10);
        Ui.Col(grid, "PhamVi", "Phạm vi áp dụng", 36);
        Ui.Col(grid, "DonVi", "Đơn vị", 10);
        Ui.Col(grid, "DonGia", "Đơn giá (VNĐ)", 18, "N0");
        grid.Columns[CotDonGia].DefaultCellStyle.FormatProvider = VN;
        grid.Columns[CotDonGia].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
        grid.Columns[CotDonGia].HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
        grid.CellFormatting += (_, e) =>
        {
            if (e.ColumnIndex == CotPhamVi && (e.Value is null || (e.Value is string s && s.Length == 0)))
            { e.Value = "-"; e.FormattingApplied = true; }
        };

        // Thẻ nhập liệu (Dock=Top nên add từ dưới lên): ghi chú, hàng 2, hàng 1
        var card = Cards.The(Padding.Empty);
        card.Dock = DockStyle.Top; card.Height = 224;
        card.Controls.Add(new Label
        {
            Dock = DockStyle.Top,
            Height = 44,
            ForeColor = Theme.ChuPhu,
            Padding = new Padding(0, 6, 0, 0),
            UseMnemonic = false,
            Text = "Điện: nhập mỗi bậc một dòng (Từ mức - Đến mức, để trống Đến mức nếu là bậc cuối). Nước: Đến mức là định mức m³/người, " +
                   "% phụ thu áp dụng khi vượt định mức.\nĐổi đơn giá ở đây chỉ áp dụng cho hợp đồng ký sau, hợp đồng đã ký giữ nguyên giá đã chốt."
        });
        card.Controls.Add(Cards.Luoi(4,
            Cards.Truong("Từ mức (điện: kWh)", txtTu),
            Cards.Truong("Đến mức (điện: kWh, nước: m³/người)", txtDen),
            Cards.Truong("% phụ thu khi vượt định mức (nước)", txtPhat)));
        card.Controls.Add(Cards.Luoi(4,
            Cards.Truong("Tên khoản thu", txtTen), Cards.Truong("Loại", cboLoai),
            Cards.Truong("Đơn giá (VNĐ)", txtGia), Cards.Truong("Đơn vị", txtDonVi)));

        // Thanh công cụ
        var btnThem = Cards.NutCongCu("Thêm"); var btnSua = Cards.NutCongCu("Sửa"); var btnXoa = Cards.NutCongCu("Xóa");
        var btnMoi = Cards.NutCongCu("Làm mới", 100);
        var btnMau = Cards.NutCongCu("Tạo biểu giá mẫu", 170);
        var toolbar = Cards.ThanhCongCu(new Control[] { btnThem, btnSua, btnXoa, btnMoi, btnMau }, Array.Empty<Control>());
        toolbar.Padding = new Padding(0, 8, 0, 4);
        toolbar.Height = 60;

        // Thân trang: bảng (Fill) add trước, rồi thanh công cụ, khoảng cách, thẻ nhập liệu
        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(30, 0, 30, 20) };
        body.Controls.Add(grid);
        body.Controls.Add(toolbar);
        body.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 12 });
        body.Controls.Add(card);

        Controls.Add(body); Controls.Add(title);

        CapNhatLoai();
        Load += (_, _) => LoadData();
        grid.SelectionChanged += (_, _) => ShowSelected();
        cboLoai.SelectedIndexChanged += (_, _) => CapNhatLoai();
        btnMoi.Click += (_, _) => { LoadData(); ClearInputs(); };
        btnThem.Click += (_, _) => Them();
        btnSua.Click += (_, _) => Sua();
        btnXoa.Click += (_, _) => Xoa();
        btnMau.Click += (_, _) => TaoMau();
    }

    DichVu? Current() => grid.CurrentRow?.DataBoundItem as DichVu;

    void LoadData()
    {
        try
        {
            ds = DichVuDAL.GetAll(Session.ChuTroId);
            grid.DataSource = ds;
            grid.CurrentCell = null;
        }
        catch (Exception ex) { Ui.Loi(ex); }
    }

    /// <summary>Bật / tắt các ô theo loại: Điện dùng Từ + Đến mức, Nước dùng Đến mức + % phụ thu, Khác không dùng ô nào.</summary>
    void CapNhatLoai()
    {
        string loai = LoaiDV.FromText(cboLoai.Text);
        txtTu.Enabled = loai == LoaiDV.Dien;
        txtDen.Enabled = loai != LoaiDV.Khac;
        txtPhat.Enabled = loai == LoaiDV.Nuoc;
        if (!txtTu.Enabled) txtTu.Clear();
        if (!txtDen.Enabled) txtDen.Clear();
        if (!txtPhat.Enabled) txtPhat.Clear();
        if (dangNap) return;
        if (txtDonVi.Text is "" or "kWh" or "m³")
            txtDonVi.Text = loai == LoaiDV.Dien ? "kWh" : loai == LoaiDV.Nuoc ? "m³" : "";
    }

    void ShowSelected()
    {
        if (Current() is not DichVu d) { ClearInputs(); return; }
        dangNap = true;
        cboLoai.Text = d.LoaiText;
        CapNhatLoai();
        txtTen.Text = d.TenDichVu;
        txtGia.Text = d.DonGia.ToString("N0", VN);
        txtDonVi.Text = d.DonVi ?? "";
        if (txtTu.Enabled) txtTu.Text = d.TuMuc?.ToString() ?? "";
        if (txtDen.Enabled) txtDen.Text = d.DenMuc?.ToString() ?? "";
        if (txtPhat.Enabled) txtPhat.Text = d.PhanTramPhat.ToString("0.##", CultureInfo.InvariantCulture);
        dangNap = false;
    }

    void ClearInputs()
    {
        dangNap = true;
        txtTen.Clear(); txtGia.Clear(); txtDonVi.Clear(); txtTu.Clear(); txtDen.Clear(); txtPhat.Clear();
        cboLoai.SelectedIndex = 0;
        dangNap = false;
        CapNhatLoai();
    }

    static bool DocMuc(string s, out int? v)
    {
        v = null;
        s = s.Trim();
        if (s.Length == 0) return true;
        if (!int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out int n)) return false;
        v = n;
        return true;
    }

    bool TryRead(out DichVu d, int id = 0)
    {
        d = new DichVu { Id = id, ChuTroId = Session.ChuTroId };
        string ten = txtTen.Text.Trim();
        if (ten.Length == 0 || ten.Length > 50) { Ui.Canh("Tên khoản thu không được để trống (tối đa 50 ký tự)."); return false; }
        if (ds.Any(x => x.Id != id && string.Equals(x.TenDichVu, ten, StringComparison.OrdinalIgnoreCase)))
        { Ui.Canh("Tên khoản thu này đã tồn tại."); return false; }

        string digits = new string(txtGia.Text.Where(char.IsDigit).ToArray());
        if (digits.Length == 0 || digits.Length > 12) { Ui.Canh("Đơn giá phải là số hợp lệ (không âm)."); return false; }

        string donVi = txtDonVi.Text.Trim();
        if (donVi.Length > 20) { Ui.Canh("Đơn vị tối đa 20 ký tự."); return false; }

        int? tu = null, den = null;
        decimal phat = 0;
        if (txtTu.Enabled && !DocMuc(txtTu.Text, out tu)) { Ui.Canh("Từ mức phải là số nguyên không âm (hoặc để trống)."); return false; }
        if (txtDen.Enabled && !DocMuc(txtDen.Text, out den)) { Ui.Canh("Đến mức phải là số nguyên không âm (hoặc để trống)."); return false; }
        if (tu != null && den != null && den < tu) { Ui.Canh("Đến mức không được nhỏ hơn Từ mức."); return false; }
        if (txtPhat.Enabled && txtPhat.Text.Trim().Length > 0)
        {
            if (!decimal.TryParse(txtPhat.Text.Trim().Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out phat)
                || phat < 0 || phat > 999.99m)
            { Ui.Canh("% phụ thu phải là số từ 0 đến 999,99."); return false; }
        }

        d.TenDichVu = ten;
        d.LoaiDichVu = LoaiDV.FromText(cboLoai.Text);
        d.DonGia = decimal.Parse(digits, CultureInfo.InvariantCulture);
        d.DonVi = donVi.Length == 0 ? null : donVi;
        d.TuMuc = tu; d.DenMuc = den; d.PhanTramPhat = phat;
        return true;
    }

    void Them()
    {
        if (!TryRead(out var d)) return;
        try { DichVuDAL.Insert(d); LoadData(); ClearInputs(); }
        catch (Exception ex) { Ui.Loi(ex); }
    }

    void Sua()
    {
        if (Current() is not DichVu cur) { Ui.Canh("Hãy chọn một khoản thu trong danh sách."); return; }
        if (!TryRead(out var d, cur.Id)) return;
        try { DichVuDAL.Update(d); LoadData(); }
        catch (Exception ex) { Ui.Loi(ex); }
    }

    void Xoa()
    {
        if (Current() is not DichVu cur) { Ui.Canh("Hãy chọn một khoản thu trong danh sách."); return; }
        if (!Ui.Hoi($"Xóa khoản thu \"{cur.TenDichVu}\"?\nHợp đồng đã ký không bị ảnh hưởng.")) return;
        try { DichVuDAL.Delete(cur.Id, Session.ChuTroId); LoadData(); ClearInputs(); }
        catch (Exception ex) { Ui.Loi(ex); }
    }

    void TaoMau()
    {
        try
        {
            int them = DichVuDAL.TaoMau(Session.ChuTroId);
            LoadData();
            Ui.Thong(them == 0 ? "Biểu giá mẫu đã có đủ, không thêm gì mới."
                               : $"Đã thêm {them} khoản thu mẫu. Bạn có thể sửa đơn giá cho phù hợp.");
        }
        catch (Exception ex) { Ui.Loi(ex); }
    }
}