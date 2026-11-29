namespace QuanLyPhongTro.Forms;

/// <summary>Màu, font và hàm style dùng chung để giao diện khớp mockup.</summary>
public static class Theme
{
    // Màu ước lượng từ mockup. Muốn chính xác 100% thì dùng eyedropper lấy lại rồi sửa tại đây (1 chỗ duy nhất).
    public static readonly Color Chinh      = Color.FromArgb(31, 94, 168);    // xanh tiêu đề, nút chính
    public static readonly Color Nen        = Color.FromArgb(239, 239, 239);  // nền form
    public static readonly Color HeaderBang = Color.FromArgb(230, 236, 245);  // nền header bảng
    public static readonly Color Vien       = Color.FromArgb(208, 211, 216);  // viền, đường kẻ
    public static readonly Color ChuPhu     = Color.FromArgb(110, 110, 110);  // chữ ghi chú xám

    public static readonly Font Co  = new("Segoe UI", 10.5f);
    public static readonly Font Dam = new("Segoe UI", 10.5f, FontStyle.Bold);

    public static void NutChinh(Button b)
    {
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.UseVisualStyleBackColor = false;
        b.BackColor = Chinh; b.ForeColor = Color.White;
        b.Font = Co; b.Cursor = Cursors.Hand;
    }

    public static void NutPhu(Button b)
    {
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderColor = Vien;
        b.UseVisualStyleBackColor = false;
        b.BackColor = Color.FromArgb(225, 225, 225); b.ForeColor = Color.Black;
        b.Font = Co; b.Cursor = Cursors.Hand;
    }

    /// <summary>Header xanh nhạt chữ đậm, dòng cao, đường kẻ mảnh, bỏ tooltip và dòng chọn xanh chói.</summary>
    public static void StyleGrid(DataGridView g)
    {
        g.BackgroundColor = Color.White;
        g.BorderStyle = BorderStyle.FixedSingle;
        g.EnableHeadersVisualStyles = false;   // bắt buộc, nếu không màu header bị Windows bỏ qua
        g.RowHeadersVisible = false;
        g.AllowUserToAddRows = false;
        g.AllowUserToResizeRows = false;
        g.ReadOnly = true;
        g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        g.CellBorderStyle = DataGridViewCellBorderStyle.Single;
        g.GridColor = Vien;
        g.ShowCellToolTips = false;

        g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        g.ColumnHeadersHeight = 46;
        g.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        var h = g.ColumnHeadersDefaultCellStyle;
        h.BackColor = HeaderBang; h.ForeColor = Color.Black;
        h.SelectionBackColor = HeaderBang; h.SelectionForeColor = Color.Black;
        h.Font = Dam;
        h.Padding = new Padding(8, 0, 8, 0);

        g.RowTemplate.Height = 58;
        var d = g.DefaultCellStyle;
        d.Font = Co;
        d.Padding = new Padding(8, 0, 8, 0);
        d.SelectionBackColor = Color.FromArgb(235, 242, 252);
        d.SelectionForeColor = Color.Black;
    }

    /// <summary>Chiều cao bảng vừa đủ số dòng (tối đa toiDa dòng), giống mockup.</summary>
    public static void VuaDuDong(DataGridView g, int toiDa = 8)
    {
        int dong = Math.Min(g.Rows.Count, toiDa);
        g.Height = g.ColumnHeadersHeight + dong * g.RowTemplate.Height + 2;
    }
}
