// Backed by Kaia - backup SD card untuk studio foto
// Satu file C# (WinForms, .NET Framework 4.x - sudah ada di Windows 10/11).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("Backed by Kaia")]
[assembly: System.Reflection.AssemblyProduct("Backed by Kaia")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]

namespace BackedByKaia
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    class Settings
    {
        public string Tujuan = "";
        public string Cadangan = "";
        public bool HanyaBaru = true;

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
                    }
            }
            catch { }
            if (s.Tujuan == "")
                s.Tujuan = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Backup Studio");
            return s;
        }

        public void Save()
        {
            try
            {
                Directory.CreateDirectory(Dir);
                File.WriteAllLines(FilePath, new[] { "tujuan=" + Tujuan, "cadangan=" + Cadangan, "hanyabaru=" + (HanyaBaru ? "1" : "0") }, Encoding.UTF8);
            }
            catch { }
        }
    }

    class SourceItem
    {
        public string Path; public string Label;
        public override string ToString() { return Label; }
    }

    class MainForm : Form
    {
        Settings settings = Settings.Load();
        ComboBox cboSumber = new ComboBox();
        RadioButton rbPas = new RadioButton(), rbSelf = new RadioButton();
        TextBox txtNama = new TextBox();
        Label lblPreview = new Label();
        TextBox txtTujuan = new TextBox(), txtCadangan = new TextBox();
        CheckBox chkBaru = new CheckBox();
        Button btnMulai = new Button(), btnBuka = new Button();
        ProgressBar bar = new ProgressBar();
        Label lblStatus = new Label();
        Panel pnlHasil = new Panel();
        Label lblHasil = new Label();
        string lastFolder;
        volatile bool running;

        static readonly Font FBase = new Font("Segoe UI", 10.5f);
        static readonly Font FBold = new Font("Segoe UI", 10.5f, FontStyle.Bold);

        public MainForm()
        {
            Text = "Backed by Kaia - Backup SD Card";
            Font = FBase;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(640, 610);
            BackColor = Color.White;

            int x = 20, w = 600, y = 15;

            var judul = new Label { Text = "Backup SD Card", Font = new Font("Segoe UI", 16f, FontStyle.Bold), AutoSize = true, Location = new Point(x, y) };
            Controls.Add(judul); y += 45;

            Controls.Add(Lbl("1. Kartu SD", x, y)); y += 25;
            cboSumber.DropDownStyle = ComboBoxStyle.DropDownList;
            cboSumber.SetBounds(x, y, 400, 28);
            Controls.Add(cboSumber);
            var btnRefresh = Btn("Cari ulang", x + 410, y - 1, 90, 30);
            btnRefresh.Click += delegate { IsiSumber(); };
            var btnFolder = Btn("Folder lain...", x + 505, y - 1, 95, 30);
            btnFolder.Click += delegate { PilihSumberManual(); };
            y += 45;

            Controls.Add(Lbl("2. Jenis foto", x, y)); y += 25;
            rbPas.Text = "Pas Foto"; rbPas.AutoSize = true; rbPas.Location = new Point(x, y); rbPas.Checked = true;
            rbSelf.Text = "Self Photo"; rbSelf.AutoSize = true; rbSelf.Location = new Point(x + 150, y);
            rbPas.CheckedChanged += delegate { UpdatePreview(); };
            rbSelf.CheckedChanged += delegate { UpdatePreview(); };
            Controls.Add(rbPas); Controls.Add(rbSelf); y += 40;

            Controls.Add(Lbl("3. Nama customer", x, y)); y += 25;
            txtNama.SetBounds(x, y, w, 28);
            txtNama.TextChanged += delegate { UpdatePreview(); };
            txtNama.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Mulai(); } };
            Controls.Add(txtNama); y += 35;

            lblPreview.SetBounds(x, y, w, 25);
            lblPreview.ForeColor = Color.FromArgb(40, 90, 160);
            lblPreview.Font = FBold;
            Controls.Add(lblPreview); y += 35;

            Controls.Add(Lbl("Simpan ke folder", x, y)); y += 25;
            txtTujuan.SetBounds(x, y, 500, 28); txtTujuan.ReadOnly = true; txtTujuan.Text = settings.Tujuan;
            Controls.Add(txtTujuan);
            var btnT = Btn("Ganti...", x + 510, y - 1, 90, 30);
            btnT.Click += delegate { var p = PilihFolder("Pilih folder utama untuk menyimpan backup", settings.Tujuan); if (p != null) { settings.Tujuan = p; txtTujuan.Text = p; settings.Save(); UpdatePreview(); } };
            y += 40;

            Controls.Add(Lbl("Backup kedua (opsional, misal hardisk eksternal)", x, y)); y += 25;
            txtCadangan.SetBounds(x, y, 410, 28); txtCadangan.ReadOnly = true; txtCadangan.Text = settings.Cadangan == "" ? "(tidak dipakai)" : settings.Cadangan;
            Controls.Add(txtCadangan);
            var btnC = Btn("Pilih...", x + 420, y - 1, 85, 30);
            btnC.Click += delegate { var p = PilihFolder("Pilih folder backup kedua", settings.Cadangan); if (p != null) { settings.Cadangan = p; txtCadangan.Text = p; settings.Save(); } };
            var btnCx = Btn("Matikan", x + 510, y - 1, 90, 30);
            btnCx.Click += delegate { settings.Cadangan = ""; txtCadangan.Text = "(tidak dipakai)"; settings.Save(); };
            y += 40;

            chkBaru.Text = "Lewati foto yang sudah pernah dicopy sebelumnya (kartu belum diformat)";
            chkBaru.AutoSize = true; chkBaru.Location = new Point(x, y); chkBaru.Checked = settings.HanyaBaru;
            chkBaru.CheckedChanged += delegate { settings.HanyaBaru = chkBaru.Checked; settings.Save(); };
            Controls.Add(chkBaru); y += 35;

            btnMulai.Text = "MULAI COPY";
            btnMulai.Font = new Font("Segoe UI", 13f, FontStyle.Bold);
            btnMulai.SetBounds(x, y, w, 50);
            btnMulai.BackColor = Color.FromArgb(40, 90, 160); btnMulai.ForeColor = Color.White;
            btnMulai.FlatStyle = FlatStyle.Flat; btnMulai.FlatAppearance.BorderSize = 0;
            btnMulai.Click += delegate { Mulai(); };
            Controls.Add(btnMulai); y += 60;

            bar.SetBounds(x, y, w, 20); Controls.Add(bar); y += 25;
            lblStatus.SetBounds(x, y, w, 22); lblStatus.ForeColor = Color.DimGray; Controls.Add(lblStatus); y += 25;

            pnlHasil.SetBounds(x, y, w, 70); pnlHasil.Visible = false;
            lblHasil.SetBounds(10, 5, 440, 60); lblHasil.Font = FBold; lblHasil.ForeColor = Color.White;
            lblHasil.TextAlign = ContentAlignment.MiddleLeft;
            btnBuka.Text = "Buka folder"; btnBuka.SetBounds(460, 17, 130, 36); btnBuka.BackColor = Color.White; btnBuka.UseVisualStyleBackColor = false;
            btnBuka.Click += delegate { if (lastFolder != null && Directory.Exists(lastFolder)) System.Diagnostics.Process.Start("explorer.exe", "\"" + lastFolder + "\""); };
            pnlHasil.Controls.Add(lblHasil); pnlHasil.Controls.Add(btnBuka);
            Controls.Add(pnlHasil);

            IsiSumber();
            UpdatePreview();
            Shown += delegate { txtNama.Focus(); };
            FormClosing += (s, e) =>
            {
                if (running && MessageBox.Show("Copy masih berjalan. Yakin mau keluar?", "Backed by Kaia", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                    e.Cancel = true;
            };
        }

        Label Lbl(string t, int x, int y) { return new Label { Text = t, Font = FBold, AutoSize = true, Location = new Point(x, y) }; }
        Button Btn(string t, int x, int y, int w, int h) { var b = new Button { Text = t }; b.SetBounds(x, y, w, h); Controls.Add(b); return b; }

        string PilihFolder(string desc, string start)
        {
            using (var d = new FolderBrowserDialog { Description = desc, ShowNewFolderButton = true })
            {
                if (!string.IsNullOrEmpty(start) && Directory.Exists(start)) d.SelectedPath = start;
                return d.ShowDialog(this) == DialogResult.OK ? d.SelectedPath : null;
            }
        }

        void IsiSumber()
        {
            cboSumber.Items.Clear();
            SourceItem pilih = null;
            foreach (var d in DriveInfo.GetDrives())
            {
                try
                {
                    if (d.DriveType != DriveType.Removable || !d.IsReady) continue;
                    string root = d.RootDirectory.FullName;
                    bool dcim = Directory.Exists(Path.Combine(root, "DCIM"));
                    var it = new SourceItem { Path = root, Label = root.TrimEnd('\\') + "  " + (string.IsNullOrEmpty(d.VolumeLabel) ? "Kartu SD" : d.VolumeLabel) + (dcim ? "  (ada foto kamera)" : "") };
                    cboSumber.Items.Add(it);
                    if (dcim && pilih == null) pilih = it;
                }
                catch { }
            }
            if (cboSumber.Items.Count == 0)
            {
                lblStatus.Text = "Kartu SD tidak ditemukan. Colok kartunya lalu klik \"Cari ulang\".";
                return;
            }
            cboSumber.SelectedItem = pilih ?? cboSumber.Items[0];
            lblStatus.Text = "";
        }

        void PilihSumberManual()
        {
            var p = PilihFolder("Pilih folder sumber foto", null);
            if (p == null) return;
            var it = new SourceItem { Path = p, Label = p };
            cboSumber.Items.Add(it);
            cboSumber.SelectedItem = it;
        }

        static string Bersihkan(string s)
        {
            var bad = Path.GetInvalidFileNameChars();
            var sb = new StringBuilder();
            foreach (char c in s.Trim()) if (Array.IndexOf(bad, c) < 0) sb.Append(c);
            string r = System.Text.RegularExpressions.Regex.Replace(sb.ToString(), @"\s+", " ").Trim().TrimEnd('.');
            return r;
        }

        string NamaFolder()
        {
            string nama = Bersihkan(txtNama.Text);
            if (nama == "") return null;
            return DateTime.Today.ToString("yyyyMMdd") + " " + (rbSelf.Checked ? "Self Photo" : "Pas Foto") + " " + nama;
        }

        void UpdatePreview()
        {
            string n = NamaFolder();
            lblPreview.Text = n == null ? "Nama folder: (isi nama customer dulu)" : "Nama folder: " + n;
        }

        void Mulai()
        {
            if (running) return;
            var src = cboSumber.SelectedItem as SourceItem;
            if (src == null || !Directory.Exists(src.Path)) { Pesan("Pilih kartu SD dulu. Colok kartunya lalu klik \"Cari ulang\"."); return; }
            string folder = NamaFolder();
            if (folder == null) { Pesan("Isi nama customer dulu."); txtNama.Focus(); return; }
            if (string.IsNullOrEmpty(settings.Tujuan)) { Pesan("Pilih folder tujuan dulu."); return; }

            var tujuan = new List<string> { Path.Combine(settings.Tujuan, folder) };
            if (settings.Cadangan != "")
            {
                if (!Directory.Exists(settings.Cadangan)) { Pesan("Folder backup kedua tidak ditemukan:\n" + settings.Cadangan + "\n\nColok hardisknya, atau klik \"Matikan\"."); return; }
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
            pnlHasil.Visible = false;
            bar.Value = 0;
            lastFolder = tujuan[0];
            bool hanyaBaru = chkBaru.Checked;
            var th = new Thread(() => Kerja(src.Path, tujuan, hanyaBaru)) { IsBackground = true };
            th.Start();
        }

        void SetEnabled(bool on)
        {
            foreach (Control c in Controls) if (c != bar && c != lblStatus && c != pnlHasil) c.Enabled = on;
            btnMulai.Text = on ? "MULAI COPY" : "SEDANG MENYALIN...";
        }

        void Pesan(string s) { MessageBox.Show(this, s, "Backed by Kaia", MessageBoxButtons.OK, MessageBoxIcon.Information); }

        void UI(Action a) { try { BeginInvoke(a); } catch { } }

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
                using (var md5 = MD5.Create())
                {
                    for (int i = 0; i < antre.Count; i++)
                    {
                        var f = antre[i];
                        int idx = i;
                        UI(() => lblStatus.Text = "Menyalin " + (idx + 1) + " dari " + antre.Count + ":  " + f.Name);
                        bool semuaOk = true;
                        foreach (var t in tujuan)
                        {
                            string err = SalinDanVerifikasi(f, t, md5);
                            if (err != null) { semuaOk = false; gagal.Add(f.Name + " -> " + err); break; }
                        }
                        if (semuaOk) { ok++; riwayatBaru.Add(Kunci(f)); }
                        done += f.Length;
                        int pct = total == 0 ? 100 : (int)(done * 100 / total);
                        UI(() => bar.Value = Math.Min(100, pct));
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

        void Selesai(string msg, Color warna, bool bisaBuka)
        {
            running = false;
            SetEnabled(true);
            lblStatus.Text = "";
            lblHasil.Text = msg;
            pnlHasil.BackColor = warna;
            btnBuka.Visible = bisaBuka;
            pnlHasil.Visible = true;
            if (warna.G > 100 && warna.R < 100) { bar.Value = 100; txtNama.Clear(); }
            System.Media.SystemSounds.Asterisk.Play();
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

        static byte[] Hash(string path, HashAlgorithm h)
        {
            using (var s = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1 << 20)) return h.ComputeHash(s);
        }

        // Kembalikan null kalau sukses, atau pesan error. Kartu hanya dibuka untuk DIBACA.
        static string SalinDanVerifikasi(FileInfo f, string folderTujuan, HashAlgorithm md5)
        {
            string dest = Path.Combine(folderTujuan, f.Name);
            byte[] hSrc = null;
            int n = 1;
            while (File.Exists(dest))
            {
                var ada = new FileInfo(dest);
                if (ada.Length == f.Length)
                {
                    if (hSrc == null) hSrc = Hash(f.FullName, md5);
                    if (hSrc.SequenceEqual(Hash(dest, md5))) return null; // sudah ada, identik
                }
                dest = Path.Combine(folderTujuan, Path.GetFileNameWithoutExtension(f.Name) + "_" + (n++) + f.Extension);
            }

            for (int coba = 0; coba < 2; coba++)
            {
                try
                {
                    string tmp = dest + ".copying";
                    md5.Initialize();
                    var buf = new byte[1 << 20];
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
                    }
                    byte[] hBaca = md5.Hash;
                    byte[] hTulis = Hash(tmp, md5);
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
