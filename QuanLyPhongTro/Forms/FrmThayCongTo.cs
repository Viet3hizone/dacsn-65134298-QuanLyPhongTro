using System.ComponentModel;
using System.Globalization;
using QuanLyPhongTro.Models;

namespace QuanLyPhongTro.Forms;

public record ThongTinThay(string Loai, int SoChot, int SoDau, string LyDo);

/// <summary>Ghi nhận việc thay công tơ điện hoặc nước bị hỏng.</summary>
public class FrmThayCongTo : Form
{
    readonly ChiSo s;
    readonly ComboBox cboLoai = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    readonly TextBox txtCu = new() { ReadOnly = true }, txtChot = new(), txtDau = new() { Text = "0" }, txtLyDo = new() { MaxLength = 200 };

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public ThongTinThay? Ket { get; private set; }

    int SoCu => cboLoai.SelectedIndex == 0 ? s.DienCu : s.NuocCu;

    public FrmThayCongTo(ChiSo s, string thang)
    {
        this.s = s;
        Text = $"Thay công tơ - {s.MaPhong} - tháng {thang}";
        Font = Theme.Co; BackColor = Theme.Nen;
        ClientSize = new Size(560, 320);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false; MinimizeBox = false;

        cboLoai.Items.AddRange(new object[] { "Điện", "Nước" });
        cboLoai.SelectedIndexChanged += (_, _) => { txtCu.Text = SoCu.ToString(); txtChot.Clear(); };
        cboLoai.SelectedIndex = 0;

        var body = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20) };
        body.Controls.Add(Cards.Truong("Lý do thay (bắt buộc)", txtLyDo));       // Dock=Top: add từ dưới lên
        body.Controls.Add(Cards.Luoi(2, Cards.Truong("Số chốt khi tháo công tơ cũ", txtChot),
                                        Cards.Truong("Số ban đầu công tơ mới", txtDau)));
        body.Controls.Add(Cards.Luoi(2, Cards.Truong("Loại công tơ", cboLoai), Cards.Truong("Số cũ đầu kỳ", txtCu)));

        var btnLuu = new Button { Text = "Lưu", Size = new Size(90, 40) };
        var btnHuy = new Button { Text = "Hủy", Size = new Size(90, 40), DialogResult = DialogResult.Cancel };
        Theme.NutChinh(btnLuu); Theme.NutPhu(btnHuy);
        var nut = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 60, Padding = new Padding(20, 6, 0, 0) };
        nut.Controls.AddRange(new Control[] { btnLuu, btnHuy });

        Controls.Add(body); Controls.Add(nut);
        AcceptButton = btnLuu; CancelButton = btnHuy;
        btnLuu.Click += (_, _) => Luu();
    }

    static bool DocSo(string t, out int v) =>
        int.TryParse(t.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out v);

    void Luu()
    {
        if (!DocSo(txtChot.Text, out int chot) || chot < SoCu)
        { Ui.Canh($"Số chốt công tơ cũ phải là số nguyên, không nhỏ hơn {SoCu}."); return; }
        if (!DocSo(txtDau.Text, out int dau)) { Ui.Canh("Số ban đầu công tơ mới phải là số nguyên không âm."); return; }
        if (txtLyDo.Text.Trim().Length == 0) { Ui.Canh("Vui lòng nhập lý do thay công tơ."); return; }
        Ket = new ThongTinThay(cboLoai.SelectedIndex == 0 ? "Dien" : "Nuoc", chot, dau, txtLyDo.Text.Trim());
        DialogResult = DialogResult.OK;
    }
}
