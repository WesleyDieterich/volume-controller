using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace VolumeController
{
    public sealed class MainForm : Form
    {
        private const int WmHotKey = 0x0312;
        private const int HotKeyId = 0x5643; // "VC"
        private const uint ModAlt = 0x0001;
        private const uint ModControl = 0x0002;
        private const uint ModShift = 0x0004;
        private const uint VkV = 0x56;

        private readonly AppSettings _settings;
        private readonly CoreAudioVolumeService _audioService;
        private readonly Timer _guardTimer;

        private readonly Label _lblCurrentVolume;
        private readonly ProgressBar _prgCurrentVolume;
        private readonly Panel _statusBanner;
        private readonly Label _lblStatus;
        private readonly Button _btnLockNow;

        private readonly TrackBar _trkMaxVolume;
        private readonly NumericUpDown _numMaxVolume;
        private readonly NumericUpDown _numUnlockMinutes;
        private readonly CheckBox _chkStartWithWindows;
        private readonly Label _lblSettingsFeedback;

        private readonly Label _lblDefaultPasswordHint;
        private readonly TextBox _txtCurrentPassword;
        private readonly TextBox _txtNewPassword;
        private readonly TextBox _txtConfirmPassword;
        private readonly Label _lblPasswordFeedback;

        private readonly object _guardLock = new object();
        private DateTime? _unlockUntilUtc;
        private DateTime _lastPromptDismissedUtc = DateTime.MinValue;
        private bool _isPasswordPromptOpen;
        private int? _pendingAttemptedVolume;
        private bool _allowExit;
        private bool _syncingVolumeInputs;
        private bool _hotKeyRegistered;
        private bool _startHiddenPending;

        public MainForm(AppSettings settings, bool startInBackground)
        {
            _settings = settings;
            _startHiddenPending = startInBackground;
            _audioService = new CoreAudioVolumeService();

            Text = "Controle de Volume";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.Font;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            BackColor = Color.FromArgb(245, 247, 250);
            ClientSize = new Size(470, 642);

            _statusBanner = new Panel
            {
                Location = new Point(16, 16),
                Size = new Size(438, 86),
                BackColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle
            };

            _lblCurrentVolume = new Label
            {
                Text = "Volume atual do Windows: --%",
                Location = new Point(14, 12),
                Size = new Size(280, 22),
                Font = new Font("Segoe UI", 10f, FontStyle.Bold),
                ForeColor = Color.FromArgb(30, 30, 30)
            };

            _btnLockNow = new Button
            {
                Text = "Bloquear agora",
                Location = new Point(316, 10),
                Size = new Size(108, 28),
                Visible = false,
                FlatStyle = FlatStyle.System
            };
            _btnLockNow.Click += OnLockNowClick;

            _prgCurrentVolume = new ProgressBar
            {
                Location = new Point(14, 40),
                Size = new Size(408, 12),
                Minimum = 0,
                Maximum = 100,
                Style = ProgressBarStyle.Continuous
            };

            _lblStatus = new Label
            {
                Text = string.Empty,
                Location = new Point(14, 58),
                Size = new Size(408, 20),
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                ForeColor = Color.FromArgb(16, 124, 16)
            };

            _statusBanner.Controls.Add(_lblCurrentVolume);
            _statusBanner.Controls.Add(_btnLockNow);
            _statusBanner.Controls.Add(_prgCurrentVolume);
            _statusBanner.Controls.Add(_lblStatus);

            GroupBox grpVolume = new GroupBox
            {
                Text = "Limite de Volume e Inicialização",
                Location = new Point(16, 114),
                Size = new Size(438, 222),
                BackColor = Color.White,
                ForeColor = Color.FromArgb(40, 40, 40)
            };

            Label lblMaxTitle = new Label
            {
                Text = "Volume máximo permitido (%):",
                Location = new Point(16, 28),
                AutoSize = true
            };

            _numMaxVolume = new NumericUpDown
            {
                Location = new Point(352, 24),
                Size = new Size(68, 26),
                Minimum = 0,
                Maximum = 100,
                Value = _settings.MaxVolume
            };
            _numMaxVolume.ValueChanged += OnNumericMaxVolumeChanged;

            _trkMaxVolume = new TrackBar
            {
                Location = new Point(12, 54),
                Size = new Size(412, 42),
                Minimum = 0,
                Maximum = 100,
                TickFrequency = 10,
                Value = _settings.MaxVolume
            };
            _trkMaxVolume.ValueChanged += OnTrackBarMaxVolumeChanged;

            Label lblMinutesTitle = new Label
            {
                Text = "Tempo sem pedir senha após liberar (minutos):",
                Location = new Point(16, 108),
                AutoSize = true
            };

            _numUnlockMinutes = new NumericUpDown
            {
                Location = new Point(352, 104),
                Size = new Size(68, 26),
                Minimum = 1,
                Maximum = 1440,
                Value = _settings.UnlockDurationMinutes
            };

            _chkStartWithWindows = new CheckBox
            {
                Text = "Iniciar automaticamente com o Windows (em segundo plano)",
                Location = new Point(16, 140),
                AutoSize = true,
                Checked = WindowsStartupManager.IsEnabled()
            };

            Button btnSaveSettings = new Button
            {
                Text = "Salvar Configurações",
                Location = new Point(268, 176),
                Size = new Size(152, 32),
                FlatStyle = FlatStyle.System
            };
            btnSaveSettings.Click += OnSaveSettingsClick;

            _lblSettingsFeedback = new Label
            {
                Text = string.Empty,
                Location = new Point(16, 182),
                Size = new Size(242, 22),
                ForeColor = Color.FromArgb(16, 124, 16),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular)
            };

            grpVolume.Controls.Add(lblMaxTitle);
            grpVolume.Controls.Add(_numMaxVolume);
            grpVolume.Controls.Add(_trkMaxVolume);
            grpVolume.Controls.Add(lblMinutesTitle);
            grpVolume.Controls.Add(_numUnlockMinutes);
            grpVolume.Controls.Add(_chkStartWithWindows);
            grpVolume.Controls.Add(_lblSettingsFeedback);
            grpVolume.Controls.Add(btnSaveSettings);

            GroupBox grpPassword = new GroupBox
            {
                Text = "Configurar Senha",
                Location = new Point(16, 348),
                Size = new Size(438, 186),
                BackColor = Color.White,
                ForeColor = Color.FromArgb(40, 40, 40)
            };

            _lblDefaultPasswordHint = new Label
            {
                Text = "Senha padrão inicial: " + AppSettings.DefaultPassword,
                Location = new Point(16, 24),
                Size = new Size(404, 20),
                ForeColor = Color.FromArgb(0, 102, 204),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Italic),
                Visible = _settings.IsDefaultPassword
            };

            Label lblCurrentPwd = new Label
            {
                Text = "Senha atual:",
                Location = new Point(16, 52),
                Size = new Size(140, 22)
            };

            _txtCurrentPassword = new TextBox
            {
                Location = new Point(166, 48),
                Size = new Size(254, 26),
                UseSystemPasswordChar = true
            };

            Label lblNewPwd = new Label
            {
                Text = "Nova senha:",
                Location = new Point(16, 84),
                Size = new Size(140, 22)
            };

            _txtNewPassword = new TextBox
            {
                Location = new Point(166, 80),
                Size = new Size(254, 26),
                UseSystemPasswordChar = true
            };

            Label lblConfirmPwd = new Label
            {
                Text = "Confirmar nova senha:",
                Location = new Point(16, 116),
                Size = new Size(146, 22)
            };

            _txtConfirmPassword = new TextBox
            {
                Location = new Point(166, 112),
                Size = new Size(254, 26),
                UseSystemPasswordChar = true
            };

            _lblPasswordFeedback = new Label
            {
                Text = string.Empty,
                Location = new Point(16, 152),
                Size = new Size(274, 22),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular)
            };

            Button btnChangePassword = new Button
            {
                Text = "Alterar Senha",
                Location = new Point(298, 146),
                Size = new Size(122, 30),
                FlatStyle = FlatStyle.System
            };
            btnChangePassword.Click += OnChangePasswordClick;

            grpPassword.Controls.Add(_lblDefaultPasswordHint);
            grpPassword.Controls.Add(lblCurrentPwd);
            grpPassword.Controls.Add(_txtCurrentPassword);
            grpPassword.Controls.Add(lblNewPwd);
            grpPassword.Controls.Add(_txtNewPassword);
            grpPassword.Controls.Add(lblConfirmPwd);
            grpPassword.Controls.Add(_txtConfirmPassword);
            grpPassword.Controls.Add(_lblPasswordFeedback);
            grpPassword.Controls.Add(btnChangePassword);

            Label lblBackgroundInfo = new Label
            {
                Text = "Ao fechar esta janela (X), o programa continua ativo em segundo plano sem aparecer na bandeja. Para reabrir, execute o programa novamente ou pressione Ctrl + Alt + Shift + V.",
                Location = new Point(16, 542),
                Size = new Size(438, 48),
                ForeColor = Color.FromArgb(95, 95, 95),
                Font = new Font("Segoe UI", 8.25f, FontStyle.Regular)
            };

            Button btnHide = new Button
            {
                Text = "Ocultar em 2º Plano",
                Location = new Point(16, 596),
                Size = new Size(165, 32),
                FlatStyle = FlatStyle.System
            };
            btnHide.Click += delegate { HideToBackground(); };

            Button btnExit = new Button
            {
                Text = "Encerrar Programa",
                Location = new Point(304, 596),
                Size = new Size(150, 32),
                FlatStyle = FlatStyle.System
            };
            btnExit.Click += OnExitProgramClick;

            Controls.Add(_statusBanner);
            Controls.Add(grpVolume);
            Controls.Add(grpPassword);
            Controls.Add(lblBackgroundInfo);
            Controls.Add(btnHide);
            Controls.Add(btnExit);

            _audioService.VolumeChanged += OnAudioServiceVolumeChanged;
            _audioService.AudioDeviceChanged += OnAudioDeviceChanged;

            _guardTimer = new Timer { Interval = 250 };
            _guardTimer.Tick += OnGuardTimerTick;
            _guardTimer.Start();

            EnforceVolumeSilentlyIfNeeded();
            UpdateStatusDisplay();
        }

        protected override void SetVisibleCore(bool value)
        {
            if (_startHiddenPending && value)
            {
                _startHiddenPending = false;
                if (!IsHandleCreated)
                {
                    CreateHandle();
                }

                base.SetVisibleCore(false);
                return;
            }

            base.SetVisibleCore(value);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            _hotKeyRegistered = RegisterHotKey(Handle, HotKeyId, ModControl | ModAlt | ModShift, VkV);
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            if (_hotKeyRegistered)
            {
                UnregisterHotKey(Handle, HotKeyId);
                _hotKeyRegistered = false;
            }

            base.OnHandleDestroyed(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmHotKey && m.WParam.ToInt32() == HotKeyId)
            {
                ShowAndActivate();
                return;
            }

            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_allowExit &&
                e.CloseReason != CloseReason.WindowsShutDown &&
                e.CloseReason != CloseReason.TaskManagerClosing)
            {
                e.Cancel = true;
                HideToBackground();
                return;
            }

            base.OnFormClosing(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _guardTimer.Stop();
                _guardTimer.Dispose();
                _audioService.VolumeChanged -= OnAudioServiceVolumeChanged;
                _audioService.AudioDeviceChanged -= OnAudioDeviceChanged;
                _audioService.Dispose();
            }

            base.Dispose(disposing);
        }

        public void ShowAndActivate()
        {
            if (IsDisposed)
            {
                return;
            }

            if (InvokeRequired)
            {
                BeginInvoke((MethodInvoker)ShowAndActivate);
                return;
            }

            if (!Visible)
            {
                Show();
            }

            if (WindowState == FormWindowState.Minimized)
            {
                WindowState = FormWindowState.Normal;
            }

            Activate();
            SetForegroundWindow(Handle);
            _chkStartWithWindows.Checked = WindowsStartupManager.IsEnabled();
            UpdateStatusDisplay();
        }

        private void HideToBackground()
        {
            Hide();
        }

        private bool IsCurrentlyUnlocked()
        {
            lock (_guardLock)
            {
                return _unlockUntilUtc.HasValue && DateTime.UtcNow < _unlockUntilUtc.Value;
            }
        }

        private void OnAudioServiceVolumeChanged(int newPercent, bool isSelfChange)
        {
            if (isSelfChange)
            {
                SafeBeginInvoke(UpdateStatusDisplay);
                return;
            }

            int maxVolume;
            bool unlocked;
            lock (_guardLock)
            {
                maxVolume = _settings.MaxVolume;
                unlocked = _unlockUntilUtc.HasValue && DateTime.UtcNow < _unlockUntilUtc.Value;
            }

            if (!unlocked && newPercent > maxVolume)
            {
                _audioService.SetMasterVolumePercent(maxVolume);
                SafeBeginInvoke(delegate { HandleVolumeExceededOnUiThread(newPercent); });
                return;
            }

            SafeBeginInvoke(UpdateStatusDisplay);
        }

        private void OnAudioDeviceChanged()
        {
            SafeBeginInvoke(delegate
            {
                EnforceVolumeSilentlyIfNeeded();
                UpdateStatusDisplay();
            });
        }

        private void OnGuardTimerTick(object sender, EventArgs e)
        {
            bool unlockJustExpired = false;
            int maxVolume;

            lock (_guardLock)
            {
                maxVolume = _settings.MaxVolume;
                if (_unlockUntilUtc.HasValue && DateTime.UtcNow >= _unlockUntilUtc.Value)
                {
                    _unlockUntilUtc = null;
                    unlockJustExpired = true;
                }
            }

            if (unlockJustExpired)
            {
                EnforceVolumeSilentlyIfNeeded();
            }
            else if (!IsCurrentlyUnlocked())
            {
                int? current = _audioService.GetMasterVolumePercent();
                if (current.HasValue && current.Value > maxVolume)
                {
                    _audioService.SetMasterVolumePercent(maxVolume);
                    HandleVolumeExceededOnUiThread(current.Value);
                }
            }

            if (Visible)
            {
                UpdateStatusDisplay();
            }
        }

        private void HandleVolumeExceededOnUiThread(int attemptedVolume)
        {
            if (IsDisposed || IsCurrentlyUnlocked())
            {
                return;
            }

            int maxVolume = _settings.MaxVolume;

            if (_isPasswordPromptOpen)
            {
                _pendingAttemptedVolume = attemptedVolume;
                _audioService.SetMasterVolumePercent(maxVolume);
                return;
            }

            if ((DateTime.UtcNow - _lastPromptDismissedUtc) < TimeSpan.FromSeconds(1.2))
            {
                _audioService.SetMasterVolumePercent(maxVolume);
                return;
            }

            _isPasswordPromptOpen = true;
            _pendingAttemptedVolume = attemptedVolume;

            try
            {
                int minutes = _settings.UnlockDurationMinutes;
                string minuteLabel = minutes == 1 ? "1 minuto" : minutes + " minutos";
                string message =
                    "O volume tentou ultrapassar o limite máximo de " + maxVolume + "%.\n" +
                    "Digite a senha para liberar o volume por " + minuteLabel + ":";

                using (PasswordPromptForm prompt = new PasswordPromptForm(
                    "Volume Protegido por Senha",
                    message,
                    _settings.VerifyPassword,
                    "Desbloquear"))
                {
                    DialogResult result = Visible ? prompt.ShowDialog(this) : prompt.ShowDialog();
                    if (result == DialogResult.OK)
                    {
                        lock (_guardLock)
                        {
                            _unlockUntilUtc = DateTime.UtcNow.AddMinutes(_settings.UnlockDurationMinutes);
                        }

                        if (_pendingAttemptedVolume.HasValue)
                        {
                            _audioService.SetMasterVolumePercent(_pendingAttemptedVolume.Value);
                        }
                    }
                    else
                    {
                        _audioService.SetMasterVolumePercent(_settings.MaxVolume);
                        _lastPromptDismissedUtc = DateTime.UtcNow;
                    }
                }
            }
            finally
            {
                _isPasswordPromptOpen = false;
                _pendingAttemptedVolume = null;
                UpdateStatusDisplay();
            }
        }

        private void EnforceVolumeSilentlyIfNeeded()
        {
            if (IsCurrentlyUnlocked())
            {
                return;
            }

            int? current = _audioService.GetMasterVolumePercent();
            int maxVolume;
            lock (_guardLock)
            {
                maxVolume = _settings.MaxVolume;
            }

            if (current.HasValue && current.Value > maxVolume)
            {
                _audioService.SetMasterVolumePercent(maxVolume);
            }
        }

        private void UpdateStatusDisplay()
        {
            if (IsDisposed)
            {
                return;
            }

            int? current = _audioService.GetMasterVolumePercent();
            if (current.HasValue)
            {
                _lblCurrentVolume.Text = "Volume atual do Windows: " + current.Value + "%";
                _prgCurrentVolume.Value = AppSettings.Clamp(current.Value, 0, 100);
            }
            else
            {
                _lblCurrentVolume.Text = "Volume atual do Windows: indisponível";
                _prgCurrentVolume.Value = 0;
            }

            DateTime? unlockUntil;
            int maxVolume;
            lock (_guardLock)
            {
                unlockUntil = _unlockUntilUtc;
                maxVolume = _settings.MaxVolume;
            }

            if (unlockUntil.HasValue && DateTime.UtcNow < unlockUntil.Value)
            {
                TimeSpan remaining = unlockUntil.Value - DateTime.UtcNow;
                string formatted = remaining.TotalHours >= 1
                    ? remaining.ToString(@"hh\:mm\:ss")
                    : remaining.ToString(@"mm\:ss");

                _lblStatus.Text = "Desbloqueado — proteção retorna em " + formatted;
                _lblStatus.ForeColor = Color.FromArgb(180, 100, 0);
                _btnLockNow.Visible = true;
            }
            else
            {
                _lblStatus.Text = "Proteção ativa — limite máximo de " + maxVolume + "%";
                _lblStatus.ForeColor = Color.FromArgb(16, 124, 16);
                _btnLockNow.Visible = false;
            }
        }

        private void OnTrackBarMaxVolumeChanged(object sender, EventArgs e)
        {
            if (_syncingVolumeInputs)
            {
                return;
            }

            _syncingVolumeInputs = true;
            _numMaxVolume.Value = _trkMaxVolume.Value;
            _syncingVolumeInputs = false;
        }

        private void OnNumericMaxVolumeChanged(object sender, EventArgs e)
        {
            if (_syncingVolumeInputs)
            {
                return;
            }

            _syncingVolumeInputs = true;
            _trkMaxVolume.Value = (int)_numMaxVolume.Value;
            _syncingVolumeInputs = false;
        }

        private void OnSaveSettingsClick(object sender, EventArgs e)
        {
            int newMax = (int)_numMaxVolume.Value;
            int newMinutes = (int)_numUnlockMinutes.Value;

            lock (_guardLock)
            {
                _settings.MaxVolume = newMax;
                _settings.UnlockDurationMinutes = newMinutes;
            }

            _settings.Save();
            try
            {
                WindowsStartupManager.SetEnabled(_chkStartWithWindows.Checked);
            }
            catch
            {
                _lblSettingsFeedback.ForeColor = Color.FromArgb(196, 43, 28);
                _lblSettingsFeedback.Text = "Salvo, mas falhou ao configurar inicialização.";
                EnforceVolumeSilentlyIfNeeded();
                UpdateStatusDisplay();
                return;
            }

            EnforceVolumeSilentlyIfNeeded();
            UpdateStatusDisplay();

            _lblSettingsFeedback.ForeColor = Color.FromArgb(16, 124, 16);
            _lblSettingsFeedback.Text = "Configurações salvas com sucesso!";
        }

        private void OnChangePasswordClick(object sender, EventArgs e)
        {
            string currentPwd = _txtCurrentPassword.Text;
            string newPwd = _txtNewPassword.Text;
            string confirmPwd = _txtConfirmPassword.Text;

            if (!_settings.VerifyPassword(currentPwd))
            {
                ShowPasswordFeedback("A senha atual está incorreta.", true);
                _txtCurrentPassword.SelectAll();
                _txtCurrentPassword.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(newPwd))
            {
                ShowPasswordFeedback("Digite uma nova senha válida.", true);
                _txtNewPassword.Focus();
                return;
            }

            if (newPwd != confirmPwd)
            {
                ShowPasswordFeedback("A confirmação da nova senha não confere.", true);
                _txtConfirmPassword.SelectAll();
                _txtConfirmPassword.Focus();
                return;
            }

            _settings.SetPassword(newPwd, false);
            _settings.Save();

            _txtCurrentPassword.Clear();
            _txtNewPassword.Clear();
            _txtConfirmPassword.Clear();
            _lblDefaultPasswordHint.Visible = false;

            ShowPasswordFeedback("Senha alterada com sucesso!", false);
        }

        private void ShowPasswordFeedback(string message, bool isError)
        {
            _lblPasswordFeedback.ForeColor = isError
                ? Color.FromArgb(196, 43, 28)
                : Color.FromArgb(16, 124, 16);
            _lblPasswordFeedback.Text = message;
        }

        private void OnLockNowClick(object sender, EventArgs e)
        {
            lock (_guardLock)
            {
                _unlockUntilUtc = null;
            }

            EnforceVolumeSilentlyIfNeeded();
            UpdateStatusDisplay();
        }

        private void OnExitProgramClick(object sender, EventArgs e)
        {
            using (PasswordPromptForm prompt = new PasswordPromptForm(
                "Encerrar Controle de Volume",
                "Digite a senha para encerrar completamente o programa:",
                _settings.VerifyPassword,
                "Encerrar"))
            {
                if (prompt.ShowDialog(this) == DialogResult.OK)
                {
                    _allowExit = true;
                    Close();
                }
            }
        }

        private void SafeBeginInvoke(Action action)
        {
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }

            try
            {
                BeginInvoke((MethodInvoker)delegate { action(); });
            }
            catch
            {
            }
        }

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);
    }
}
