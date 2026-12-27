using System;
using System.Drawing;
using System.Media;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace VolumeController
{
    public sealed class PasswordPromptForm : Form
    {
        private readonly Func<string, bool> _verifyPassword;
        private readonly TextBox _txtPassword;
        private readonly Label _lblError;

        public PasswordPromptForm(
            string title,
            string message,
            Func<string, bool> verifyPassword,
            string confirmButtonText)
        {
            _verifyPassword = verifyPassword;

            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            TopMost = true;
            ShowInTaskbar = true;
            AutoScaleMode = AutoScaleMode.Font;
            Font = new Font("Segoe UI", 9.5f, FontStyle.Regular);
            BackColor = Color.White;
            ClientSize = new Size(380, 195);

            Label lblMessage = new Label
            {
                Text = message,
                Location = new Point(20, 18),
                Size = new Size(340, 46),
                ForeColor = Color.FromArgb(32, 32, 32)
            };

            Label lblPassword = new Label
            {
                Text = "Senha:",
                Location = new Point(20, 70),
                AutoSize = true,
                ForeColor = Color.FromArgb(64, 64, 64)
            };

            _txtPassword = new TextBox
            {
                Location = new Point(20, 92),
                Size = new Size(340, 26),
                UseSystemPasswordChar = true
            };

            _lblError = new Label
            {
                Text = string.Empty,
                Location = new Point(20, 122),
                Size = new Size(340, 20),
                ForeColor = Color.FromArgb(196, 43, 28),
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular)
            };

            Button btnCancel = new Button
            {
                Text = "Cancelar",
                DialogResult = DialogResult.Cancel,
                Location = new Point(144, 148),
                Size = new Size(104, 32),
                FlatStyle = FlatStyle.System
            };

            Button btnConfirm = new Button
            {
                Text = confirmButtonText,
                Location = new Point(256, 148),
                Size = new Size(104, 32),
                FlatStyle = FlatStyle.System
            };
            btnConfirm.Click += OnConfirmClick;

            Controls.Add(lblMessage);
            Controls.Add(lblPassword);
            Controls.Add(_txtPassword);
            Controls.Add(_lblError);
            Controls.Add(btnCancel);
            Controls.Add(btnConfirm);

            AcceptButton = btnConfirm;
            CancelButton = btnCancel;
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Activate();
            SetForegroundWindow(Handle);
            _txtPassword.Focus();
        }

        private void OnConfirmClick(object sender, EventArgs e)
        {
            if (_verifyPassword(_txtPassword.Text))
            {
                DialogResult = DialogResult.OK;
                Close();
                return;
            }

            SystemSounds.Exclamation.Play();
            _lblError.Text = "Senha incorreta. Tente novamente.";
            _txtPassword.Clear();
            _txtPassword.Focus();
        }

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr hWnd);
    }
}
