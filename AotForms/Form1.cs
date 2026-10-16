using Client;
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using static AotForms.AimVisible;

namespace AotForms
{
    public partial class Form1 : Form
    {
        public static string LoggedUser = "";
        public static string LoggedExpire = "";

        IntPtr mainHandle;
        private bool dragging;
        private Point dragStart;

        // ===== Flux UI Colors =====
        private readonly Color background = Color.FromArgb(15, 15, 15);
        private readonly Color panelLine = Color.FromArgb(40, 40, 40);
        private readonly Color border = Color.FromArgb(57, 57, 57);
        private readonly Color text = Color.FromArgb(205, 205, 205);
        private readonly Color mutedText = Color.FromArgb(150, 150, 150);
        private readonly Color accent = Color.FromArgb(210, 76, 190);
        private readonly Color inputBg = Color.FromArgb(25, 25, 31);

        // ===== Custom Button =====
        private class DarkButton : Button
        {
            public DarkButton()
            {
                this.FlatStyle = FlatStyle.Flat;
                this.FlatAppearance.BorderSize = 0;
                this.BackColor = Color.FromArgb(210, 76, 190);
                this.ForeColor = Color.White;
                this.Font = new Font("Segoe UI", 10f, FontStyle.Bold);
                this.Cursor = Cursors.Hand;
            }
            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                GraphicsPath path = GetRoundRect(this.ClientRectangle, 8);
                this.Region = new Region(path);
            }
            private GraphicsPath GetRoundRect(Rectangle rect, int radius)
            {
                GraphicsPath path = new GraphicsPath();
                path.AddArc(rect.X, rect.Y, radius * 2, radius * 2, 180, 90);
                path.AddArc(rect.Right - radius * 2, rect.Y, radius * 2, radius * 2, 270, 90);
                path.AddArc(rect.Right - radius * 2, rect.Bottom - radius * 2, radius * 2, radius * 2, 0, 90);
                path.AddArc(rect.X, rect.Bottom - radius * 2, radius * 2, radius * 2, 90, 90);
                path.CloseFigure();
                return path;
            }
        }

        public static SultanAuth.Client SultanApp = new SultanAuth.Client(
            "flux-enemypull",
            "1.0",
            "556ea9247a6247d7ab9b4c9ba3498ee04643c5194eca44639090637c635077ae",
            "9b8be74f-4a90-45e7-aef9-28ca4c021b1e"
        );

        public Form1(IntPtr handle)
        {
            mainHandle = handle;
            SetupForm();
            this.DoubleBuffered = true;
            this.Load += Form1_Load;
        }

        private void SetupForm()
        {
            this.Name = "FluxLogin";
            this.Text = "FLUX CORP LOGIN";
            // Compact size
            this.Size = new Size(380, 460);
            this.MinimumSize = this.Size;
            this.MaximumSize = this.Size;
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = background;
            this.KeyPreview = true;

            using (var path = RoundedRect(new Rectangle(0, 0, this.Width, this.Height), 10))
                this.Region = new Region(path);

            this.MouseDown += FormMouseDown;
            this.MouseMove += FormMouseMove;
            this.MouseUp += FormMouseUp;

            CreateUI();
        }

        private void CreateUI()
        {
            // ---- CENTERED LAYOUT ----
            int centerX = this.Width / 2;
            int fieldWidth = 200;
            int left = centerX - fieldWidth / 2;

            // ---- HEADER ----
            Label headerTitle = new Label
            {
                Text = "FLUX CORP",
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 18f, FontStyle.Bold),
                Location = new Point(centerX - 60, 30),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            this.Controls.Add(headerTitle);

            // ---- USERNAME ----
            Label usernameLabel = new Label
            {
                Text = "USER :",
                ForeColor = mutedText,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(left, 90),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            this.Controls.Add(usernameLabel);

            Panel usernamePanel = new Panel
            {
                Location = new Point(left, 112),
                Size = new Size(fieldWidth, 32),
                BackColor = inputBg,
                BorderStyle = BorderStyle.None
            };
            usernamePanel.Paint += (s, e) =>
            {
                using (GraphicsPath path = RoundedRect(new Rectangle(0, 0, usernamePanel.Width, usernamePanel.Height), 6))
                using (Pen pen = new Pen(Color.FromArgb(75, 75, 85), 1))
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    e.Graphics.DrawPath(pen, path);
                }
            };
            this.Controls.Add(usernamePanel);

            TextBox usernameTextBox = new TextBox
            {
                Location = new Point(8, 4),
                Size = new Size(usernamePanel.Width - 16, 24),
                BackColor = inputBg,
                ForeColor = text,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 10f),
                Name = "usernameTextBox"
            };
            usernamePanel.Controls.Add(usernameTextBox);

