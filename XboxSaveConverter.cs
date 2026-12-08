using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace XboxSaveConverter
{
    internal class ContainerInfo
    {
        public string Name;
        public string Path;
        public FileInfo[] Files;
    }

    internal class MainForm : Form
    {
        private readonly TextBox txtSrc;
        private readonly TextBox txtDst;
        private readonly ListBox lst;
        private readonly CheckBox chkBackup;
        private readonly Button btnRun;
        private readonly Label lblStatus;
        private List<ContainerInfo> detected = new List<ContainerInfo>();

        public MainForm()
        {
            Text = "Xbox Series X|S -> PC Save Converter (GTA VI / Larp)";
            Size = new Size(660, 475);
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            Font = new Font("Segoe UI", 9f);

            var lblSrc = new Label { Text = "1. Pasta do Save do Xbox Series S/X (XBsync):", Location = new Point(16, 14), AutoSize = true };
            txtSrc = new TextBox { Location = new Point(16, 36), Size = new Size(510, 24), ReadOnly = true, BackColor = SystemColors.Window };
            var btnSrc = new Button { Text = "Selecionar...", Location = new Point(534, 34), Size = new Size(98, 26) };

            var lblDst = new Label { Text = "2. Pasta de destino no PC (selecione obrigatoriamente a pasta \"saves\"):", Location = new Point(16, 72), AutoSize = true };
            txtDst = new TextBox { Location = new Point(16, 94), Size = new Size(510, 24), ReadOnly = true, BackColor = SystemColors.Window };
            var btnDst = new Button { Text = "Selecionar...", Location = new Point(534, 92), Size = new Size(98, 26) };

            var lblFound = new Label { Text = "Containers detectados automaticamente:", Location = new Point(16, 132), AutoSize = true };
            lst = new ListBox
            {
                Location = new Point(16, 154),
                Size = new Size(616, 195),
                Font = new Font("Consolas", 9.5f)
            };

            chkBackup = new CheckBox
            {
                Text = "Fazer backup automatico da pasta saves antes de converter",
                Checked = true,
                Location = new Point(16, 360),
                AutoSize = true
            };

            btnRun = new Button
            {
                Text = "Converter Save para PC",
                Location = new Point(452, 356),
                Size = new Size(180, 34),
                Enabled = false
            };

            lblStatus = new Label
            {
                Text = "Selecione a pasta do save do Xbox e a pasta \"saves\" de destino.",
                Location = new Point(16, 402),
                Size = new Size(616, 22),
                ForeColor = Color.DimGray
            };

            Controls.AddRange(new Control[] { lblSrc, txtSrc, btnSrc, lblDst, txtDst, btnDst, lblFound, lst, chkBackup, btnRun, lblStatus });

            btnSrc.Click += (s, e) =>
            {
                string picked = PickFolderModern("Selecione a pasta do save do Xbox Series S/X", txtSrc.Text);
                if (picked != null)
                {
                    txtSrc.Text = picked;
                    RefreshState();
                }
            };

            btnDst.Click += (s, e) =>
            {
                string picked = PickFolderModern("Selecione obrigatoriamente a pasta \"saves\" do Larp", txtDst.Text);
                if (picked != null)
                {
                    string folderName = new DirectoryInfo(picked).Name;
                    if (!folderName.Equals("saves", StringComparison.OrdinalIgnoreCase))
                    {
                        MessageBox.Show(
                            "A pasta de destino selecionada deve ser obrigatoriamente a pasta \"saves\"!\n\nExemplo: ...\\data\\7952987A\\saves\nVoce selecionou: \"" + folderName + "\"",
                            "Pasta invalida",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning
                        );
                        return;
                    }
                    txtDst.Text = picked;
                    RefreshState();
                }
            };

            btnRun.Click += (s, e) => RunConversion();
        }

        /// Modern Windows Explorer folder picker (address bar, Quick Access, paste path).
        private static string PickFolderModern(string title, string initialDir)
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = title;
                dlg.ValidateNames = false;
                dlg.CheckFileExists = false;
                dlg.CheckPathExists = true;
                dlg.FileName = "Selecionar esta pasta";
                dlg.Filter = "Pastas|*.none";
                if (!string.IsNullOrWhiteSpace(initialDir) && Directory.Exists(initialDir))
                    dlg.InitialDirectory = initialDir;
                if (dlg.ShowDialog() == DialogResult.OK)
                {
                    string dir = Path.GetDirectoryName(dlg.FileName);
                    if (!string.IsNullOrWhiteSpace(dir) && Directory.Exists(dir))
                        return dir;
                }
            }
            return null;
        }

        private static ulong Fnv1a64(string s)
        {
            ulong h = 0xcbf29ce484222325UL;
            foreach (byte b in Encoding.UTF8.GetBytes(s))
            {
                h ^= b;
                h *= 0x100000001b3UL;
            }
            return h;
        }

        private static string SafeName(string s)
        {
            var sb = new StringBuilder();
            foreach (byte b in Encoding.UTF8.GetBytes(s))
            {
                if ((b >= 'A' && b <= 'Z') || (b >= 'a' && b <= 'z') || (b >= '0' && b <= '9') || b == '-' || b == '_')
                    sb.Append((char)b);
                else
                    sb.AppendFormat("%{0:X2}", b);
            }
            string res = sb.ToString();
            return res.Length > 32 ? res.Substring(0, 32) : res;
        }

        private static byte[] MakeManifest(string name, string display, IEnumerable<string> blobs)
        {
            using (var ms = new MemoryStream())
            using (var bw = new BinaryWriter(ms, Encoding.UTF8))
            {
                var all = new List<string> { name, display };
                all.AddRange(blobs);
                foreach (string p in all)
                {
                    byte[] bytes = Encoding.UTF8.GetBytes(p);
                    bw.Write((uint)bytes.Length);
                    bw.Write(bytes);
                }
                bw.Flush();
                return ms.ToArray();
            }
        }

        private static List<ContainerInfo> FindContainers(string root)
        {
            var result = new List<ContainerInfo>();
            if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
                return result;

            var dirs = new List<string> { root };
            try { dirs.AddRange(Directory.GetDirectories(root, "*", SearchOption.AllDirectories)); }
            catch { }

            foreach (string d in dirs)
            {
                FileInfo[] files;
                try { files = new DirectoryInfo(d).GetFiles(); }
                catch { continue; }
                if (files.Length == 0) continue;

                bool hasSave = files.Any(f =>
                    f.Name.Equals("Save Game Data", StringComparison.OrdinalIgnoreCase) ||
                    f.Name.Equals("Save Game Header", StringComparison.OrdinalIgnoreCase));
                if (hasSave)
                {
                    result.Add(new ContainerInfo
                    {
                        Name = new DirectoryInfo(d).Name,
                        Path = d,
                        Files = files.OrderBy(f => f.Name, StringComparer.Ordinal).ToArray()
                    });
                }
            }
            return result.OrderBy(c => c.Name, StringComparer.Ordinal).ToList();
        }

        private bool IsDestValid()
        {
            string dst = txtDst.Text.Trim();
            if (string.IsNullOrWhiteSpace(dst) || !Directory.Exists(dst)) return false;
            return new DirectoryInfo(dst).Name.Equals("saves", StringComparison.OrdinalIgnoreCase);
        }

        private void RefreshState()
        {
            lst.Items.Clear();
            detected = FindContainers(txtSrc.Text.Trim());
            foreach (var c in detected)
            {
                double kb = c.Files.Sum(f => f.Length) / 1024.0;
                lst.Items.Add(string.Format("{0,-26} ({1} arquivos, {2:0.0} KB)", c.Name, c.Files.Length, kb));
            }

            bool dstOk = IsDestValid();
            btnRun.Enabled = detected.Count > 0 && dstOk;

            if (detected.Count == 0 && !string.IsNullOrWhiteSpace(txtSrc.Text))
            {
                lst.Items.Add("Nenhum container (Save Game Data / Save Game Header) encontrado.");
                lblStatus.ForeColor = Color.Firebrick;
                lblStatus.Text = "Nenhum save valido encontrado na pasta do Xbox selecionada.";
            }
            else if (detected.Count > 0 && !dstOk)
            {
                lblStatus.ForeColor = Color.DarkOrange;
                lblStatus.Text = string.Format("{0} container(s) detectado(s). Agora selecione a pasta \"saves\" de destino.", detected.Count);
            }
            else if (detected.Count > 0 && dstOk)
            {
                lblStatus.ForeColor = Color.ForestGreen;
                lblStatus.Text = string.Format("Pronto! {0} container(s) prontos para converter em \"saves\".", detected.Count);
            }
        }

        private static void CopyDirectory(string sourceDir, string destDir)
        {
            Directory.CreateDirectory(destDir);
            foreach (string file in Directory.GetFiles(sourceDir))
                File.Copy(file, Path.Combine(destDir, Path.GetFileName(file)), true);
            foreach (string sub in Directory.GetDirectories(sourceDir))
                CopyDirectory(sub, Path.Combine(destDir, Path.GetFileName(sub)));
        }

        private void RunConversion()
        {
            try
            {
                if (!IsDestValid())
                    throw new Exception("A pasta de destino deve ser obrigatoriamente a pasta \"saves\".");

                string savesRoot = txtDst.Text.Trim();
                if (chkBackup.Checked && Directory.Exists(savesRoot))
                {
                    string bak = savesRoot.TrimEnd('\\', '/') + ".bak-" + DateTime.Now.ToString("yyyyMMdd-HHmmss");
                    CopyDirectory(savesRoot, bak);
                }

                string dstRoot = Path.Combine(savesRoot, "0009000000000001", "00000000-0000-0000-0000-00007952987a");
                if (Directory.Exists(dstRoot))
                    Directory.Delete(dstRoot, true);
                Directory.CreateDirectory(dstRoot);

                int count = 0;
                foreach (var c in detected)
                {
                    var blobNames = c.Files.Select(f => f.Name).ToList();
                    if (blobNames.Contains("Save Game Data") && blobNames.Contains("Save Game Header"))
                    {
                        var rest = blobNames.Where(b => b != "Save Game Data" && b != "Save Game Header").ToList();
                        blobNames = new List<string> { "Save Game Data", "Save Game Header" };
                        blobNames.AddRange(rest);
                    }

                    string folder = string.Format("{0}~{1:x16}", SafeName(c.Name), Fnv1a64(c.Name));
                    string vdir = Path.Combine(dstRoot, folder, "v1");
                    Directory.CreateDirectory(vdir);

                    for (int i = 0; i < blobNames.Count; i++)
                        File.Copy(Path.Combine(c.Path, blobNames[i]), Path.Combine(vdir, i.ToString()), true);

                    File.WriteAllBytes(Path.Combine(vdir, "manifest"), MakeManifest(c.Name, c.Name, blobNames));
                    count++;
                }

                lblStatus.ForeColor = Color.ForestGreen;
                lblStatus.Text = string.Format("Concluido! {0} containers convertidos com sucesso.", count);
                MessageBox.Show(
                    string.Format("Conversao concluida com sucesso!\n\nContainers convertidos: {0}\nDestino:\n{1}", count, dstRoot),
                    "Xbox -> PC Save Converter",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            }
            catch (Exception ex)
            {
                MessageBox.Show("Erro ao converter save:\n" + ex.Message, "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
