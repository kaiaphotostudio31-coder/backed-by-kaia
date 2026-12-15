// Backed by Kaia - backup SD card untuk studio foto
// Satu file C# (WinForms, .NET Framework 4.x - sudah ada di Windows 10/11).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Backed by Kaia")]
[assembly: System.Reflection.AssemblyProduct("Backed by Kaia")]
[assembly: System.Reflection.AssemblyVersion("1.2.1.0")]

namespace BackedByKaia
{
    static class Program
    {
        public const string NamaSinyal = "BackedByKaia_TampilkanJendela";

        [STAThread]
        static void Main(string[] args)
        {
            bool baru;
            using (var mutex = new Mutex(true, "BackedByKaia_SatuAplikasi", out baru))
            {
                if (!baru)
                {
                    // Aplikasi sudah jalan: minta jendela yang ada untuk muncul, lalu keluar.
                    try { using (var ev = EventWaitHandle.OpenExisting(NamaSinyal)) ev.Set(); } catch { }
                    return;
                }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                bool diamDiam = args.Any(a => a.Equals("--tray", StringComparison.OrdinalIgnoreCase));
                Application.Run(new MainForm(!diamDiam));
            }
        }
    }

    class Settings
    {
        public string Tujuan = "";
        public string Cadangan = "";
        public bool HanyaBaru = true;
        public bool MulaiWindows = true;
        public List<Acara> Acara = new List<Acara>();
        public const int MaksTampil = 4;