            // ---- PASSWORD ----
            Label passwordLabel = new Label
            {
                Text = "PASS :",
                ForeColor = mutedText,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Location = new Point(left, 165),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            this.Controls.Add(passwordLabel);

            Panel passwordPanel = new Panel
            {
                Location = new Point(left, 187),
                Size = new Size(fieldWidth, 32),
                BackColor = inputBg,
                BorderStyle = BorderStyle.None
            };
            passwordPanel.Paint += (s, e) =>
            {
                using (GraphicsPath path = RoundedRect(new Rectangle(0, 0, passwordPanel.Width, passwordPanel.Height), 6))
                using (Pen pen = new Pen(Color.FromArgb(75, 75, 85), 1))
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    e.Graphics.DrawPath(pen, path);
                }
            };
            this.Controls.Add(passwordPanel);

            TextBox passwordTextBox = new TextBox
            {
                Location = new Point(8, 4),
                Size = new Size(passwordPanel.Width - 16, 24),
                BackColor = inputBg,
                ForeColor = text,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 10f),
                PasswordChar = '•',
                Name = "passwordTextBox"
            };
            passwordPanel.Controls.Add(passwordTextBox);

            // ---- LICENSE KEY (Optional) ----
            Label keyLabel = new Label
            {
                Text = "LICENSE KEY :",
                ForeColor = mutedText,
                Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                Location = new Point(left, 240),
                AutoSize = true,
                BackColor = Color.Transparent
            };
            this.Controls.Add(keyLabel);

            Panel keyPanel = new Panel
            {
                Location = new Point(left, 260),
                Size = new Size(fieldWidth, 30),
                BackColor = inputBg,
                BorderStyle = BorderStyle.None
            };
            keyPanel.Paint += (s, e) =>
            {
                using (GraphicsPath path = RoundedRect(new Rectangle(0, 0, keyPanel.Width, keyPanel.Height), 6))
                using (Pen pen = new Pen(Color.FromArgb(75, 75, 85), 1))
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    e.Graphics.DrawPath(pen, path);
                }
            };
            this.Controls.Add(keyPanel);

            TextBox keyTextBox = new TextBox
            {
                Location = new Point(6, 3),
                Size = new Size(keyPanel.Width - 12, 24),
                BackColor = inputBg,
                ForeColor = text,
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI", 9f),
                Name = "key"
            };
            keyPanel.Controls.Add(keyTextBox);

            // ---- STATUS ----
            Label statusLabel = new Label
            {
                Text = "Ready",
                ForeColor = Color.FromArgb(120, 230, 120),
                Font = new Font("Segoe UI", 9f, FontStyle.Regular),
                Location = new Point(left, 310),
                AutoSize = true,
                BackColor = Color.Transparent,
                Name = "statuslbl"
            };
            this.Controls.Add(statusLabel);

            // ---- LOGIN BUTTON (centered) ----
            DarkButton loginButton = new DarkButton
            {
                Text = "LOGIN",
                Location = new Point(left, 345),
                Size = new Size(fieldWidth, 40),
                BackColor = accent,
                Name = "shayanButton1"
            };
            loginButton.Click += async (s, e) => await LoginButton_Click(s, e, usernameTextBox, passwordTextBox, keyTextBox, statusLabel);
            this.Controls.Add(loginButton);

            // ---- WINDOW CONTROLS ----
            Label closeBtn = new Label
            {
                Text = "✕",
                ForeColor = mutedText,
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                Location = new Point(this.Width - 35, 10),
                AutoSize = true,
                Cursor = Cursors.Hand,
                BackColor = Color.Transparent
            };
            closeBtn.Click += (s, e) => Close();
            closeBtn.MouseEnter += (s, e) => closeBtn.ForeColor = Color.FromArgb(255, 100, 100);
            closeBtn.MouseLeave += (s, e) => closeBtn.ForeColor = mutedText;
            this.Controls.Add(closeBtn);

            Label minBtn = new Label
            {
                Text = "─",
                ForeColor = mutedText,
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                Location = new Point(this.Width - 65, 10),
                AutoSize = true,
                Cursor = Cursors.Hand,
                BackColor = Color.Transparent
            };
            minBtn.Click += (s, e) => this.WindowState = FormWindowState.Minimized;
            minBtn.MouseEnter += (s, e) => minBtn.ForeColor = Color.White;
            minBtn.MouseLeave += (s, e) => minBtn.ForeColor = mutedText;
            this.Controls.Add(minBtn);

            // Store references
            this.Tag = new Tuple<TextBox, TextBox, TextBox, Label>(usernameTextBox, passwordTextBox, keyTextBox, statusLabel);
        }

        private GraphicsPath RoundedRect(Rectangle rectangle, int radius)
        {
            int diameter = radius * 2;
            GraphicsPath path = new GraphicsPath();
            Rectangle arc = new Rectangle(rectangle.Location, new Size(diameter, diameter));
            path.AddArc(arc, 180, 90);
            arc.X = rectangle.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = rectangle.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = rectangle.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        // ---- Dragging ----
        private void FormMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.Y < 60)
            {
                dragging = true;
                dragStart = e.Location;
            }
        }
        private void FormMouseMove(object sender, MouseEventArgs e)
        {
            if (dragging)
            {
                Point screenPoint = PointToScreen(e.Location);
                Location = new Point(screenPoint.X - dragStart.X, screenPoint.Y - dragStart.Y);
            }
        }
        private void FormMouseUp(object sender, MouseEventArgs e) => dragging = false;

        // ---- Login / Register (unchanged) ----
        private async Task LoginButton_Click(object sender, EventArgs e, TextBox username, TextBox password, TextBox key, Label statusLabel)
        {
            statusLabel.Text = "Logging in...";
            statusLabel.ForeColor = Color.FromArgb(255, 200, 100);

            string hwid = SultanAuth.Client.GetHWID();  // Use the built-in method
            var res = await SultanApp.LoginAsync(username.Text, password.Text, hwid);  // ✅

            if (res.Success)
            {
                LoggedUser = res.Username ?? username.Text;  // Use from response

                // ===== CONVERT EXPIRY (Unix timestamp to readable date) =====
                if (res.Expires > 0)
                {
                    // Unix timestamp is in seconds since 1970
                    DateTimeOffset dateTimeOffset = DateTimeOffset.FromUnixTimeSeconds(res.Expires);
                    LoggedExpire = dateTimeOffset.ToString("yyyy-MM-dd");
                    // Or with time: dateTimeOffset.ToString("yyyy-MM-dd HH:mm:ss")
                }
                else
                {
                    LoggedExpire = "Lifetime";
                }

                statusLabel.Text = "Login Success!";
                statusLabel.ForeColor = Color.FromArgb(120, 230, 120);
                await StartCheat();
            }
            else
            {
                statusLabel.Text = "Login Failed";
                statusLabel.ForeColor = Color.FromArgb(255, 100, 100);
                MessageBox.Show(string.IsNullOrEmpty(res.Message) ? "Login failed. Please try again." : res.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task RegisterButton_Click(object sender, EventArgs e, TextBox username, TextBox password, TextBox key, Label statusLabel)
        {
            statusLabel.Text = "Registering...";
            statusLabel.ForeColor = Color.FromArgb(255, 200, 100);

            string hwid = System.Security.Principal.WindowsIdentity.GetCurrent().User.Value;
            var regRes = await SultanApp.RegisterAsync(username.Text, password.Text, key.Text, "", hwid);

            if (regRes.Success)
            {
                statusLabel.Text = "Registration Success! Logging in...";
                statusLabel.ForeColor = Color.FromArgb(120, 230, 120);

                var loginRes = await SultanApp.LoginAsync(username.Text, password.Text, hwid);
                if (loginRes.Success)
                {
                    LoggedUser = username.Text;
                    statusLabel.Text = "Login Success!";
                    statusLabel.ForeColor = Color.FromArgb(120, 230, 120);
                    await StartCheat();
                }
                else
                {
                    statusLabel.Text = "Login Failed";
                    statusLabel.ForeColor = Color.FromArgb(255, 100, 100);
                    MessageBox.Show(string.IsNullOrEmpty(loginRes.Message) ? "Login failed. Please try again." : loginRes.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            else
            {
                statusLabel.Text = "Registration Failed";
                statusLabel.ForeColor = Color.FromArgb(255, 100, 100);
                MessageBox.Show(string.IsNullOrEmpty(regRes.Message) ? "Registration failed. Please try again." : regRes.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task StartCheat()
        {
            try
            {
                var esp = new ESP();
                await esp.Start();

                // ===== Start Background Threads =====
                StartBackgroundThreads();

                Main ML = new Main(mainHandle);
                ML.Show();
                this.Hide();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error starting cheat: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void StartBackgroundThreads()
        {
            // Data worker thread
            new Thread(Data.Work)
            {
                IsBackground = true,
                Priority = ThreadPriority.Normal,
                Name = "DataWorker"
            }.Start();

            if (Config.SilentAim)
            {
                new Thread(() => {
                    Thread.Sleep(100);
                    SilentAim2.Start();
                    while (Config.SilentAim)
                        Thread.Sleep(1000);
                })
                {
                    IsBackground = true,
                    Priority = ThreadPriority.Highest,
                    Name = "SilentAimMonitor"
                }.Start();
            }

            // AimRage
            if (Config.enableAimBotV1)
            {
                new Thread(() => {
                    Thread.Sleep(100);
                    AimRage.Start();
                    while (Config.enableAimBotV1)
                        Thread.Sleep(1000);
                })
                {
                    IsBackground = true,
                    Priority = ThreadPriority.BelowNormal,
                    Name = "AimRageMonitor"
                }.Start();
            }

            // Close enemy
            if (Config.CloseEnemy)
            {
                new Thread(() => {
                    Thread.Sleep(100);
                    CloseEnemy.Work();
                    while (Config.CloseEnemy)
                        Thread.Sleep(1000);
                })
                {
                    IsBackground = true,
                    Priority = ThreadPriority.Normal,
                    Name = "CloseEnemyMonitor"
                }.Start();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            using (GraphicsPath path = RoundedRect(new Rectangle(0, 0, this.Width - 1, this.Height - 1), 10))
            using (Pen outline = new Pen(border, 1.5f))
                g.DrawPath(outline, path);

            using (Pen accentLine = new Pen(accent, 2))
                g.DrawLine(accentLine, 30, 2, this.Width - 30, 2);
        }

        private async void Form1_Load(object sender, EventArgs e)
        {
            try
            {
                var processes = Process.GetProcessesByName("HD-Player");

                if (processes.Length != 1)
                {
                    MessageBox.Show("Open emulator.");
                    return;
                }
                var process = processes[0];
                string mainModulePath = Path.GetDirectoryName(process.MainModule?.FileName);

                if (string.IsNullOrEmpty(mainModulePath))
                {
                    MessageBox.Show("Reinstall emulator.");
                    return;
                }
                var adbPath = Path.Combine(mainModulePath, "HD-Adb.exe");
                if (!File.Exists(adbPath))
                {
                    MessageBox.Show("Adb not Found. Reinstall emulator.");
                    return;
                }
                var adb = new Adb(adbPath);
                await adb.Kill();
                if (!await adb.Start())
                {
                    MessageBox.Show("Adb Error");
                    Environment.Exit(0);
                    return;
                }

                var moduleAddr = await adb.FindModule("com.dts.freefiremax", "libil2cpp.so");
                if (moduleAddr == 0)
                {
                    MessageBox.Show("Go to Lobby then Logout then try to apply.");
                    Environment.Exit(0);
                    return;
                }
                Offsets.Il2Cpp = moduleAddr;

                var unityAddr = await adb.FindModule("com.dts.freefiremax", "libunity.so");
                Core.LibUnity = unityAddr;

                Core.Handle = FindRenderWindow(mainHandle);

                var controls = this.Controls.Find("statuslbl", true);
                if (controls.Length > 0 && controls[0] is Label lbl)
                {
                    lbl.Text = "Ready to Login";
                    lbl.ForeColor = Color.FromArgb(120, 230, 120);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error initializing: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        static IntPtr FindRenderWindow(IntPtr parent)
        {
            IntPtr renderWindow = IntPtr.Zero;
            WinAPI.EnumChildWindows(parent, (hWnd, lParam) =>
            {
                StringBuilder sb = new StringBuilder(256);
                WinAPI.GetWindowText(hWnd, sb, sb.Capacity);
                string windowName = sb.ToString();
                if (!string.IsNullOrEmpty(windowName))
                {
                    if (windowName != "HD-Player")
                        renderWindow = hWnd;
                }
                return true;
            }, IntPtr.Zero);
            return renderWindow;
        }

        // ---- Stubs ----
        private void guna2Button1_Click(object sender, EventArgs e) { }
        private void guna2Panel1_Paint(object sender, PaintEventArgs e) { }
        private void usernametxt_TextChanged(object sender, EventArgs e) { }
        private void passwordtxt_TextChanged(object sender, EventArgs e) { }
        private async void guna2Button7_Click(object sender, EventArgs e) { }
        private async void guna2Button6_Click(object sender, EventArgs e) { }
        private void label12_Click(object sender, EventArgs e) { }
        private void statuslbl_Click(object sender, EventArgs e) { }
        private void passwordTextBox_TextChanged(object sender, EventArgs e) { }
        private void guna2Panel3_Paint(object sender, PaintEventArgs e) { }
    }
}