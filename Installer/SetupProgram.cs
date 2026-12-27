using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Windows.Forms;

namespace VolumeControllerInstaller
{
    internal static class SetupProgram
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SetupForm());
        }
    }

    internal sealed class SetupForm : Form
    {
        private const string AppDisplayName = "Controle de Volume";
        private const string AppVersion = "1.0.0";
        private const string ExeFileName = "VolumeController.exe";
        private const string ShortcutFileName = "Controle de Volume.lnk";

        private readonly TextBox _txtInstallDir;
        private readonly CheckBox _chkStartWithWindows;
        private readonly CheckBox _chkStartMenuShortcut;
        private readonly CheckBox _chkDesktopShortcut;
        private readonly CheckBox _chkLaunchAfterInstall;
        private readonly ProgressBar _progressBar;
        private readonly Label _lblStatus;
        private readonly Button _btnInstall;
        private readonly Button _btnUninstall;
        private readonly Button _btnClose;

        public SetupForm()
        {
            Text = "Instalador - " + AppDisplayName + " " + AppVersion;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            BackColor = Color.FromArgb(245, 247, 250);
            ClientSize = new Size(490, 410);

            Panel headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 76,
                BackColor = Color.White
            };

            Label lblTitle = new Label
            {
                Text = AppDisplayName + " " + AppVersion,
                Location = new Point(20, 14),
                AutoSize = true,
                Font = new Font("Segoe UI", 13f, FontStyle.Bold),
                ForeColor = Color.FromArgb(25, 25, 25)
            };

            Label lblSubtitle = new Label
            {
                Text = "Escolha a pasta e as opções para instalar a versão final.",
                Location = new Point(21, 44),
                AutoSize = true,
                ForeColor = Color.FromArgb(90, 90, 90)
            };

            Panel divider = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 1,
                BackColor = Color.FromArgb(220, 224, 230)
            };

            headerPanel.Controls.Add(lblTitle);
            headerPanel.Controls.Add(lblSubtitle);
            headerPanel.Controls.Add(divider);

            Label lblFolder = new Label
            {
                Text = "Pasta de instalação:",
                Location = new Point(20, 92),
                AutoSize = true
            };

            string defaultDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Programs",
                "VolumeController");

            _txtInstallDir = new TextBox
            {
                Text = defaultDir,
                Location = new Point(20, 114),
                Size = new Size(354, 26)
            };

            Button btnBrowse = new Button
            {
                Text = "Procurar...",
                Location = new Point(382, 112),
                Size = new Size(88, 28),
                FlatStyle = FlatStyle.System
            };
            btnBrowse.Click += OnBrowseClick;

            GroupBox grpOptions = new GroupBox
            {
                Text = "Opções de Instalação",
                Location = new Point(20, 152),
                Size = new Size(450, 142),
                BackColor = Color.White
            };

            _chkStartWithWindows = new CheckBox
            {
                Text = "Iniciar automaticamente com o Windows (em segundo plano)",
                Location = new Point(16, 28),
                AutoSize = true,
                Checked = true
            };

            _chkStartMenuShortcut = new CheckBox
            {
                Text = "Criar atalho no Menu Iniciar",
                Location = new Point(16, 56),
                AutoSize = true,
                Checked = true
            };

            _chkDesktopShortcut = new CheckBox
            {
                Text = "Criar atalho na Área de Trabalho",
                Location = new Point(16, 84),
                AutoSize = true,
                Checked = true
            };

            _chkLaunchAfterInstall = new CheckBox
            {
                Text = "Abrir o Controle de Volume ao concluir",
                Location = new Point(16, 112),
                AutoSize = true,
                Checked = true
            };

            grpOptions.Controls.Add(_chkStartWithWindows);
            grpOptions.Controls.Add(_chkStartMenuShortcut);
            grpOptions.Controls.Add(_chkDesktopShortcut);
            grpOptions.Controls.Add(_chkLaunchAfterInstall);

            _progressBar = new ProgressBar
            {
                Location = new Point(20, 308),
                Size = new Size(450, 16),
                Minimum = 0,
                Maximum = 100,
                Style = ProgressBarStyle.Continuous
            };

            _lblStatus = new Label
            {
                Text = "Pronto para instalar.",
                Location = new Point(20, 330),
                Size = new Size(450, 20),
                ForeColor = Color.FromArgb(70, 70, 70)
            };

            _btnUninstall = new Button
            {
                Text = "Desinstalar",
                Location = new Point(20, 362),
                Size = new Size(105, 32),
                FlatStyle = FlatStyle.System
            };
            _btnUninstall.Click += OnUninstallClick;

            _btnClose = new Button
            {
                Text = "Fechar",
                Location = new Point(268, 362),
                Size = new Size(94, 32),
                FlatStyle = FlatStyle.System
            };
            _btnClose.Click += delegate { Close(); };

            _btnInstall = new Button
            {
                Text = "Instalar",
                Location = new Point(370, 362),
                Size = new Size(100, 32),
                FlatStyle = FlatStyle.System
            };
            _btnInstall.Click += OnInstallClick;

            Controls.Add(headerPanel);
            Controls.Add(lblFolder);
            Controls.Add(_txtInstallDir);
            Controls.Add(btnBrowse);
            Controls.Add(grpOptions);
            Controls.Add(_progressBar);
            Controls.Add(_lblStatus);
            Controls.Add(_btnUninstall);
            Controls.Add(_btnClose);
            Controls.Add(_btnInstall);

            AcceptButton = _btnInstall;
            CancelButton = _btnClose;
        }

        private void OnBrowseClick(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Selecione a pasta onde o Controle de Volume será instalado:";
                dialog.SelectedPath = _txtInstallDir.Text;
                if (dialog.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(dialog.SelectedPath))
                {
                    _txtInstallDir.Text = dialog.SelectedPath;
                }
            }
        }

        private void OnInstallClick(object sender, EventArgs e)
        {
            string sourceAppDir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "app");
            if (!Directory.Exists(sourceAppDir) || !File.Exists(Path.Combine(sourceAppDir, ExeFileName)))
            {
                MessageBox.Show(
                    this,
                    "A pasta 'app' com os arquivos do Controle de Volume não foi encontrada junto ao instalador.",
                    "Arquivos não encontrados",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            string targetDir = _txtInstallDir.Text.Trim();
            if (string.IsNullOrWhiteSpace(targetDir))
            {
                MessageBox.Show(this, "Informe uma pasta de instalação válida.", "Atenção", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SetBusy(true);
            try
            {
                UpdateProgress(15, "Preparando pasta de destino...");
                Directory.CreateDirectory(targetDir);

                string[] files = Directory.GetFiles(sourceAppDir, "*", SearchOption.TopDirectoryOnly);
                if (files.Length == 0)
                {
                    throw new InvalidOperationException("Nenhum arquivo encontrado na pasta de origem.");
                }

                for (int i = 0; i < files.Length; i++)
                {
                    string filePath = files[i];
                    string fileName = Path.GetFileName(filePath);
                    string destPath = Path.Combine(targetDir, fileName);

                    int pct = 20 + (int)((i + 1) * 45.0 / files.Length);
                    UpdateProgress(pct, "Copiando " + fileName + "...");
                    File.Copy(filePath, destPath, true);
                }

                string installedExe = Path.Combine(targetDir, ExeFileName);

                UpdateProgress(75, "Configurando inicialização com o Windows...");
                string startupShortcut = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Startup),
                    ShortcutFileName);

                if (_chkStartWithWindows.Checked)
                {
                    CreateShortcut(startupShortcut, installedExe, "--background", targetDir, "Controle de Volume do Windows");
                }
                else if (File.Exists(startupShortcut))
                {
                    File.Delete(startupShortcut);
                }

                UpdateProgress(85, "Criando atalhos...");
                string startMenuShortcut = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.Programs),
                    ShortcutFileName);

                if (_chkStartMenuShortcut.Checked)
                {
                    CreateShortcut(startMenuShortcut, installedExe, string.Empty, targetDir, "Controle de Volume do Windows");
                }
                else if (File.Exists(startMenuShortcut))
                {
                    File.Delete(startMenuShortcut);
                }

                string desktopShortcut = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    ShortcutFileName);

                if (_chkDesktopShortcut.Checked)
                {
                    CreateShortcut(desktopShortcut, installedExe, string.Empty, targetDir, "Controle de Volume do Windows");
                }
                else if (File.Exists(desktopShortcut))
                {
                    File.Delete(desktopShortcut);
                }

                UpdateProgress(100, "Instalação concluída com sucesso!");

                if (_chkLaunchAfterInstall.Checked)
                {
                    ProcessStartInfo psi = new ProcessStartInfo
                    {
                        FileName = installedExe,
                        WorkingDirectory = targetDir,
                        UseShellExecute = true
                    };
                    Process.Start(psi);
                }

                MessageBox.Show(
                    this,
                    "O " + AppDisplayName + " foi instalado com sucesso em:\n" + targetDir +
                    (_chkStartWithWindows.Checked ? "\n\nA inicialização automática com o Windows foi ativada." : string.Empty),
                    "Instalação Concluída",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                Close();
            }
            catch (IOException)
            {
                UpdateProgress(0, "Falha ao copiar arquivos em uso.");
                MessageBox.Show(
                    this,
                    "Não foi possível substituir os arquivos porque o Controle de Volume está aberto.\n\n" +
                    "Abra o Controle de Volume, clique em 'Encerrar Programa' (com sua senha) e tente instalar novamente.",
                    "Programa em Execução",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                UpdateProgress(0, "Erro na instalação.");
                MessageBox.Show(
                    this,
                    "Ocorreu um erro durante a instalação:\n" + ex.Message,
                    "Erro",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void OnUninstallClick(object sender, EventArgs e)
        {
            string targetDir = _txtInstallDir.Text.Trim();
            DialogResult confirm = MessageBox.Show(
                this,
                "Deseja remover o " + AppDisplayName + ", seus atalhos e a inicialização com o Windows?",
                "Confirmar Desinstalação",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm != DialogResult.Yes)
            {
                return;
            }

            SetBusy(true);
            try
            {
                UpdateProgress(30, "Removendo atalhos e inicialização...");
                DeleteFileIfExists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Startup), ShortcutFileName));
                DeleteFileIfExists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), ShortcutFileName));
                DeleteFileIfExists(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), ShortcutFileName));

                UpdateProgress(70, "Removendo arquivos instalados...");
                if (!string.IsNullOrWhiteSpace(targetDir) && Directory.Exists(targetDir))
                {
                    Directory.Delete(targetDir, true);
                }

                UpdateProgress(100, "Desinstalação concluída.");
                MessageBox.Show(
                    this,
                    "O " + AppDisplayName + " foi removido com sucesso.",
                    "Desinstalação Concluída",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (IOException)
            {
                UpdateProgress(0, "Arquivos em uso.");
                MessageBox.Show(
                    this,
                    "O Controle de Volume ainda está em execução.\nEncerre o programa pela interface antes de desinstalar.",
                    "Programa em Execução",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                UpdateProgress(0, "Erro na desinstalação.");
                MessageBox.Show(
                    this,
                    "Erro ao desinstalar:\n" + ex.Message,
                    "Erro",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void SetBusy(bool busy)
        {
            _btnInstall.Enabled = !busy;
            _btnUninstall.Enabled = !busy;
            _btnClose.Enabled = !busy;
            _txtInstallDir.Enabled = !busy;
            Cursor = busy ? Cursors.WaitCursor : Cursors.Default;
        }

        private void UpdateProgress(int percent, string statusText)
        {
            _progressBar.Value = Math.Max(0, Math.Min(100, percent));
            _lblStatus.Text = statusText;
            Application.DoEvents();
        }

        private static void DeleteFileIfExists(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        private static void CreateShortcut(
            string shortcutPath,
            string targetPath,
            string arguments,
            string workingDirectory,
            string description)
        {
            string directory = Path.GetDirectoryName(shortcutPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            IShellLinkW link = (IShellLinkW)new ShellLinkComObject();
            try
            {
                link.SetPath(targetPath);
                if (!string.IsNullOrEmpty(arguments))
                {
                    link.SetArguments(arguments);
                }

                if (!string.IsNullOrEmpty(workingDirectory))
                {
                    link.SetWorkingDirectory(workingDirectory);
                }

                if (!string.IsNullOrEmpty(description))
                {
                    link.SetDescription(description);
                }

                IPersistFile persistFile = (IPersistFile)link;
                persistFile.Save(shortcutPath, false);
            }
            finally
            {
                Marshal.ReleaseComObject(link);
            }
        }

        [ComImport]
        [Guid("00021401-0000-0000-C000-000000000046")]
        private class ShellLinkComObject
        {
        }

        [ComImport]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        [Guid("000214F9-0000-0000-C000-000000000046")]
        private interface IShellLinkW
        {
            void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cchMaxPath, IntPtr pfd, uint fFlags);
            void GetIDList(out IntPtr ppidl);
            void SetIDList(IntPtr pidl);
            void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cchMaxName);
            void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
            void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cchMaxPath);
            void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
            void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cchMaxPath);
            void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
            void GetHotkey(out ushort pwHotkey);
            void SetHotkey(ushort wHotkey);
            void GetShowCmd(out int piShowCmd);
            void SetShowCmd(int iShowCmd);
            void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cchIconPath, out int piIcon);
            void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
            void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, uint dwReserved);
            void Resolve(IntPtr hwnd, uint fFlags);
            void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
        }
    }
}
