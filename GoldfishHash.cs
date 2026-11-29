// GoldfishHash - a micro-app for SHA-256 file hashes on Windows.
//  1. Drop files on the window (or on GoldfishHash.exe / a shortcut to it) -> a row per file.
//  2. "Get Hash..." opens a file dialog -> a row per chosen file.
//  3. Remove selected rows (or Delete key), or Clear all.
//  4. "Compare to" field: paste a hash, or right-click a row > Use as reference.
//     Matching rows turn green, others red; no colour while the field is empty.
//  5. SHA-256. Right-click > Copy hash, or Ctrl+C.
// The list lasts only while the window is open.
// Build with build.bat (uses the C# compiler that ships with Windows / .NET Framework 4.x).

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("GoldfishHash")]
[assembly: System.Reflection.AssemblyProduct("GoldfishHash")]
[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]

namespace GoldfishHash
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(args));
        }
    }

    class MainForm : Form
    {
        const string Pending = "Computing...";
        static readonly Color MatchBack = Color.FromArgb(198, 239, 206);
        static readonly Color MatchSel = Color.FromArgb(120, 200, 140);
        static readonly Color MissBack = Color.FromArgb(255, 199, 206);
        static readonly Color MissSel = Color.FromArgb(230, 120, 135);

        readonly TextBox refBox = new TextBox();
        readonly DataGridView grid = new DataGridView();
        readonly ContextMenuStrip rowMenu = new ContextMenuStrip();
        readonly string[] startupFiles;

        public MainForm(string[] args)
        {
            startupFiles = args;
            Text = "GoldfishHash (SHA-256)";
            ClientSize = new Size(820, 360);
            MinimumSize = new Size(500, 250);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9f);
            AllowDrop = true;
            KeyPreview = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // --- top bar: Compare to [______] [Clear field] ---
            var top = new Panel { Dock = DockStyle.Top, Height = 40, Padding = new Padding(8, 8, 8, 4) };
            var refLabel = new Label { Text = "Compare to:", AutoSize = true, Dock = DockStyle.Left, Padding = new Padding(0, 4, 6, 0) };
            var refClear = new Button { Text = "Clear field", Dock = DockStyle.Right, Width = 80 };
            refBox.Dock = DockStyle.Fill;
            refBox.Font = new Font("Consolas", 10f);
            refBox.TextChanged += delegate { Recolour(); };
            refClear.Click += delegate { refBox.Clear(); };
            top.Controls.Add(refBox);
            top.Controls.Add(refClear);
            top.Controls.Add(refLabel);

            // --- bottom bar: [Get Hash...] [Remove] [Clear all] ---
            var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 42, Padding = new Padding(6) };
            var getBtn = new Button { Text = "Get Hash...", Width = 100, Height = 28 };
            var removeBtn = new Button { Text = "Remove", Width = 80, Height = 28 };
            var clearBtn = new Button { Text = "Clear all", Width = 80, Height = 28 };
            var hint = new Label { Text = "Drop files here. Right-click a row for options.", AutoSize = true,
                                   ForeColor = SystemColors.GrayText, Padding = new Padding(10, 8, 0, 0) };
            getBtn.Click += delegate { PickFiles(); };
            removeBtn.Click += delegate { RemoveSelected(); };
            clearBtn.Click += delegate { grid.Rows.Clear(); };
            bottom.Controls.AddRange(new Control[] { getBtn, removeBtn, clearBtn, hint });

            // --- grid ---
            grid.Dock = DockStyle.Fill;
            grid.ReadOnly = true;
            grid.AllowUserToAddRows = false;
            grid.AllowUserToDeleteRows = false;
            grid.AllowUserToResizeRows = false;
            grid.RowHeadersVisible = false;
            grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grid.MultiSelect = true;
            grid.BackgroundColor = SystemColors.Window;
            grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grid.Columns.Add("Filename", "Filename");
            grid.Columns.Add("Filepath", "Filepath");
            grid.Columns.Add("Hash", "Hash");
            grid.Columns[0].FillWeight = 22;
            grid.Columns[1].FillWeight = 38;
            grid.Columns[2].FillWeight = 40;
            grid.Columns[2].DefaultCellStyle.Font = new Font("Consolas", 9f);
            grid.AllowDrop = true;

            // right-click selects the row under the mouse, then shows the menu
            grid.CellMouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Right && e.RowIndex >= 0)
                {
                    if (!grid.Rows[e.RowIndex].Selected)
                    {
                        grid.ClearSelection();
                        grid.Rows[e.RowIndex].Selected = true;
                    }
                    grid.CurrentCell = grid.Rows[e.RowIndex].Cells[0];
                    rowMenu.Show(Cursor.Position);
                }
            };

            rowMenu.Items.Add("Use as reference", null, delegate { UseAsReference(); });
            rowMenu.Items.Add("Copy hash", null, delegate { CopyHashes(); });
            rowMenu.Items.Add(new ToolStripSeparator());
            rowMenu.Items.Add("Remove", null, delegate { RemoveSelected(); });

            Controls.Add(grid);
            Controls.Add(top);
            Controls.Add(bottom);

            // drag & drop onto the window or the grid
            DragEventHandler enter = (s, e) =>
            {
                e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            };
            DragEventHandler drop = (s, e) =>
            {
                var files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null) AddFiles(files);
                Activate();
            };
            DragEnter += enter; DragDrop += drop;
            grid.DragEnter += enter; grid.DragDrop += drop;

            KeyDown += (s, e) =>
            {
                if (refBox.Focused) return;   // let the text box handle its own Ctrl+C / Delete
                if (e.Control && e.KeyCode == Keys.C) { CopyHashes(); e.Handled = true; e.SuppressKeyPress = true; }
                else if (e.KeyCode == Keys.Delete) { RemoveSelected(); e.Handled = true; }
            };

            Shown += delegate { AddFiles(startupFiles); };
        }

        void PickFiles()
        {
            using (var dlg = new OpenFileDialog { Title = "Choose file(s) to hash", Filter = "All files (*.*)|*.*", Multiselect = true })
            {
                if (dlg.ShowDialog(this) == DialogResult.OK) AddFiles(dlg.FileNames);
            }
        }

        void AddFiles(IEnumerable<string> paths)
        {
            foreach (string path in paths)
            {
                if (!File.Exists(path)) continue;   // folders and missing files are skipped
                int i = grid.Rows.Add(Path.GetFileName(path), Path.GetDirectoryName(path), Pending);
                HashRow(grid.Rows[i], path);
            }
        }

        async void HashRow(DataGridViewRow row, string path)
        {
            string result;
            try { result = await Task.Run(() => Sha256(path)); }
            catch (Exception ex) { result = "Error: " + ex.Message; }

            if (row.DataGridView == null) return;   // row was removed while hashing
            row.Cells[2].Value = result;
            ColourRow(row, Normalise(refBox.Text));
        }

        static string Sha256(string path)
        {
            using (var sha = SHA256.Create())
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite, 1 << 20))
            {
                var sb = new StringBuilder(64);
                foreach (byte b in sha.ComputeHash(fs)) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        // Accepts "sha256:ABC...", "ABC DEF ...", "abc...  filename.zip" etc.
        static string Normalise(string text)
        {
            string t = (text ?? "").Trim();
            t = Regex.Replace(t, @"^\s*sha-?256\s*[:=]?\s*", "", RegexOptions.IgnoreCase);
            Match m = Regex.Match(Regex.Replace(t, @"\s+", ""), "[0-9a-fA-F]{64}");
            if (m.Success) return m.Value.ToLowerInvariant();
            m = Regex.Match(t, "[0-9a-fA-F]{64}");
            return m.Success ? m.Value.ToLowerInvariant() : Regex.Replace(t, @"\s+", "").ToLowerInvariant();
        }

        void Recolour()
        {
            string reference = Normalise(refBox.Text);
            foreach (DataGridViewRow row in grid.Rows) ColourRow(row, reference);
        }

        static void ColourRow(DataGridViewRow row, string reference)
        {
            string hash = row.Cells[2].Value as string;
            var style = row.DefaultCellStyle;
            if (reference.Length == 0 || hash == null || hash == Pending || hash.StartsWith("Error"))
            {
                style.BackColor = Color.Empty;
                style.SelectionBackColor = Color.Empty;
                style.SelectionForeColor = Color.Empty;
                return;
            }
            bool match = hash == reference;
            style.BackColor = match ? MatchBack : MissBack;
            style.SelectionBackColor = match ? MatchSel : MissSel;
            style.SelectionForeColor = Color.Black;
        }

        IEnumerable<DataGridViewRow> SelectedRows()
        {
            return grid.SelectedRows.Cast<DataGridViewRow>().OrderBy(r => r.Index);
        }

        void UseAsReference()
        {
            var row = SelectedRows().FirstOrDefault();
            if (row == null) return;
            string hash = row.Cells[2].Value as string;
            if (hash != null && hash != Pending && !hash.StartsWith("Error")) refBox.Text = hash;
        }

        void CopyHashes()
        {
            var hashes = SelectedRows().Select(r => r.Cells[2].Value as string)
                                       .Where(h => h != null && h != Pending && !h.StartsWith("Error"))
                                       .ToList();
            if (hashes.Count > 0) Clipboard.SetText(string.Join(Environment.NewLine, hashes));
        }

        void RemoveSelected()
        {
            foreach (var row in SelectedRows().ToList()) grid.Rows.Remove(row);
        }
    }
}