        static string Dir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "BackedByKaia"); } }
        static string FilePath { get { return Path.Combine(Dir, "pengaturan.txt"); } }
        public static string HistoryPath { get { return Path.Combine(Dir, "riwayat.txt"); } }

        public static Settings Load()
        {
            var s = new Settings();
            try
            {
                if (File.Exists(FilePath))
                    foreach (var line in File.ReadAllLines(FilePath, Encoding.UTF8))
                    {
                        int i = line.IndexOf('=');
                        if (i < 0) continue;
                        string k = line.Substring(0, i), v = line.Substring(i + 1);
                        if (k == "tujuan") s.Tujuan = v;
                        else if (k == "cadangan") s.Cadangan = v;
                        else if (k == "hanyabaru") s.HanyaBaru = v != "0";
                        else if (k == "mulaiwindows") s.MulaiWindows = v != "0";
                        else if (k == "acara")
                        {
                            int j = v.LastIndexOf('|');
                            string nm = j < 0 ? v : v.Substring(0, j);
                            if (nm.Trim() != "") s.Acara.Add(new Acara { Nama = nm.Trim(), Tampil = j < 0 || v.Substring(j + 1) != "0" });
                        }
                    }
            }
            catch { }
            if (s.Acara.Count == 0)
            {
                s.Acara.Add(new Acara { Nama = "Pas Foto", Tampil = true });
                s.Acara.Add(new Acara { Nama = "Self Photo", Tampil = true });
                s.Acara.Add(new Acara { Nama = "Wisuda", Tampil = true });
                s.Acara.Add(new Acara { Nama = "Wedding", Tampil = false });
            }
            if (!s.Acara.Any(a => a.Tampil)) s.Acara[0].Tampil = true;
            if (s.Tujuan == "")
                s.Tujuan = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Backup Studio");
            return s;
        }

        // Daftarkan / hapus dari daftar aplikasi yang ikut jalan saat Windows menyala
        public void TerapkanMulaiWindows()
        {
            try
            {
                using (var key = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run", true))
                {
                    if (key == null) return;
                    if (MulaiWindows) key.SetValue("BackedByKaia", "\"" + Application.ExecutablePath + "\" --tray");
                    else if (key.GetValue("BackedByKaia") != null) key.DeleteValue("BackedByKaia");
                }
            }
            catch { }
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                var baris = new List<string> { "tujuan=" + Tujuan, "cadangan=" + Cadangan, "hanyabaru=" + (HanyaBaru ? "1" : "0"), "mulaiwindows=" + (MulaiWindows ? "1" : "0") };
                foreach (var a in Acara) baris.Add("acara=" + a.Nama + "|" + (a.Tampil ? "1" : "0"));
                File.WriteAllLines(FilePath, baris, Encoding.UTF8);
            }
            catch { }
        }
    }

    class Acara
    {
        public string Nama; public bool Tampil;
        public override string ToString() { return Nama; }
    }

    // Jendela kecil untuk mengetik nama event
    class IsiNamaForm : Form
    {
        readonly Isian isi = new Isian();
        public string Hasil;
        public IsiNamaForm(string judul, string awal)
        {
            Text = judul; Font = Gaya.F(10f); BackColor = Gaya.Latar;
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent; ClientSize = new Size(400, 170);
            Controls.Add(new Label { Text = judul, Font = Gaya.F(13f, FontStyle.Bold, true), ForeColor = Gaya.Teks, AutoSize = true, Location = new Point(20, 16), BackColor = Gaya.Latar });
            isi.Font = Gaya.F(11.5f); isi.SetBounds(20, 56, 360, 42); isi.Box.Text = awal ?? "";
            isi.Box.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Simpan(); } else if (e.KeyCode == Keys.Escape) Close(); };
            Controls.Add(isi);
            var batal = new TombolPil { Text = "Batal", Isi = Color.FromArgb(232, 232, 237), IsiHover = Color.FromArgb(220, 220, 226), Tulisan = Gaya.Teks, Font = Gaya.F(10f) };
            batal.SetBounds(160, 116, 100, 36); batal.Click += delegate { Close(); };
            var ok = new TombolPil { Text = "Simpan", Font = Gaya.F(10f, FontStyle.Bold, true) };
            ok.SetBounds(270, 116, 110, 36); ok.Click += delegate { Simpan(); };
            Controls.Add(batal); Controls.Add(ok);
            Shown += delegate { isi.Box.Focus(); isi.Box.SelectAll(); };
        }
        void Simpan()
        {
            var bad = Path.GetInvalidFileNameChars();
            var t = new string(isi.Box.Text.Where(c => Array.IndexOf(bad, c) < 0).ToArray());
            t = System.Text.RegularExpressions.Regex.Replace(t, @"\s+", " ").Trim().TrimEnd('.');
            if (t == "") { isi.Box.Focus(); return; }
            Hasil = t; DialogResult = DialogResult.OK; Close();
        }
        public static string Tanya(IWin32Window owner, string judul, string awal)
        {
            using (var f = new IsiNamaForm(judul, awal)) return f.ShowDialog(owner) == DialogResult.OK ? f.Hasil : null;
        }
    }

    class SourceItem
    {
        public string Path; public string Judul; public string Ket;
    }

    // ======================= gaya tampilan =======================
    static class Gaya
    {
        public static readonly Color Latar = Color.FromArgb(245, 245, 247);
        public static readonly Color Kartu = Color.White;
        public static readonly Color Garis = Color.FromArgb(229, 229, 234);
        public static readonly Color Teks = Color.FromArgb(29, 29, 31);
        public static readonly Color Teks2 = Color.FromArgb(110, 110, 115);
        public static readonly Color Aksen = Color.FromArgb(0, 122, 255);
        public static readonly Color AksenGelap = Color.FromArgb(0, 100, 215);
        public static readonly Color Isian = Color.FromArgb(242, 242, 247);
        public static readonly Color Hijau = Color.FromArgb(52, 199, 89);
        public static readonly Color Oranye = Color.FromArgb(255, 149, 0);
        public static readonly Color Merah = Color.FromArgb(255, 59, 48);

        static string family;
        public static Font F(float size, FontStyle st = FontStyle.Regular, bool display = false)
        {
            if (family == null)
            {
                var names = new HashSet<string>(FontFamily.Families.Select(f => f.Name));
                family = names.Contains("Segoe UI Variable Text") ? "Segoe UI Variable Text" : "Segoe UI";
            }
            string fam = family;
            if (display && st == FontStyle.Bold)
            {
                // Semibold terasa lebih "Apple" daripada Bold biasa
                var names = new HashSet<string>(FontFamily.Families.Select(f => f.Name));
                if (names.Contains("Segoe UI Variable Display Semib")) { fam = "Segoe UI Variable Display Semib"; st = FontStyle.Regular; }
                else if (names.Contains("Segoe UI Semibold")) { fam = "Segoe UI Semibold"; st = FontStyle.Regular; }
            }
            return new Font(fam, size, st);
        }

        public static GraphicsPath Bulat(RectangleF r, float rad)
        {
            var p = new GraphicsPath();
            float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
            if (d <= 0) { p.AddRectangle(r); return p; }
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Halus(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        }
    }

    // Kartu putih bersudut membulat dengan bayangan halus
    class Kartu : Panel
    {
        public Color Warna = Gaya.Kartu;
        public float Radius = 14;
        public Kartu() { DoubleBuffered = true; BackColor = Gaya.Kartu; Padding = new Padding(18); }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var g = e.Graphics; Gaya.Halus(g);
            g.Clear(Parent != null ? Parent.BackColor : Gaya.Latar);
            var r = new RectangleF(1, 1, Width - 3, Height - 4);
            using (var sh = Gaya.Bulat(new RectangleF(r.X, r.Y + 2, r.Width, r.Height), Radius))
            using (var b = new SolidBrush(Color.FromArgb(14, 0, 0, 0))) g.FillPath(b, sh);
            using (var p = Gaya.Bulat(r, Radius))
            {
                using (var b = new SolidBrush(Warna)) g.FillPath(b, p);
                using (var pen = new Pen(Color.FromArgb(10, 0, 0, 0))) g.DrawPath(pen, p);
            }
        }
    }

    // Tombol bentuk pil
    class TombolPil : Control
    {
        public Color Isi = Gaya.Aksen, IsiHover = Gaya.AksenGelap, Tulisan = Color.White;
        bool hover, tekan;
        public TombolPil()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            Cursor = Cursors.Hand; BackColor = Color.Transparent;
        }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; tekan = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { tekan = true; Invalidate(); base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { tekan = false; Invalidate(); base.OnMouseUp(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnTextChanged(EventArgs e) { Invalidate(); base.OnTextChanged(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Gaya.Halus(g);
            g.Clear(Parent != null ? Parent.BackColor : Gaya.Latar);
            Color c = !Enabled ? Color.FromArgb(Isi.A, Blend(Isi, Color.White, 0.45f)) : (tekan ? Blend(IsiHover, Color.Black, 0.1f) : hover ? IsiHover : Isi);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var p = Gaya.Bulat(r, Height / 2f)) using (var b = new SolidBrush(c)) g.FillPath(b, p);
            TextRenderer.DrawText(g, Text, Font, ClientRectangle, Enabled ? Tulisan : Color.FromArgb(235, Tulisan),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        }
        public static Color Blend(Color a, Color b, float t)
        {
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }
    }

    // Tombol teks (seperti tautan)
    class TombolTeks : Label
    {
        public TombolTeks() { ForeColor = Gaya.Aksen; Cursor = Cursors.Hand; AutoSize = true; BackColor = Color.Transparent; }
        protected override void OnMouseEnter(EventArgs e) { ForeColor = Gaya.AksenGelap; base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { ForeColor = Gaya.Aksen; base.OnMouseLeave(e); }
    }

    // Pilihan segmen (Pas Foto | Self Photo)
    class Segmen : Control
    {
        public string[] Pilihan = new string[0];
        int idx;
        public event EventHandler Berubah;
        public int Index { get { return idx; } set { if (idx != value) { idx = value; Invalidate(); if (Berubah != null) Berubah(this, EventArgs.Empty); } } }
        public Segmen()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Cursor = Cursors.Hand; TabStop = true;
        }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (Pilihan.Length > 0) Index = Math.Max(0, Math.Min(Pilihan.Length - 1, e.X * Pilihan.Length / Math.Max(1, Width)));
            Focus(); base.OnMouseDown(e);
        }
        protected override bool IsInputKey(Keys k) { return k == Keys.Left || k == Keys.Right || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left) Index = Math.Max(0, idx - 1);
            if (e.KeyCode == Keys.Right) Index = Math.Min(Pilihan.Length - 1, idx + 1);
            base.OnKeyDown(e);
        }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Gaya.Halus(g);
            g.Clear(Parent != null ? Parent.BackColor : Gaya.Kartu);
            var r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            using (var p = Gaya.Bulat(r, 10)) using (var b = new SolidBrush(Color.FromArgb(232, 232, 237))) g.FillPath(b, p);
            if (Pilihan.Length == 0) return;
            float w = (Width - 6f) / Pilihan.Length;
            var sel = new RectangleF(3 + idx * w, 3, w, Height - 7);
            using (var sh = Gaya.Bulat(new RectangleF(sel.X, sel.Y + 1, sel.Width, sel.Height), 8)) using (var b = new SolidBrush(Color.FromArgb(22, 0, 0, 0))) g.FillPath(b, sh);
            using (var p = Gaya.Bulat(sel, 8)) using (var b = new SolidBrush(Color.White)) g.FillPath(b, p);
            for (int i = 0; i < Pilihan.Length; i++)
            {
                var cr = new Rectangle((int)(3 + i * w), 0, (int)w, Height);
                var col = !Enabled ? Gaya.Teks2 : (i == idx ? Gaya.Teks : Gaya.Teks2);
                using (var f = Gaya.F(Font.Size, i == idx ? FontStyle.Bold : FontStyle.Regular, true))
                    TextRenderer.DrawText(g, Pilihan[i], f, cr, col, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            }
        }
    }

    // Kotak isian membulat berwarna abu-abu muda
    class Isian : Panel
    {
        public readonly TextBox Box = new TextBox();
        bool fokus;
        public Isian()
        {
            DoubleBuffered = true; BackColor = Gaya.Isian; Padding = new Padding(14, 0, 14, 0);
            Box.BorderStyle = BorderStyle.None; Box.BackColor = Gaya.Isian; Box.ForeColor = Gaya.Teks;
            Controls.Add(Box);
            Box.GotFocus += delegate { fokus = true; Invalidate(); };
            Box.LostFocus += delegate { fokus = false; Invalidate(); };
            Cursor = Cursors.IBeam;
            Click += delegate { Box.Focus(); };
        }
        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            Box.Font = Font;
            Box.SetBounds(Padding.Left, (Height - Box.PreferredHeight) / 2 + 1, Width - Padding.Horizontal, Box.PreferredHeight);
        }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var g = e.Graphics; Gaya.Halus(g);
            g.Clear(Parent != null ? Parent.BackColor : Gaya.Kartu);
            var r = new RectangleF(1.5f, 1.5f, Width - 3.5f, Height - 3.5f);
            using (var p = Gaya.Bulat(r, 10))
            {
                using (var b = new SolidBrush(Gaya.Isian)) g.FillPath(b, p);
                if (fokus) using (var pen = new Pen(Color.FromArgb(150, Gaya.Aksen), 2f)) g.DrawPath(pen, p);
            }
        }
    }

    // Progress bar tipis membulat
    class Progres : Control
    {
        int val;
        public Color Warna = Gaya.Aksen;
        public int Value { get { return val; } set { val = Math.Max(0, Math.Min(100, value)); Invalidate(); } }
        public Progres() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Gaya.Halus(g);
            g.Clear(Parent != null ? Parent.BackColor : Gaya.Latar);
            var r = new RectangleF(0, 0, Width - 1, Height - 1);
            using (var p = Gaya.Bulat(r, Height / 2f)) using (var b = new SolidBrush(Color.FromArgb(226, 226, 231))) g.FillPath(b, p);
            if (val > 0)
            {
                var f = new RectangleF(0, 0, Math.Max(Height, (Width - 1) * val / 100f), Height - 1);
                using (var p = Gaya.Bulat(f, Height / 2f)) using (var b = new SolidBrush(Warna)) g.FillPath(b, p);
            }
        }
    }

    // Lingkaran ikon (✓ / ! / kartu)
    class Ikon : Control
    {
        public Color Warna = Gaya.Aksen; public string Jenis = "kartu";
        public Ikon() { SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true); }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Gaya.Halus(g);
            g.Clear(Parent != null ? Parent.BackColor : Gaya.Kartu);
            float s = Math.Min(Width, Height) - 1;
            if (Jenis == "kartu")
            {
                using (var p = Gaya.Bulat(new RectangleF(0, 0, s, s), s * 0.26f)) using (var b = new SolidBrush(Color.FromArgb(28, Warna))) g.FillPath(b, p);
                // gambar kartu SD sederhana
                float w = s * 0.42f, h = s * 0.52f, x = (s - w) / 2, y = (s - h) / 2, cut = w * 0.3f;
                using (var p = new GraphicsPath())
                {
                    p.AddLine(x + cut, y, x + w, y); p.AddLine(x + w, y, x + w, y + h); p.AddLine(x + w, y + h, x, y + h);
                    p.AddLine(x, y + h, x, y + cut); p.CloseFigure();
                    using (var b = new SolidBrush(Warna)) g.FillPath(b, p);
                }
                using (var pen = new Pen(Color.White, Math.Max(1.2f, s * 0.035f)))
                    for (int i = 0; i < 3; i++) { float lx = x + w * 0.38f + i * w * 0.2f; g.DrawLine(pen, lx, y + h * 0.12f, lx, y + h * 0.32f); }
                return;
            }
            using (var b = new SolidBrush(Warna)) g.FillEllipse(b, 0, 0, s, s);
            using (var pen = new Pen(Color.White, s * 0.1f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                if (Jenis == "ok") g.DrawLines(pen, new[] { new PointF(s * 0.28f, s * 0.52f), new PointF(s * 0.44f, s * 0.67f), new PointF(s * 0.72f, s * 0.36f) });
                else { g.DrawLine(pen, s / 2, s * 0.27f, s / 2, s * 0.55f); g.DrawLine(pen, s / 2, s * 0.72f, s / 2, s * 0.73f); }
            }
        }
    }

    // Saklar ala iOS (pil hijau dengan bulatan putih)
    class Saklar : Control
    {
        bool on;
        public event EventHandler Berubah;
        public Func<bool, bool> Boleh;   // dipanggil sebelum berubah; false = batal
        public bool Checked { get { return on; } set { if (on != value) { on = value; Invalidate(); } } }
        public Saklar()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            Cursor = Cursors.Hand; Size = new Size(46, 28);
        }
        protected override void OnClick(EventArgs e)
        {
            base.OnClick(e);
            if (Boleh != null && !Boleh(!on)) return;
            on = !on; Invalidate();
            if (Berubah != null) Berubah(this, EventArgs.Empty);
        }
        public static void Gambar(Graphics g, RectangleF r, bool on)
        {
            using (var p = Gaya.Bulat(r, r.Height / 2)) using (var b = new SolidBrush(on ? Gaya.Hijau : Color.FromArgb(220, 220, 225))) g.FillPath(b, p);
            float d = r.Height - 4, x = on ? r.Right - d - 2 : r.X + 2;
            using (var b = new SolidBrush(Color.FromArgb(30, 0, 0, 0))) g.FillEllipse(b, x, r.Y + 3, d, d);
            using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, x, r.Y + 2, d, d);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Gaya.Halus(g);
            g.Clear(Parent != null ? Parent.BackColor : Gaya.Kartu);
            Gambar(g, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), on);
        }
    }

    // Daftar event: baris membulat, saklar di kanan
    class DaftarAcara : Control
    {
        public List<Acara> Sumber = new List<Acara>();
        public int Terpilih = -1;
        public Func<Acara, bool, bool> Boleh;
        public event EventHandler Berubah;
        int geser; const int TinggiBaris = 46;
        public DaftarAcara()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = true;
        }
        Rectangle Baris(int i) { return new Rectangle(0, i * (TinggiBaris + 6) - geser, Width - 1, TinggiBaris); }
        RectangleF Tombol(Rectangle b) { return new RectangleF(b.Right - 14 - 46, b.Y + (b.Height - 28) / 2f, 46, 28); }
        int MaksGeser { get { return Math.Max(0, Sumber.Count * (TinggiBaris + 6) - 6 - Height); } }
        public void Pastikan(int i)
        {
            if (i < 0) return;
            var b = Baris(i);
            if (b.Top < 0) geser += b.Top; else if (b.Bottom > Height) geser += b.Bottom - Height;
            geser = Math.Max(0, Math.Min(MaksGeser, geser)); Invalidate();
        }
        protected override void OnMouseWheel(MouseEventArgs e) { geser = Math.Max(0, Math.Min(MaksGeser, geser - e.Delta / 3)); Invalidate(); base.OnMouseWheel(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            for (int i = 0; i < Sumber.Count; i++)
            {
                var b = Baris(i);
                if (!b.Contains(e.Location)) continue;
                Terpilih = i;
                var t = Tombol(b); t.Inflate(6, 6);
                if (t.Contains(e.Location))
                {
                    var a = Sumber[i];
                    if (Boleh == null || Boleh(a, !a.Tampil)) { a.Tampil = !a.Tampil; if (Berubah != null) Berubah(this, EventArgs.Empty); }
                }
                break;
            }
            Invalidate(); base.OnMouseDown(e);
        }
        protected override bool IsInputKey(Keys k) { return k == Keys.Up || k == Keys.Down || base.IsInputKey(k); }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Up && Terpilih > 0) { Terpilih--; Pastikan(Terpilih); }
            if (e.KeyCode == Keys.Down && Terpilih < Sumber.Count - 1) { Terpilih++; Pastikan(Terpilih); }
            base.OnKeyDown(e);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; Gaya.Halus(g);
            g.Clear(Parent != null ? Parent.BackColor : Gaya.Kartu);
            for (int i = 0; i < Sumber.Count; i++)
            {
                var b = Baris(i);
                if (b.Bottom < 0 || b.Top > Height) continue;
                bool sel = i == Terpilih;
                using (var p = Gaya.Bulat(new RectangleF(b.X + 0.5f, b.Y + 0.5f, b.Width - 1, b.Height - 1), 12))
                {
                    using (var br = new SolidBrush(sel ? Color.FromArgb(232, 240, 255) : Gaya.Isian)) g.FillPath(br, p);
                    if (sel) using (var pen = new Pen(Color.FromArgb(140, Gaya.Aksen), 1.5f)) g.DrawPath(pen, p);
                }
                var a = Sumber[i];
                var tr = new Rectangle(b.X + 16, b.Y, b.Width - 16 - 80, b.Height);
                using (var f = Gaya.F(11f, sel ? FontStyle.Bold : FontStyle.Regular, true))
                    TextRenderer.DrawText(g, a.Nama, f, tr, Gaya.Teks, TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                Saklar.Gambar(g, Tombol(b), a.Tampil);
            }
        }
    }

    // ======================= jendela pengaturan =======================
    class PengaturanForm : Form
    {
        readonly Settings st;
        Label lblTujuan = new Label(), lblCadangan = new Label();
        public PengaturanForm(Settings s)
        {
            st = s;
            Text = "Pengaturan"; Font = Gaya.F(10f); BackColor = Gaya.Latar;
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false; ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent; ClientSize = new Size(940, 540);

            var judul = new Label { Text = "Pengaturan", Font = Gaya.F(18f, FontStyle.Bold, true), ForeColor = Gaya.Teks, AutoSize = true, Location = new Point(24, 20), BackColor = Gaya.Latar };
            Controls.Add(judul);

            int y = 72;
            var k1 = Bagian("Simpan foto ke", "Semua folder customer dibuat di sini.", lblTujuan, "Ganti…", y, delegate
            {
                var p = MainForm.PilihFolder(this, "Pilih folder utama untuk menyimpan backup", st.Tujuan);
                if (p != null) { st.Tujuan = p; st.Save(); Isi(); }
            }, null);
            y += k1.Height + 14;

            var k2 = Bagian("Backup kedua", "Opsional. Misalnya hardisk eksternal.", lblCadangan, "Pilih…", y, delegate
            {
                var p = MainForm.PilihFolder(this, "Pilih folder backup kedua", st.Cadangan);
                if (p != null) { st.Cadangan = p; st.Save(); Isi(); }
            }, delegate { st.Cadangan = ""; st.Save(); Isi(); });
            y += k2.Height + 14;

            var k3 = new Kartu(); k3.SetBounds(20, y, 480, 150); Controls.Add(k3);
            var sk1 = BarisSaklar(k3, 14, "Lewati foto yang sudah dicopy", "Berguna kalau kartu tidak diformat tiap customer.", st.HanyaBaru);
            sk1.Berubah += delegate { st.HanyaBaru = sk1.Checked; st.Save(); };
            var pemisah = new Panel { BackColor = Gaya.Garis }; pemisah.SetBounds(18, 74, k3.Width - 36, 1); k3.Controls.Add(pemisah);
            var sk2 = BarisSaklar(k3, 86, "Jalan otomatis saat Windows menyala", "Menunggu di pojok kanan bawah, muncul saat kartu dicolok.", st.MulaiWindows);
            sk2.Berubah += delegate { st.MulaiWindows = sk2.Checked; st.Save(); st.TerapkanMulaiWindows(); };

            BuatKartuAcara(new Rectangle(520, 72, 400, 72 + 104 + 14 + 104 + 14 + 150 - 72));

            var ok = new TombolPil { Text = "Selesai", Font = Gaya.F(10.5f, FontStyle.Bold, true) };
            ok.SetBounds(ClientSize.Width - 140, ClientSize.Height - 58, 120, 38);
            ok.Click += delegate { Close(); };
            Controls.Add(ok);
            Isi();
        }

        Saklar BarisSaklar(Control k, int y, string judul, string ket, bool nilai)
        {
            k.Controls.Add(new Label { Text = judul, Font = Gaya.F(10.5f, FontStyle.Bold, true), ForeColor = Gaya.Teks, AutoSize = true, Location = new Point(18, y), BackColor = Gaya.Kartu });
            k.Controls.Add(new Label { Text = ket, ForeColor = Gaya.Teks2, AutoSize = true, Location = new Point(18, y + 24), BackColor = Gaya.Kartu });
            var sk = new Saklar { Checked = nilai, BackColor = Gaya.Kartu };
            sk.Location = new Point(k.Width - 18 - sk.Width, y + 10);
            k.Controls.Add(sk);
            return sk;
        }

        DaftarAcara daftar = new DaftarAcara();
        Label lblJumlah = new Label();

        void BuatKartuAcara(Rectangle r)
        {
            var k = new Kartu(); k.Bounds = r; Controls.Add(k);
            k.Controls.Add(new Label { Text = "Jenis foto / event", Font = Gaya.F(10.5f, FontStyle.Bold, true), ForeColor = Gaya.Teks, AutoSize = true, Location = new Point(18, 14), BackColor = Gaya.Kartu });
            k.Controls.Add(new Label { Text = "Nyalakan yang tampil di layar depan (maks. " + Settings.MaksTampil + ").\nSisanya ada di pilihan \"Lainnya\".", ForeColor = Gaya.Teks2, AutoSize = true, Location = new Point(18, 38), BackColor = Gaya.Kartu });

            daftar.SetBounds(18, 84, r.Width - 36, r.Height - 84 - 58);
            daftar.Sumber = st.Acara;
            daftar.Boleh = (a, nilai) =>
            {
                int jumlah = st.Acara.Count(x => x.Tampil);
                if (nilai && jumlah >= Settings.MaksTampil) { Info("Maksimal " + Settings.MaksTampil + " event yang tampil di layar depan.\nMatikan salah satu dulu."); return false; }
                if (!nilai && jumlah <= 1) { Info("Minimal satu event harus tampil di layar depan."); return false; }
                return true;
            };
            daftar.Berubah += delegate { st.Save(); HitungJumlah(); };
            k.Controls.Add(daftar);

            int y = r.Height - 46, posX = 18;
            var abu = Color.FromArgb(232, 232, 237); var abuHover = Color.FromArgb(220, 220, 226);
            Action<string, EventHandler, Color, Color, Color, int> tombol = (t, h, isi, hover, tulisan, lebar) =>
            {
                var b = new TombolPil { Text = t, Isi = isi, IsiHover = hover, Tulisan = tulisan, Font = Gaya.F(9.5f, FontStyle.Bold, true), BackColor = Gaya.Kartu };
                b.SetBounds(posX, y, lebar, 32); b.Click += h; k.Controls.Add(b); posX += lebar + 8;
            };
            tombol("+ Tambah", delegate { Tambah(); }, Gaya.Aksen, Gaya.AksenGelap, Color.White, 92);
            tombol("Ganti nama", delegate { GantiNama(); }, abu, abuHover, Gaya.Teks, 96);
            tombol("↑", delegate { Geser(-1); }, abu, abuHover, Gaya.Teks, 40);
            tombol("↓", delegate { Geser(1); }, abu, abuHover, Gaya.Teks, 40);
            tombol("Hapus", delegate { Hapus(); }, Color.FromArgb(255, 235, 234), Color.FromArgb(255, 222, 220), Gaya.Merah, r.Width - 18 - posX);
            lblJumlah.SetBounds(r.Width - 18 - 120, 16, 120, 22); lblJumlah.TextAlign = ContentAlignment.TopRight;
            lblJumlah.ForeColor = Gaya.Teks2; lblJumlah.BackColor = Gaya.Kartu; k.Controls.Add(lblJumlah);
            IsiDaftar(0);
        }

        void Info(string m) { MessageBox.Show(this, m, "Backed by Kaia", MessageBoxButtons.OK, MessageBoxIcon.Information); }

        void IsiDaftar(int pilih)
        {
            daftar.Sumber = st.Acara;
            daftar.Terpilih = st.Acara.Count == 0 ? -1 : Math.Max(0, Math.Min(pilih, st.Acara.Count - 1));
            daftar.Pastikan(daftar.Terpilih);
            daftar.Invalidate();
            HitungJumlah();
        }

        void HitungJumlah() { lblJumlah.Text = st.Acara.Count(x => x.Tampil) + " dari " + Settings.MaksTampil + " tampil"; }

        bool NamaSudahAda(string n, Acara kecuali)
        {
            if (st.Acara.Any(a => a != kecuali && a.Nama.Equals(n, StringComparison.OrdinalIgnoreCase))) { Info("Event \"" + n + "\" sudah ada."); return true; }
            return false;
        }

        void Tambah()
        {
            var n = IsiNamaForm.Tanya(this, "Tambah event", "");
            if (n == null || NamaSudahAda(n, null)) return;
            st.Acara.Add(new Acara { Nama = n, Tampil = st.Acara.Count(x => x.Tampil) < Settings.MaksTampil });
            st.Save(); IsiDaftar(st.Acara.Count - 1);
        }

        void GantiNama()
        {
            int i = daftar.Terpilih; if (i < 0) return;
            var a = st.Acara[i];
            var n = IsiNamaForm.Tanya(this, "Ganti nama event", a.Nama);
            if (n == null || NamaSudahAda(n, a)) return;
            a.Nama = n; st.Save(); IsiDaftar(i);
        }

        void Geser(int arah)
        {
            int i = daftar.Terpilih, j = i + arah;
            if (i < 0 || j < 0 || j >= st.Acara.Count) return;
            var a = st.Acara[i]; st.Acara[i] = st.Acara[j]; st.Acara[j] = a;
            st.Save(); IsiDaftar(j);
        }

        void Hapus()
        {
            int i = daftar.Terpilih; if (i < 0) return;
            if (st.Acara.Count <= 1) { Info("Minimal harus ada satu event."); return; }
            var a = st.Acara[i];
            if (MessageBox.Show(this, "Hapus event \"" + a.Nama + "\"?\n\nFolder foto yang sudah ada tidak ikut terhapus.", "Backed by Kaia", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            st.Acara.RemoveAt(i);
            if (!st.Acara.Any(x => x.Tampil)) st.Acara[0].Tampil = true;
            st.Save(); IsiDaftar(i);
        }

        Kartu Bagian(string judul, string ket, Label nilai, string tombol, int y, EventHandler klik, EventHandler matikan)
        {
            var k = new Kartu(); k.SetBounds(20, y, 480, 104); Controls.Add(k);
            k.Controls.Add(new Label { Text = judul, Font = Gaya.F(10.5f, FontStyle.Bold, true), ForeColor = Gaya.Teks, AutoSize = true, Location = new Point(18, 14), BackColor = Gaya.Kartu });
            k.Controls.Add(new Label { Text = ket, ForeColor = Gaya.Teks2, AutoSize = true, Location = new Point(18, 38), BackColor = Gaya.Kartu });
            nilai.SetBounds(18, 66, 300, 22); nilai.AutoEllipsis = true; nilai.ForeColor = Gaya.Teks; nilai.BackColor = Gaya.Kartu;
            k.Controls.Add(nilai);
            var t = new TombolTeks { Text = tombol, Font = Gaya.F(10f, FontStyle.Bold, true), BackColor = Gaya.Kartu };
            t.Click += klik; k.Controls.Add(t);
            t.Location = new Point(k.Width - 18 - t.PreferredWidth, 66);
            if (matikan != null)
            {
                var m = new TombolTeks { Text = "Matikan", BackColor = Gaya.Kartu, ForeColor = Gaya.Merah };
                m.MouseEnter += delegate { m.ForeColor = Gaya.Merah; }; m.MouseLeave += delegate { m.ForeColor = Gaya.Merah; };
                m.Click += matikan; k.Controls.Add(m);
                m.Location = new Point(t.Left - 16 - m.PreferredWidth, 66);
                nilai.Width = m.Left - 30;
            }
            return k;
        }

        void Isi()
        {
            lblTujuan.Text = st.Tujuan;
            lblCadangan.Text = st.Cadangan == "" ? "Tidak dipakai" : st.Cadangan;
            lblCadangan.ForeColor = st.Cadangan == "" ? Gaya.Teks2 : Gaya.Teks;
        }
    }

    // ======================= jendela utama =======================
    class MainForm : Form
    {
        Settings settings = Settings.Load();
        List<SourceItem> sumberList = new List<SourceItem>();
        SourceItem sumber;

        Kartu kartuSumber = new Kartu(), kartuForm = new Kartu(), kartuHasil = new Kartu();
        Ikon ikonSumber = new Ikon(), ikonHasil = new Ikon();
        Label lblSumber = new Label(), lblSumberKet = new Label();
        TombolTeks btnGantiSumber = new TombolTeks();
        Segmen segJenis = new Segmen();
        Isian txtNama = new Isian();
        Label lblPreview = new Label();
        TombolPil btnMulai = new TombolPil();
        Progres bar = new Progres();
        Label lblStatus = new Label();
        Label lblHasil = new Label(), lblHasilKet = new Label();
        TombolTeks btnBuka = new TombolTeks();
        string lastFolder;
        volatile bool running;

        NotifyIcon tray = new NotifyIcon();
        bool bolehTampil, keluarSungguhan, sudahInfoTray;
        HashSet<string> driveDikenal = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        EventWaitHandle sinyal;

        public MainForm() : this(true) { }

        public MainForm(bool tampil)
        {
            bolehTampil = tampil;
            Text = "Backed by Kaia";
            Font = Gaya.F(10f);
            ForeColor = Gaya.Teks;
            BackColor = Gaya.Latar;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            ClientSize = new Size(560, 640);
            AutoScaleMode = AutoScaleMode.Dpi;

            const int X = 24, W = 512;

            // --- judul ---
            var judul = new Label { Text = "Backup Kartu SD", Font = Gaya.F(22f, FontStyle.Bold, true), ForeColor = Gaya.Teks, AutoSize = true, Location = new Point(X - 2, 22), BackColor = Gaya.Latar };
            var sub = new Label { Text = DateTime.Today.ToString("dddd, d MMMM yyyy", new System.Globalization.CultureInfo("id-ID")), ForeColor = Gaya.Teks2, AutoSize = true, Location = new Point(X, 64), BackColor = Gaya.Latar };
            var gear = new TombolPil { Text = "⚙  Pengaturan", Isi = Color.FromArgb(232, 232, 237), IsiHover = Color.FromArgb(220, 220, 226), Tulisan = Gaya.Teks, Font = Gaya.F(9.5f) };
            gear.SetBounds(X + W - 132, 30, 132, 32);
            gear.Click += delegate { BukaPengaturan(); };
            Controls.Add(judul); Controls.Add(sub); Controls.Add(gear);

            // --- kartu sumber ---
            kartuSumber.SetBounds(X, 100, W, 78);
            ikonSumber.SetBounds(18, 17, 44, 44); ikonSumber.BackColor = Gaya.Kartu;
            lblSumber.SetBounds(76, 16, 330, 24); lblSumber.Font = Gaya.F(11.5f, FontStyle.Bold, true); lblSumber.AutoEllipsis = true; lblSumber.UseMnemonic = false; lblSumber.BackColor = Gaya.Kartu;
            lblSumberKet.SetBounds(76, 40, 330, 22); lblSumberKet.ForeColor = Gaya.Teks2; lblSumberKet.AutoEllipsis = true; lblSumberKet.BackColor = Gaya.Kartu;
            btnGantiSumber.Text = "Ganti"; btnGantiSumber.Font = Gaya.F(10f, FontStyle.Bold, true); btnGantiSumber.BackColor = Gaya.Kartu;
            btnGantiSumber.Click += delegate { MenuSumber(); };
            kartuSumber.Controls.AddRange(new Control[] { ikonSumber, lblSumber, lblSumberKet, btnGantiSumber });
            btnGantiSumber.Location = new Point(W - 18 - btnGantiSumber.PreferredWidth, 28);
            Controls.Add(kartuSumber);

            // --- kartu isian ---
            kartuForm.SetBounds(X, 194, W, 250);
            var l1 = new Label { Text = "Jenis foto", ForeColor = Gaya.Teks2, AutoSize = true, Location = new Point(20, 18), BackColor = Gaya.Kartu };
            IsiJenis(null);
            segJenis.Font = Gaya.F(10.5f);
            segJenis.SetBounds(18, 42, W - 36, 40);
            segJenis.Berubah += delegate { JenisBerubah(); };
            var l2 = new Label { Text = "Nama customer", ForeColor = Gaya.Teks2, AutoSize = true, Location = new Point(20, 98), BackColor = Gaya.Kartu };
            txtNama.Font = Gaya.F(12f);
            txtNama.SetBounds(18, 122, W - 36, 44);
            txtNama.Box.TextChanged += delegate { UpdatePreview(); };
            txtNama.Box.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Mulai(); } };
            var garis = new Panel { BackColor = Gaya.Garis }; garis.SetBounds(20, 184, W - 40, 1);
            var l3 = new Label { Text = "Nama folder", ForeColor = Gaya.Teks2, AutoSize = true, Location = new Point(20, 196), BackColor = Gaya.Kartu };
            lblPreview.SetBounds(20, 216, W - 40, 24); lblPreview.Font = Gaya.F(11f, FontStyle.Bold, true); lblPreview.AutoEllipsis = true; lblPreview.UseMnemonic = false; lblPreview.BackColor = Gaya.Kartu;
            kartuForm.Controls.AddRange(new Control[] { l1, segJenis, l2, txtNama, garis, l3, lblPreview });
            Controls.Add(kartuForm);

            // --- tombol mulai ---
            btnMulai.Text = "Mulai Copy";
            btnMulai.Font = Gaya.F(12.5f, FontStyle.Bold, true);
            btnMulai.SetBounds(X, 464, W, 50);
            btnMulai.Click += delegate { Mulai(); };
            Controls.Add(btnMulai);

            // --- progres ---
            bar.SetBounds(X + 4, 532, W - 8, 6); bar.Visible = false; Controls.Add(bar);
            lblStatus.SetBounds(X, 546, W, 22); lblStatus.ForeColor = Gaya.Teks2; lblStatus.TextAlign = ContentAlignment.MiddleCenter;
            lblStatus.AutoEllipsis = true; lblStatus.BackColor = Gaya.Latar; Controls.Add(lblStatus);

            // --- hasil ---
            kartuHasil.SetBounds(X, 530, W, 92); kartuHasil.Visible = false;
            ikonHasil.SetBounds(18, 24, 40, 40); ikonHasil.BackColor = Gaya.Kartu;
            lblHasil.SetBounds(72, 16, 330, 26); lblHasil.Font = Gaya.F(12f, FontStyle.Bold, true); lblHasil.AutoEllipsis = true; lblHasil.BackColor = Gaya.Kartu;
            lblHasilKet.SetBounds(72, 42, 340, 42); lblHasilKet.ForeColor = Gaya.Teks2; lblHasilKet.BackColor = Gaya.Kartu; lblHasilKet.UseMnemonic = false;
            btnBuka.Text = "Buka folder"; btnBuka.Font = Gaya.F(10f, FontStyle.Bold, true); btnBuka.BackColor = Gaya.Kartu;
            btnBuka.Click += delegate { if (lastFolder != null && Directory.Exists(lastFolder)) System.Diagnostics.Process.Start("explorer.exe", "\"" + lastFolder + "\""); };
            kartuHasil.Controls.AddRange(new Control[] { ikonHasil, lblHasil, lblHasilKet, btnBuka });
            btnBuka.Location = new Point(W - 18 - btnBuka.PreferredWidth, 34);
            Controls.Add(kartuHasil);

            IsiSumber();
            UpdatePreview();
            foreach (var r in DriveSekarang()) driveDikenal.Add(r);

            // --- ikon di pojok kanan bawah (system tray) ---
            var ikonApp = BuatIkon();
            Icon = ikonApp;
            tray.Icon = ikonApp;
            tray.Text = "Backed by Kaia - menunggu kartu SD";
            var menuTray = new ContextMenuStrip { Font = Gaya.F(10f), ShowImageMargin = false };
            menuTray.Items.Add("Buka Backed by Kaia", null, delegate { Munculkan(false); });
            menuTray.Items.Add("Pengaturan", null, delegate { Munculkan(false); BukaPengaturan(); });
            menuTray.Items.Add(new ToolStripSeparator());
            menuTray.Items.Add("Keluar", null, delegate { Keluar(); });
            tray.ContextMenuStrip = menuTray;
            tray.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) Munculkan(false); };
            tray.BalloonTipClicked += delegate { Munculkan(false); };
            tray.Visible = true;

            settings.TerapkanMulaiWindows();

            // cadangan kalau pesan "kartu dicolok" dari Windows terlewat
            var cek = new System.Windows.Forms.Timer { Interval = 2500 };
            cek.Tick += delegate { CekDriveBaru(); };
            cek.Start();

            // dipanggil kalau aplikasi dibuka lagi padahal sudah jalan
            sinyal = new EventWaitHandle(false, EventResetMode.AutoReset, Program.NamaSinyal);
            var th = new Thread(() => { while (true) { sinyal.WaitOne(); UI(() => Munculkan(false)); } }) { IsBackground = true };
            th.Start();

            Load += delegate { PosisiPojok(); };
            Shown += delegate { txtNama.Box.Focus(); };
            FormClosing += (s, e) =>
            {
                if (!keluarSungguhan && e.CloseReason == CloseReason.UserClosing)
                {
                    // tombol X = sembunyikan ke pojok kanan bawah, aplikasi tetap jalan
                    e.Cancel = true;
                    Hide();
                    if (!sudahInfoTray)
                    {
                        sudahInfoTray = true;
                        tray.ShowBalloonTip(4000, "Backed by Kaia tetap jalan", "Jendela akan muncul otomatis saat kartu SD dicolok. Klik ikon ini untuk membuka.", ToolTipIcon.Info);
                    }
                    return;
                }
                if (running && MessageBox.Show("Copy masih berjalan. Yakin mau keluar?", "Backed by Kaia", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                { e.Cancel = true; keluarSungguhan = false; return; }
                tray.Visible = false;
            };
        }

        // Mulai tersembunyi (saat jalan bersama Windows) tapi tetap bisa menerima pesan dari Windows
        protected override void SetVisibleCore(bool value)
        {
            if (!bolehTampil)
            {
                value = false;
                if (!IsHandleCreated) CreateHandle();
            }
            base.SetVisibleCore(value);
        }

        void Keluar()
        {
            keluarSungguhan = true;
            Close();
            if (keluarSungguhan) { tray.Visible = false; Application.Exit(); }
        }

        void PosisiPojok()
        {
            var area = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(area.Right - Width - 12, area.Bottom - Height - 12);
        }

        void Munculkan(bool kartuBaru)
        {
            bolehTampil = true;
            if (!Visible) { PosisiPojok(); Show(); }
            if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            if (kartuBaru && !running)
            {
                kartuHasil.Visible = false;
                txtNama.Box.Clear();
            }
            // paksa ke depan
            TopMost = true; Activate(); BringToFront(); TopMost = false;
            txtNama.Box.Focus();
        }

        static List<string> DriveSekarang()
        {
            var l = new List<string>();
            foreach (var d in DriveInfo.GetDrives())
            {
                try { if (d.DriveType == DriveType.Removable && d.IsReady) l.Add(d.RootDirectory.FullName); } catch { }
            }
            return l;
        }

        void CekDriveBaru()
        {
            var sekarang = DriveSekarang();
            var baru = sekarang.Where(r => !driveDikenal.Contains(r)).ToList();
            bool adaYangDicabut = driveDikenal.Any(r => !sekarang.Contains(r, StringComparer.OrdinalIgnoreCase));
            driveDikenal = new HashSet<string>(sekarang, StringComparer.OrdinalIgnoreCase);
            if (running) return;
            if (baru.Count > 0)
            {
                IsiSumber();
                var pilih = sumberList.FirstOrDefault(x => x.Path.Equals(baru[0], StringComparison.OrdinalIgnoreCase));
                if (pilih != null) { sumber = pilih; TampilSumber(); }
                Munculkan(true);
            }
            else if (adaYangDicabut) IsiSumber();
        }

        static Icon BuatIkon()
        {
            using (var bmp = new Bitmap(32, 32))
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    Gaya.Halus(g);
                    g.Clear(Color.Transparent);
                    using (var p = Gaya.Bulat(new RectangleF(1, 1, 30, 30), 8)) using (var b = new SolidBrush(Gaya.Aksen)) g.FillPath(b, p);
                    using (var p = new GraphicsPath())
                    {
                        p.AddLine(12, 7, 23, 7); p.AddLine(23, 7, 23, 25); p.AddLine(23, 25, 9, 25); p.AddLine(9, 25, 9, 10); p.CloseFigure();
                        using (var b = new SolidBrush(Color.White)) g.FillPath(b, p);
                    }
                    using (var pen = new Pen(Gaya.Aksen, 1.6f))
                        for (int i = 0; i < 3; i++) g.DrawLine(pen, 14 + i * 3, 9, 14 + i * 3, 13);
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
        }

        // Kartu dicolok / dicabut -> perbarui otomatis
        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == 0x0219 && !running) // WM_DEVICECHANGE
            {
                var t = new System.Windows.Forms.Timer { Interval = 1200 };
                t.Tick += delegate { t.Stop(); t.Dispose(); CekDriveBaru(); };
                t.Start();
            }
        }

        public static string PilihFolder(IWin32Window owner, string desc, string start)
        {
            using (var d = new FolderBrowserDialog { Description = desc, ShowNewFolderButton = true })
            {
                if (!string.IsNullOrEmpty(start) && Directory.Exists(start)) d.SelectedPath = start;
                return d.ShowDialog(owner) == DialogResult.OK ? d.SelectedPath : null;
            }
        }

        void IsiSumber()
        {
            string sebelum = sumber != null ? sumber.Path : null;
            bool manual = sumber != null && sumberList.Contains(sumber) && sumber.Ket == "Folder dipilih manual";
            sumberList.Clear();
            SourceItem pilih = null;
            foreach (var d in DriveInfo.GetDrives())
            {
                try
                {
                    if (d.DriveType != DriveType.Removable || !d.IsReady) continue;
                    string root = d.RootDirectory.FullName;
                    bool dcim = Directory.Exists(Path.Combine(root, "DCIM"));
                    var it = new SourceItem
                    {
                        Path = root,
                        Judul = (string.IsNullOrEmpty(d.VolumeLabel) ? "Kartu SD" : d.VolumeLabel) + "  (" + root.TrimEnd('\\') + ")",
                        Ket = (dcim ? "Ada foto kamera" : "Tidak ada folder DCIM") + " · terisi " + GB(d.TotalSize - d.TotalFreeSpace)
                    };
                    sumberList.Add(it);
                    if (root == sebelum) pilih = it;
                    else if (dcim && pilih == null) pilih = it;
                }
                catch { }
            }
            if (manual && Directory.Exists(sebelum)) { var it = new SourceItem { Path = sebelum, Judul = Path.GetFileName(sebelum.TrimEnd('\\')), Ket = "Folder dipilih manual" }; sumberList.Add(it); pilih = it; }
            sumber = pilih ?? sumberList.FirstOrDefault();
            TampilSumber();
        }

        void TampilSumber()
        {
            if (sumber == null)
            {
                lblSumber.Text = "Colok kartu SD";
                lblSumberKet.Text = "Kartu akan terdeteksi otomatis";
                ikonSumber.Warna = Gaya.Teks2; btnGantiSumber.Text = "Pilih";
            }
            else
            {
                lblSumber.Text = sumber.Judul; lblSumberKet.Text = sumber.Ket;
                ikonSumber.Warna = Gaya.Aksen; btnGantiSumber.Text = "Ganti";
            }
            btnGantiSumber.Left = kartuSumber.Width - 18 - btnGantiSumber.PreferredWidth;
            ikonSumber.Invalidate();
        }

        void MenuSumber()
        {
            var menu = new ContextMenuStrip { Font = Font, ShowImageMargin = false };
            foreach (var s in sumberList)
            {
                var it = s;
                var mi = new ToolStripMenuItem(it.Judul) { Checked = it == sumber };
                mi.Click += delegate { sumber = it; TampilSumber(); };
                menu.Items.Add(mi);
            }
            if (sumberList.Count > 0) menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Cari ulang kartu", null, delegate { IsiSumber(); });
            menu.Items.Add("Pilih folder lain…", null, delegate
            {
                var p = PilihFolder(this, "Pilih folder sumber foto", null);
                if (p == null) return;
                var it = new SourceItem { Path = p, Judul = Path.GetFileName(p.TrimEnd('\\')), Ket = "Folder dipilih manual" };
                if (it.Judul == "") it.Judul = p;
                sumberList.Add(it); sumber = it; TampilSumber();
            });
            menu.Show(btnGantiSumber, new Point(0, btnGantiSumber.Height + 4));
        }

        // ----- jenis foto / event -----
        List<string> jenisDepan = new List<string>(), jenisLain = new List<string>();
        string jenisLainDipilih;   // event dari "Lainnya" yang sedang dipilih
        int indexSebelum;
        bool gantiJenis;

        void BukaPengaturan()
        {
            using (var f = new PengaturanForm(settings)) f.ShowDialog(this);
            IsiJenis(JenisTerpilih());
        }

        void IsiJenis(string pertahankan)
        {
            jenisDepan = settings.Acara.Where(a => a.Tampil).Select(a => a.Nama).ToList();
            jenisLain = settings.Acara.Where(a => !a.Tampil).Select(a => a.Nama).ToList();
            jenisLainDipilih = null;
            int idx = 0;
            if (pertahankan != null)
            {
                int i = jenisDepan.IndexOf(pertahankan);
                if (i >= 0) idx = i;
                else if (jenisLain.Contains(pertahankan)) { jenisLainDipilih = pertahankan; idx = jenisDepan.Count; }
            }
            SusunSegmen();
            gantiJenis = true; segJenis.Index = idx; gantiJenis = false;
            indexSebelum = idx;
            segJenis.Invalidate();
            UpdatePreview();
        }

        void SusunSegmen()
        {
            var p = new List<string>(jenisDepan);
            if (jenisLain.Count > 0) p.Add(jenisLainDipilih != null ? jenisLainDipilih + " ▾" : "Lainnya ▾");
            segJenis.Pilihan = p.ToArray();
            segJenis.Invalidate();
        }

        bool SlotLainnya(int i) { return jenisLain.Count > 0 && i == jenisDepan.Count; }

        string JenisTerpilih()
        {
            int i = segJenis.Index;
            if (SlotLainnya(i)) return jenisLainDipilih ?? (jenisDepan.Count > 0 ? jenisDepan[0] : "");
            return i >= 0 && i < jenisDepan.Count ? jenisDepan[i] : (jenisDepan.Count > 0 ? jenisDepan[0] : "");
        }

        void JenisBerubah()
        {
            if (gantiJenis) return;
            int i = segJenis.Index;
            if (SlotLainnya(i))
            {
                var menu = new ContextMenuStrip { Font = Gaya.F(10.5f), ShowImageMargin = false };
                bool dipilih = false;
                foreach (var n in jenisLain)
                {
                    var nama = n;
                    var mi = new ToolStripMenuItem(nama) { Checked = nama == jenisLainDipilih };
                    mi.Click += delegate { dipilih = true; jenisLainDipilih = nama; SusunSegmen(); indexSebelum = jenisDepan.Count; UpdatePreview(); };
                    menu.Items.Add(mi);
                }
                menu.Closed += (s, e) =>
                {
                    // klik di luar menu tanpa memilih -> kembali ke pilihan sebelumnya
                    BeginInvoke((Action)delegate
                    {
                        if (!dipilih && jenisLainDipilih == null) { gantiJenis = true; segJenis.Index = indexSebelum; gantiJenis = false; }
                        UpdatePreview();
                    });
                };
                float w = (segJenis.Width - 6f) / segJenis.Pilihan.Length;
                menu.Show(segJenis, new Point((int)(3 + i * w), segJenis.Height + 2));
                return;
            }
            indexSebelum = i;
            UpdatePreview();
        }

        static string Bersihkan(string s)
        {
            var bad = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder();
            foreach (char c in s.Trim()) if (Array.IndexOf(bad, c) < 0) sb.Append(c);
            return System.Text.RegularExpressions.Regex.Replace(sb.ToString(), @"\s+", " ").Trim().TrimEnd('.');
        }

        string NamaFolder()
        {
            string nama = Bersihkan(txtNama.Box.Text);
            if (nama == "") return null;
            return DateTime.Today.ToString("yyyyMMdd") + " " + JenisTerpilih() + " " + nama;
        }

        void UpdatePreview()
        {
            string n = NamaFolder();
            if (n == null) { lblPreview.Text = DateTime.Today.ToString("yyyyMMdd") + " " + JenisTerpilih() + " …"; lblPreview.ForeColor = Gaya.Teks2; }
            else { lblPreview.Text = n; lblPreview.ForeColor = Gaya.Teks; }
        }

        void Mulai()
        {
            if (running) return;
            var src = sumber;
            if (src == null || !Directory.Exists(src.Path)) { IsiSumber(); Pesan("Kartu SD belum terdeteksi. Colok kartunya dulu."); return; }
            string folder = NamaFolder();
            if (folder == null) { Pesan("Isi nama customer dulu."); txtNama.Box.Focus(); return; }
            if (string.IsNullOrEmpty(settings.Tujuan)) { Pesan("Pilih folder tujuan dulu di Pengaturan."); return; }

            var tujuan = new List<string> { Path.Combine(settings.Tujuan, folder) };
            if (settings.Cadangan != "")
            {
                if (!Directory.Exists(settings.Cadangan)) { Pesan("Folder backup kedua tidak ditemukan:\n" + settings.Cadangan + "\n\nColok hardisknya, atau matikan di Pengaturan."); return; }
                tujuan.Add(Path.Combine(settings.Cadangan, folder));
            }
            foreach (var t in tujuan)
            {
                string full = Path.GetFullPath(t).TrimEnd('\\') + "\\";
                string s = Path.GetFullPath(src.Path).TrimEnd('\\') + "\\";
                if (full.StartsWith(s, StringComparison.OrdinalIgnoreCase)) { Pesan("Folder tujuan tidak boleh berada di dalam kartu SD."); return; }
            }
            if (Directory.Exists(tujuan[0]) &&
                MessageBox.Show(this, "Folder \"" + folder + "\" sudah ada.\n\nFoto baru akan ditambahkan ke folder itu (foto yang sama tidak dicopy dua kali). Lanjut?",
                    "Backed by Kaia", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

            running = true;
            SetEnabled(false);
            kartuHasil.Visible = false;
            bar.Value = 0; bar.Visible = true;
            lastFolder = tujuan[0];
            bool hanyaBaru = settings.HanyaBaru;
            var th = new Thread(() => Kerja(src.Path, tujuan, hanyaBaru)) { IsBackground = true };
            th.Start();
        }

        void SetEnabled(bool on)
        {
            foreach (Control c in Controls) if (c != bar && c != lblStatus && c != kartuHasil) c.Enabled = on;
            btnMulai.Text = on ? "Mulai Copy" : "Sedang menyalin…";
        }

        void Pesan(string s) { MessageBox.Show(this, s, "Backed by Kaia", MessageBoxButtons.OK, MessageBoxIcon.Information); }

        void UI(Action a) { try { BeginInvoke(a); } catch { } }

        void Selesai(string msg, Color warna, bool bisaBuka)
        {
            running = false;
            SetEnabled(true);
            lblStatus.Text = "";
            bar.Visible = false;
            bool sukses = warna.G > 100 && warna.R < 100;
            bool peringatan = !sukses && warna.G > 100;
            var baris = msg.Split('\n');
            string judul, ket;
            if (sukses) { judul = "Selesai, kartu aman diformat"; ket = baris[0].Replace("SELESAI. ", ""); }
            else if (peringatan) { judul = "Tidak ada yang dicopy"; ket = msg; }
            else { judul = "Jangan format kartu dulu"; ket = baris[0].Replace("ADA MASALAH: ", "").Replace("GAGAL: ", "") + (baris.Length > 1 && !baris[1].StartsWith("JANGAN") ? " " + baris[1] : ""); }
            lblHasil.Text = judul;
            lblHasilKet.Text = ket;
            ikonHasil.Warna = sukses ? Gaya.Hijau : peringatan ? Gaya.Oranye : Gaya.Merah;
            ikonHasil.Jenis = sukses ? "ok" : "warn";
            ikonHasil.Invalidate();
            btnBuka.Visible = bisaBuka;
            lblHasilKet.Width = (bisaBuka ? btnBuka.Left - 12 : kartuHasil.Width - 18) - lblHasilKet.Left;
            kartuHasil.Visible = true;
            kartuHasil.BringToFront();
            if (sukses) txtNama.Box.Clear();
            System.Media.SystemSounds.Asterisk.Play();
        }

        // ---------------- proses copy (di thread terpisah) ----------------
        void Kerja(string sumber, List<string> tujuan, bool hanyaBaru)
        {
            int ok = 0, lewat = 0; var gagal = new List<string>();
            try
            {
                UI(() => lblStatus.Text = "Membaca isi kartu...");
                string akar = Directory.Exists(Path.Combine(sumber, "DCIM")) ? Path.Combine(sumber, "DCIM") : sumber;
                var files = Kumpulkan(akar);

                var riwayat = hanyaBaru ? BacaRiwayat() : new HashSet<string>();
                var antre = new List<FileInfo>();
                foreach (var f in files) { if (riwayat.Contains(Kunci(f))) lewat++; else antre.Add(f); }

                if (antre.Count == 0)
                {
                    string msg = files.Count == 0 ? "Tidak ada foto di kartu." : "Tidak ada foto baru. Semua (" + lewat + ") sudah pernah dicopy.";
                    UI(() => Selesai(msg, Color.FromArgb(200, 130, 0), false));
                    return;
                }

                long total = antre.Sum(f => f.Length);
                foreach (var t in tujuan)
                {
                    Directory.CreateDirectory(t);
                    long free = new DriveInfo(Path.GetPathRoot(Path.GetFullPath(t))).AvailableFreeSpace;
                    if (free < total + 50L * 1024 * 1024)
                        throw new Exception("Ruang penyimpanan tidak cukup di " + Path.GetPathRoot(t) + "\nPerlu " + GB(total) + ", tersisa " + GB(free) + ".");
                }

                long done = 0;
                var riwayatBaru = new List<string>();
                {
                    for (int i = 0; i < antre.Count; i++)
                    {
                        var f = antre[i];
                        int idx = i;
                        UI(() => lblStatus.Text = "Menyalin " + (idx + 1) + " dari " + antre.Count + ":  " + f.Name);
                        bool semuaOk = true;
                        foreach (var t in tujuan)
                        {
                            string err = SalinDanVerifikasi(f, t);
                            if (err != null) { semuaOk = false; gagal.Add(f.Name + " -> " + err); break; }
                        }
                        if (semuaOk) { ok++; riwayatBaru.Add(Kunci(f)); }
                        done += f.Length;
                        int pct = total == 0 ? 100 : (int)(done * 100 / total);
                        UI(() => bar.Value = pct);
                    }
                }
                TulisRiwayat(riwayatBaru);

                if (gagal.Count == 0)
                {
                    string m = "SELESAI. " + ok + " file tersalin dan sudah dicek sama persis." +
                               (lewat > 0 ? " (" + lewat + " foto lama dilewati)" : "") +
                               "\nKartu SD aman untuk diformat.";
                    UI(() => Selesai(m, Color.FromArgb(30, 140, 70), true));
                }
                else
                {
                    string m = "ADA MASALAH: " + gagal.Count + " file gagal, " + ok + " berhasil.\nJANGAN format kartu dulu. Coba copy ulang.";
                    var detail = string.Join("\n", gagal.Take(15));
                    UI(() => { Selesai(m, Color.FromArgb(190, 40, 40), true); MessageBox.Show(this, "File yang gagal:\n\n" + detail, "Backed by Kaia", MessageBoxButtons.OK, MessageBoxIcon.Warning); });
                }
            }
            catch (Exception ex)
            {
                string m = "GAGAL: " + ex.Message + "\nJANGAN format kartu dulu.";
                UI(() => Selesai(m, Color.FromArgb(190, 40, 40), Directory.Exists(lastFolder)));
            }
        }

        static string GB(long b) { return (b / 1024.0 / 1024 / 1024).ToString("0.00") + " GB"; }

        static List<FileInfo> Kumpulkan(string akar)
        {
            var hasil = new List<FileInfo>();
            var stack = new Stack<DirectoryInfo>();
            stack.Push(new DirectoryInfo(akar));
            while (stack.Count > 0)
            {
                var d = stack.Pop();
                try
                {
                    foreach (var sub in d.GetDirectories())
                        if ((sub.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0) stack.Push(sub);
                    foreach (var f in d.GetFiles())
                        if ((f.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0) hasil.Add(f);
                }
                catch { }
            }
            hasil.Sort((a, b) => { int c = a.LastWriteTimeUtc.CompareTo(b.LastWriteTimeUtc); return c != 0 ? c : string.CompareOrdinal(a.Name, b.Name); });
            return hasil;
        }

        static string Kunci(FileInfo f) { return f.Name.ToLowerInvariant() + "|" + f.Length + "|" + f.LastWriteTimeUtc.Ticks; }

        static HashSet<string> BacaRiwayat()
        {
            var h = new HashSet<string>();
            try { if (File.Exists(Settings.HistoryPath)) foreach (var l in File.ReadAllLines(Settings.HistoryPath)) h.Add(l); } catch { }
            return h;
        }

        static void TulisRiwayat(List<string> baru)
        {
            if (baru.Count == 0) return;
            try { Directory.CreateDirectory(Path.GetDirectoryName(Settings.HistoryPath)); File.AppendAllLines(Settings.HistoryPath, baru); } catch { }
        }

        // Selalu pakai objek MD5 baru: di .NET Framework objek MD5 tidak bisa dipakai ulang
        // setelah selesai menghitung ("Hash not valid for use in specified state").
        static byte[] Hash(string path)
        {
            using (var h = MD5.Create())
            using (var s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20)) return h.ComputeHash(s);
        }

        // Kembalikan null kalau sukses, atau pesan error. Kartu hanya dibuka untuk DIBACA.
        static string SalinDanVerifikasi(FileInfo f, string folderTujuan)
        {
            string dest = Path.Combine(folderTujuan, f.Name);
            byte[] hSrc = null;
            int n = 1;
            while (File.Exists(dest))
            {
                var ada = new FileInfo(dest);
                if (ada.Length == f.Length)
                {
                    if (hSrc == null) hSrc = Hash(f.FullName);
                    if (hSrc.SequenceEqual(Hash(dest))) return null; // sudah ada, identik
                }
                dest = Path.Combine(folderTujuan, Path.GetFileNameWithoutExtension(f.Name) + "_" + (n++) + f.Extension);
            }

            for (int coba = 0; coba < 2; coba++)
            {
                try
                {
                    string tmp = dest + ".copying";
                    byte[] hBaca;
                    var buf = new byte[1 << 20];
                    using (var md5 = MD5.Create())
                    using (var input = new FileStream(f.FullName, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20))
                    using (var output = new FileStream(tmp, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20))
                    {
                        int r;
                        while ((r = input.Read(buf, 0, buf.Length)) > 0)
                        {
                            md5.TransformBlock(buf, 0, r, null, 0);
                            output.Write(buf, 0, r);
                        }
                        md5.TransformFinalBlock(buf, 0, 0);
                        output.Flush(true);
                        hBaca = md5.Hash;
                    }
                    byte[] hTulis = Hash(tmp);
                    if (!hBaca.SequenceEqual(hTulis) || new FileInfo(tmp).Length != f.Length)
                    {
                        File.Delete(tmp);
                        if (coba == 0) continue;
                        return "hasil copy tidak sama dengan aslinya";
                    }
                    File.Move(tmp, dest);
                    try { File.SetLastWriteTimeUtc(dest, f.LastWriteTimeUtc); File.SetCreationTimeUtc(dest, f.CreationTimeUtc); } catch { }
                    return null;
                }
                catch (Exception ex)
                {
                    try { if (File.Exists(dest + ".copying")) File.Delete(dest + ".copying"); } catch { }
                    if (coba == 1) return ex.Message;
                }
            }
            return "gagal";
        }
    }
}
