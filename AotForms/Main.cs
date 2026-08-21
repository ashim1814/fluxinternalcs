using Client;
using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;
using System.IO;

namespace AotForms
{
    public partial class Main : Form
    {
        // ===== Hotkey constants =====
        private const int WM_HOTKEY = 0x0312;
        private const int HOTKEY_ID_BASE = 100;

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        // ===== ORIGINAL FIELDS =====
        IntPtr mainHandle;
        bool keybind1 = false;
        private bool dragging;
        private Point dragStart;

        // UI state arrays
        private bool[] miscChecked = new bool[6];
        private bool[] aimChecked = new bool[4];
        private bool[] visualChecked = new bool[11];
        private readonly Keys[] assignedKeys = new Keys[9];
        private int listeningBind = -1;
        private int selectedTab = 0;
        private int keybindScrollOffset;

        // Silent Aim Mode Dropdown
        private bool showModeDropdown = false;
        private int selectedModeIndex = 0; // 0=Mode1, 1=Mode2, 2=Mode4
        private readonly string[] modeOptions = { "Mode 1", "Mode 2", "Mode 4" };

        // Status Overlay
        private StatusOverlayForm statusOverlay;

        // Game Timer Overlay
        private GameTimerOverlay gameTimerOverlay;
        private System.Windows.Forms.Timer gameMonitorTimer;
        private Stopwatch matchStopwatch = new Stopwatch();
        private bool isGameTimerRunning = false;
        private bool wasInCsRank = false;

        // UID Whitelist
        private string currentUid = "";
        private bool isWhitelisted = false;
        private System.Windows.Forms.Timer whitelistTimer;

        // UI Colors
        private readonly Color background = Color.FromArgb(15, 15, 15);
        private readonly Color panelLine = Color.FromArgb(40, 40, 40);
        private readonly Color border = Color.FromArgb(57, 57, 57);
        private readonly Color textColor = Color.FromArgb(205, 205, 205);
        private readonly Color mutedText = Color.FromArgb(150, 150, 150);
        private readonly Color accent = Color.FromArgb(210, 76, 190);

        // Constants
        private const int DesignWidth = 340;
        private const int DesignHeight = 260;
        private const int HeaderHeight = 26;
        private const int ContentOffsetX = -60;
        private const float WindowScale = 1.6f;
        private const float UiFontSize = 7.0f;
        private const float FunctionFontSize = 7.0f;
        private const int CheckboxSize = 10;
        private const int CheckboxRadius = 3;
        private const float CheckboxBorderThickness = 0.8f;
        private const string UiFontName = "Segoe UI";
        private const string FunctionFontName = "Segoe UI";

        // Tabs and Options
        private readonly string[] tabs = { "Aim", "Visuals", "Misc", "Keybind", "Settings" };
        private readonly string[] aimOptions = { "Silent Aim", "Enemy Pull", "Aimbot Rage", "Ignore Knocked" };
        private readonly string[] visualOptions = {
            "Esp Line",
            "Esp Box",
            "Esp Corner Box",
            "Esp Distance",
            "Esp Name",
            "Esp Health",
            "Esp Fill",
            "Esp Streak",
            "Esp Level",
            "Esp Auto Refresh",
            "Game Timer"
        };
        private readonly string[] miscOptions = { "Spawn Break", "Speed Boost", "Dive Kill", "Flip Enemy", "Climb Up", "Teleport Mark" };
        private readonly string[] keybindFunctions = { "Silent Aim", "Enemy Pull", "Spawn Break", "Speed Boost", "Dive Kill", "Flip Enemy", "Climb Up", "Teleport Mark", "Hide Menu" };

        // ===== CONSTRUCTOR =====
        public Main(IntPtr handle)
        {
            mainHandle = handle;
            InitializeComponent();
            this.DoubleBuffered = true;
            this.FormClosed += Main_FormClosed;
            this.Load += Main_Load;

            statusOverlay = new StatusOverlayForm();
            statusOverlay.Show();

            gameTimerOverlay = new GameTimerOverlay();
            gameTimerOverlay.Hide();

            gameMonitorTimer = new System.Windows.Forms.Timer();
            gameMonitorTimer.Interval = 250;
            gameMonitorTimer.Tick += GameMonitorTimer_Tick;

            whitelistTimer = new System.Windows.Forms.Timer();
            whitelistTimer.Interval = 30000;
            whitelistTimer.Tick += async (s, e) => await RefreshWhitelistStatus();
        }

        // ===== INITIALIZATION =====
        private void InitializeComponent()
        {
            this.Name = "FluxModMenu";
            this.Text = "FLUX CORP MOD MENU V1.0";
            this.Size = new Size(
                (int)(DesignWidth * WindowScale),
                (int)(DesignHeight * WindowScale));
            this.MinimumSize = this.Size;
            this.MaximumSize = this.Size;
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.BackColor = background;
            this.DoubleBuffered = true;
            this.KeyPreview = true;

            using (var path = RoundedRect(new Rectangle(0, 0, this.Width, this.Height), (int)(6 * WindowScale)))
                this.Region = new Region(path);

            this.MouseMove += FormMouseMove;
            this.MouseWheel += FormMouseWheel;
            this.MouseDown += FormMouseDown;
            this.MouseUp += FormMouseUp;
            this.MouseClick += FormMouseClick;
            this.KeyDown += FormKeyDown;
            this.LocationChanged += (s, e) => UpdateStatusOverlayPosition();

            // ALL FUNCTIONS OFF BY DEFAULT
            for (int i = 0; i < aimChecked.Length; i++) aimChecked[i] = false;
            for (int i = 0; i < visualChecked.Length; i++) visualChecked[i] = false;
            for (int i = 0; i < miscChecked.Length; i++) miscChecked[i] = false;

            SetStatus("Ready", Color.FromArgb(120, 230, 120));
        }

        // ===== WNDPROC FOR GLOBAL HOTKEYS =====
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                int hotkeyId = m.WParam.ToInt32() - HOTKEY_ID_BASE;
                if (hotkeyId >= 0 && hotkeyId < assignedKeys.Length)
                {
                    ToggleFunctionByIndex(hotkeyId);
                }
            }
            base.WndProc(ref m);
        }

        // ===== REGISTER / UNREGISTER HOTKEYS =====
        private void RegisterAllHotkeys()
        {
            UnregisterAllHotkeys();
            for (int i = 0; i < assignedKeys.Length; i++)
            {
                if (assignedKeys[i] != Keys.None)
                {
                    uint key = (uint)assignedKeys[i];
                    RegisterHotKey(this.Handle, HOTKEY_ID_BASE + i, 0, key);
                }
            }
        }

        private void UnregisterAllHotkeys()
        {
            for (int i = 0; i < assignedKeys.Length; i++)
                UnregisterHotKey(this.Handle, HOTKEY_ID_BASE + i);
        }

        // ===== CORRECT MAPPING FOR KEYBIND TO FUNCTION =====
        private void ToggleFunctionByIndex(int index)
        {
            if (index < 0 || index >= assignedKeys.Length) return;

            if (index == 0)
            {
                aimChecked[0] = !aimChecked[0];
                ApplyAimOption(0);
            }
            else if (index == 1)
            {
                aimChecked[1] = !aimChecked[1];
                ApplyAimOption(1);
            }
            else if (index == 7)
            {
                miscChecked[5] = !miscChecked[5];
                ApplyMiscOption(5);
            }
            else if (index == 8)
            {
                ToggleMenuVisibility();
            }
            else
            {
                int miscIndex = index - 2;
                if (miscIndex >= 0 && miscIndex < miscChecked.Length)
                {
                    miscChecked[miscIndex] = !miscChecked[miscIndex];
                    ApplyMiscOption(miscIndex);
                }
            }
            Invalidate();
        }

        // ===== DRAWING =====
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingMode = CompositingMode.SourceOver;
            g.CompositingQuality = CompositingQuality.GammaCorrected;
            g.Clear(background);
            g.ScaleTransform(WindowScale, WindowScale);

            using (var path = RoundedRect(new Rectangle(0, 0, DesignWidth - 1, DesignHeight - 1), 6))
            using (Pen outline = new Pen(border))
                g.DrawPath(outline, path);

            using (Pen separator = new Pen(panelLine))
                g.DrawLine(separator, 1, HeaderHeight, DesignWidth - 2, HeaderHeight);

            DrawHeader(g);

            GraphicsState contentState = g.Save();
            g.TranslateTransform(ContentOffsetX, 0);
            DrawTabs(g);
            DrawContent(g);
            g.Restore(contentState);

            // Draw dropdown popup if shown
            if (showModeDropdown && selectedTab == 0)
            {
                DrawDropdownPopup(g);
            }
        }

        private void DrawHeader(Graphics g)
        {
            DrawText(g, "FLUX CORP", new Point(10, 5), 7.5f, FontStyle.Bold, textColor);
            DrawText(g, "MOD MENU V1.0", new Point(85, 5), 7.5f, FontStyle.Bold, accent);

            using (Pen windowButtonPen = new Pen(Color.FromArgb(190, 190, 190), 1.2f))
            {
                // Minimize button
                g.DrawLine(windowButtonPen, DesignWidth - 26, 14, DesignWidth - 20, 14);
                // Close button (X) - moved left
                g.DrawLine(windowButtonPen, DesignWidth - 14, 10, DesignWidth - 8, 16);
                g.DrawLine(windowButtonPen, DesignWidth - 8, 10, DesignWidth - 14, 16);
            }
        }

        private void DrawTabs(Graphics g)
        {
            int[] x = { 75, 130, 210, 270, 340 };
            for (int i = 0; i < tabs.Length; i++)
            {
                Color color = i == selectedTab ? textColor : mutedText;
                DrawText(g, tabs[i], new Point(x[i], 33), UiFontSize, FontStyle.Bold, color);
            }

            using (Pen rowLine = new Pen(panelLine))
                g.DrawLine(rowLine, 1 - ContentOffsetX, 50, DesignWidth - 2 - ContentOffsetX, 50);

            int underlineWidth = selectedTab switch
            {
                0 => 16,
                1 => 28,
                2 => 20,
                3 => 34,
                _ => 34
            };
            using (Pen underline = new Pen(accent, 1.2f))
                g.DrawLine(underline, x[selectedTab], 46, x[selectedTab] + underlineWidth, 46);
        }

        private void DrawContent(Graphics g)
        {
            switch (selectedTab)
            {
                case 0: DrawAimContent(g); break;
                case 1: DrawVisualsContent(g); break;
                case 2: DrawMiscContent(g); break;
                case 3: DrawKeybindContent(g); break;
                case 4: DrawSettingsContent(g); break;
            }
        }

        private void DrawAimContent(Graphics g)
        {
            int y = 60;
            for (int i = 0; i < aimOptions.Length; i++)
            {
                if (i == 0) // Silent Aim - draw with dropdown
                {
                    DrawOptionRowWithDropdown(g, aimOptions[i], y, aimChecked[i]);
                }
                else
                {
                    DrawOptionRow(g, aimOptions[i], y, aimChecked[i]);
                }
                y += 16;
            }
        }

        private void DrawOptionRowWithDropdown(Graphics g, string label, int y, bool isChecked)
        {
            // Draw checkbox
            DrawCheckbox(g, new Rectangle(75, y, CheckboxSize, CheckboxSize), isChecked);
            DrawText(g, label, new Point(93, y - 1), FunctionFontSize, FontStyle.Regular, textColor, FunctionFontName);

            // Draw dropdown box next to it
            Rectangle dropdownRect = new Rectangle(190, y - 2, 70, 14);
            using (GraphicsPath shape = RoundedRect(dropdownRect, 3))
            using (Brush fill = new SolidBrush(Color.FromArgb(25, 25, 31)))
            using (Pen outline = new Pen(Color.FromArgb(75, 75, 85), 0.8f))
            {
                g.FillPath(fill, shape);
                g.DrawPath(outline, shape);
            }

            // Draw selected mode text
            string selectedText = modeOptions[selectedModeIndex];
            DrawText(g, selectedText, new Point(dropdownRect.X + 4, y), 6.2f,
                FontStyle.Regular, accent, FunctionFontName);

            // Draw dropdown arrow
            using (Pen arrowPen = new Pen(mutedText, 1.2f))
            {
                g.DrawLine(arrowPen, dropdownRect.Right - 12, dropdownRect.Y + 4, dropdownRect.Right - 6, dropdownRect.Y + 4);
                g.DrawLine(arrowPen, dropdownRect.Right - 10, dropdownRect.Y + 8, dropdownRect.Right - 8, dropdownRect.Y + 8);
                g.DrawLine(arrowPen, dropdownRect.Right - 12, dropdownRect.Y + 12, dropdownRect.Right - 6, dropdownRect.Y + 12);
            }
        }

        private void DrawVisualsContent(Graphics g)
        {
            int y = 60;
            for (int i = 0; i < visualOptions.Length; i++)
            {
                DrawOptionRow(g, visualOptions[i], y, visualChecked[i]);
                y += 16;
            }
        }

        private void DrawMiscContent(Graphics g)
        {
            int y = 60;
            for (int i = 0; i < miscOptions.Length; i++)
            {
                DrawOptionRow(g, miscOptions[i], y, miscChecked[i]);
                y += 16;
            }
        }

        private void DrawKeybindContent(Graphics g)
        {
            DrawText(g, listeningBind >= 0 ? "Press a key to assign, Esc to clear" : "Click a key field, then press a key",
                new Point(75, 58), 6.2f, FontStyle.Regular,
                listeningBind >= 0 ? accent : mutedText, FunctionFontName);

            const int listTop = 70;
            const int listHeight = 165;
            GraphicsState listState = g.Save();
            g.SetClip(new Rectangle(75, listTop, 220, listHeight));

            int y = 74 - keybindScrollOffset;
            for (int i = 0; i < keybindFunctions.Length; i++)
            {
                DrawKeybindRow(g, keybindFunctions[i], y, i);
                y += 19;
            }
            g.Restore(listState);

            int contentHeight = keybindFunctions.Length * 19;
            if (contentHeight > listHeight)
            {
                DrawKeybindScrollBar(g, listTop, listHeight);
            }
        }

        private void DrawKeybindScrollBar(Graphics g, int top, int height)
        {
            int contentHeight = keybindFunctions.Length * 19;
            int maxOffset = Math.Max(0, contentHeight - height);
            int trackX = 310;
            int thumbHeight = Math.Max(22, (int)(height * (height / (float)contentHeight)));
            int thumbY = top;
            if (maxOffset > 0)
                thumbY += (int)((height - thumbHeight) * (keybindScrollOffset / (float)maxOffset));

            using (Brush track = new SolidBrush(Color.FromArgb(28, 28, 35)))
            using (Brush thumb = new SolidBrush(Color.FromArgb(130, 72, 130)))
            {
                g.FillRectangle(track, trackX, top, 5, height);
                g.FillRectangle(thumb, trackX, thumbY, 5, thumbHeight);
            }
        }

        private void DrawKeybindRow(Graphics g, string functionName, int y, int index)
        {
            DrawText(g, functionName, new Point(80, y), 6.8f, FontStyle.Regular, textColor, FunctionFontName);

            Rectangle keyBox = new Rectangle(215, y - 2, 60, 14);
            using (GraphicsPath shape = RoundedRect(keyBox, 3))
            using (Brush fill = new SolidBrush(Color.FromArgb(25, 25, 31)))
            using (Pen outline = new Pen(listeningBind == index ? accent : Color.FromArgb(75, 75, 85), 0.8f))
            {
                g.FillPath(fill, shape);
                g.DrawPath(outline, shape);
            }

            string keyText = listeningBind == index ? "Press key" : assignedKeys[index] == Keys.None ? "None" : assignedKeys[index].ToString();
            DrawText(g, keyText, new Point(keyBox.X + 5, y), 6.2f,
                FontStyle.Regular, listeningBind == index ? accent : mutedText, FunctionFontName);
        }

        private void DrawSettingsContent(Graphics g)
        {
            DrawOptionRow(g, "Show/Hide Menu", 60, menuVisible);

            DrawButton(g, new Rectangle(75, 110, 90, 18), "Exit Menu");

            // UID Section - Title with Username on the right
            DrawText(g, "UID WHITELIST", new Point(75, 135), 6.0f, FontStyle.Bold, accent);

            // ===== USERNAME AND EXPIRY ON THE RIGHT =====
            DrawText(g, "User: " + Form1.LoggedUser, new Point(290, 205), 6.0f, FontStyle.Regular, textColor);
            DrawText(g, "Expiry: " + Form1.LoggedExpire, new Point(290, 218), 5.5f, FontStyle.Regular, textColor);

            string uidDisplay = string.IsNullOrEmpty(currentUid) ? "UID: Not Found" : "UID: " + currentUid;
            DrawText(g, uidDisplay, new Point(75, 150), 5.5f, FontStyle.Regular,
                string.IsNullOrEmpty(currentUid) ? mutedText : textColor);

            string statusText = isWhitelisted ? "✅ Whitelisted" : "❌ Not Whitelisted";
            Color statusColor = isWhitelisted ? Color.FromArgb(120, 230, 120) : Color.FromArgb(255, 100, 100);
            DrawText(g, "Status: " + statusText, new Point(75, 165), 5.5f, FontStyle.Bold, statusColor);

            DrawButton(g, new Rectangle(75, 185, 80, 18), "Show UID");
            DrawButton(g, new Rectangle(165, 185, 80, 18), "Copy UID");
            DrawButton(g, new Rectangle(75, 210, 100, 18), "Validate UID");
            DrawButton(g, new Rectangle(185, 210, 90, 18), "Hide / Show");
        }

        // ===== UI HELPERS =====
        private void DrawOptionRow(Graphics g, string label, int y, bool isChecked)
        {
            DrawCheckbox(g, new Rectangle(75, y, CheckboxSize, CheckboxSize), isChecked);
            DrawText(g, label, new Point(93, y - 1), FunctionFontSize, FontStyle.Regular, textColor, FunctionFontName);
        }

        private void DrawButton(Graphics g, Rectangle button, string label)
        {
            using (GraphicsPath shape = RoundedRect(button, 4))
            using (Brush fill = new SolidBrush(Color.FromArgb(28, 28, 35)))
            using (Pen outline = new Pen(Color.FromArgb(126, 70, 126), 0.8f))
            {
                g.FillPath(fill, shape);
                g.DrawPath(outline, shape);
            }
            DrawText(g, label, new Point(button.X + 6, button.Y + 3), 6.0f,
                FontStyle.Bold, Color.FromArgb(224, 185, 224), FunctionFontName);
        }

        private void DrawCheckbox(Graphics g, Rectangle box, bool isChecked)
        {
            using (GraphicsPath shape = RoundedRect(box, CheckboxRadius))
            {
                Color fillColor = isChecked ? accent : Color.FromArgb(18, 18, 18);
                Color outlineColor = isChecked ? Color.FromArgb(232, 120, 218) : Color.FromArgb(112, 112, 112);

                using (Brush fill = new SolidBrush(fillColor))
                using (Pen outline = new Pen(outlineColor, CheckboxBorderThickness))
                {
                    g.FillPath(fill, shape);
                    g.DrawPath(outline, shape);
                }

                if (isChecked)
                {
                    using (Pen tick = new Pen(Color.FromArgb(255, 237, 255), 0.9f)
                    {
                        StartCap = LineCap.Round,
                        EndCap = LineCap.Round,
                        LineJoin = LineJoin.Round
                    })
                    {
                        g.DrawLines(tick, new[]
                        {
                            new Point(box.X + 2, box.Y + 4),
                            new Point(box.X + 4, box.Y + 7),
                            new Point(box.X + 7, box.Y + 2)
                        });
                    }
                }
            }
        }

        private void DrawText(Graphics g, string value, Point location, float size,
            FontStyle style, Color color, string fontName = null)
        {
            using (Font font = new Font(fontName ?? UiFontName, size, style, GraphicsUnit.Point))
            using (Brush brush = new SolidBrush(color))
            {
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
                g.DrawString(value, font, brush, location.X, location.Y);
            }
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

        // ===== DROPDOWN POPUP =====
        private void DrawDropdownPopup(Graphics g)
        {
            int startY = 60 + 16; // Below Silent Aim row
            int dropdownWidth = 70;
            int dropdownX = 190;
            int optionHeight = 14;

            // Draw dropdown background
            Rectangle dropdownRect = new Rectangle(dropdownX, startY - 2, dropdownWidth, modeOptions.Length * optionHeight + 2);
            using (GraphicsPath shape = RoundedRect(dropdownRect, 3))
            using (Brush fill = new SolidBrush(Color.FromArgb(30, 30, 38)))
            using (Pen outline = new Pen(Color.FromArgb(75, 75, 85), 0.8f))
            {
                g.FillPath(fill, shape);
                g.DrawPath(outline, shape);
            }

            // Draw each option
            for (int i = 0; i < modeOptions.Length; i++)
            {
                int y = startY + (i * optionHeight);
                Color color = (i == selectedModeIndex) ? accent : textColor;

                // Draw highlight for selected
                if (i == selectedModeIndex)
                {
                    using (Brush highlightBrush = new SolidBrush(Color.FromArgb(50, 210, 76, 190)))
                    {
                        g.FillRectangle(highlightBrush, dropdownX + 2, y - 1, dropdownWidth - 4, optionHeight - 2);
                    }
                }

                DrawText(g, modeOptions[i], new Point(dropdownX + 4, y), 6.2f,
                    FontStyle.Regular, color, FunctionFontName);
            }
        }

        // ===== MOUSE AND KEYBOARD =====
        private void FormMouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;

            int x = (int)(e.X / WindowScale);
            int y = (int)(e.Y / WindowScale);
            int contentX = x - ContentOffsetX;

            if (y > HeaderHeight || x >= DesignWidth - 30) return;
            dragging = true;
            dragStart = e.Location;
        }

        private void FormMouseMove(object sender, MouseEventArgs e)
        {
            if (!dragging) return;
            Point screenPoint = PointToScreen(e.Location);
            Location = new Point(screenPoint.X - dragStart.X, screenPoint.Y - dragStart.Y);
        }

        private void FormMouseUp(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
                dragging = false;
        }

        private void FormMouseWheel(object sender, MouseEventArgs e)
        {
            if (selectedTab != 3) return;
            int maxOffset = Math.Max(0, (keybindFunctions.Length * 19) - 165);
            keybindScrollOffset = Math.Clamp(keybindScrollOffset - (e.Delta / 120 * 19), 0, maxOffset);
            Invalidate();
        }

        private void FormMouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;

            int x = (int)(e.X / WindowScale);
            int y = (int)(e.Y / WindowScale);
            int contentX = x - ContentOffsetX;

            // Minimize / Close
            if (y <= HeaderHeight && x >= DesignWidth - 30 && x < DesignWidth - 16)
            {
                WindowState = FormWindowState.Minimized;
                return;
            }
            if (x >= DesignWidth - 16 && y <= HeaderHeight)
            {
                Close();
                return;
            }

            // Tabs
            if (y >= 33 && y <= 50)
            {
                int[] starts = { 72, 127, 207, 267, 337 };
                int[] ends = { 90, 155, 235, 295, 365 };
                for (int i = 0; i < tabs.Length; i++)
                {
                    if (contentX >= starts[i] && contentX <= ends[i])
                    {
                        selectedTab = i;
                        // Close dropdown when switching tabs
                        showModeDropdown = false;
                        Invalidate();
                        return;
                    }
                }
            }

            HandleContentClick(contentX, y);
        }

        private void HandleContentClick(int x, int y)
        {
            switch (selectedTab)
            {
                case 0: HandleAimClick(x, y); break;
                case 1: HandleVisualsClick(x, y); break;
                case 2: HandleMiscClick(x, y); break;
                case 3: HandleKeybindClick(x, y); break;
                case 4: HandleSettingsClick(x, y); break;
            }
        }

        private void HandleAimClick(int x, int y)
        {
            int currentY = 60;

            for (int i = 0; i < aimOptions.Length; i++)
            {
                if (i == 0) // Silent Aim
                {
                    // Check if clicking on checkbox (left side - x: 75-85)
                    if (x >= 75 && x <= 85 && y >= currentY - 2 && y <= currentY + CheckboxSize + 2)
                    {
                        aimChecked[i] = !aimChecked[i];
                        ApplyAimOption(i);
                        Invalidate();
                        return;
                    }

                    // Check if clicking on dropdown (right side - x: 190-260, y: currentY-2 to currentY+14)
                    if (x >= 190 && x <= 260 && y >= currentY - 2 && y <= currentY + 14)
                    {
                        showModeDropdown = !showModeDropdown;
                        Invalidate();
                        return;
                    }

                    // Check if clicking on label (middle - x: 93-190)
                    if (x >= 93 && x < 190 && y >= currentY - 2 && y <= currentY + CheckboxSize + 2)
                    {
                        aimChecked[i] = !aimChecked[i];
                        ApplyAimOption(i);
                        Invalidate();
                        return;
                    }
                }
                else
                {
                    if (IsOptionHit(x, y, currentY))
                    {
                        aimChecked[i] = !aimChecked[i];
                        ApplyAimOption(i);
                        Invalidate();
                        return;
                    }
                }

                currentY += 16;
            }

            // Handle dropdown selection if dropdown is shown
            if (showModeDropdown)
            {
                HandleDropdownClick(x, y);
            }
        }

        private void HandleDropdownClick(int x, int y)
        {
            int startY = 60 + 16; // Below Silent Aim row
            int dropdownWidth = 70;
            int dropdownX = 190;
            int optionHeight = 14;

            // Check if clicking outside dropdown
            if (x < dropdownX || x > dropdownX + dropdownWidth || y < startY - 2 || y > startY + (modeOptions.Length * optionHeight))
            {
                showModeDropdown = false;
                Invalidate();
                return;
            }

            // Calculate which option was clicked based on Y position
            for (int i = 0; i < modeOptions.Length; i++)
            {
                int optionTop = startY + (i * optionHeight);
                int optionBottom = optionTop + optionHeight;

                if (y >= optionTop && y <= optionBottom)
                {
                    selectedModeIndex = i;
                    showModeDropdown = false;

                    // Update Config
                    Config.SilentAimMode1 = (i == 0);
                    Config.SilentAimMode2 = (i == 1);
                    Config.SilentAimMode4 = (i == 2);

                    // If Silent Aim is enabled, restart it to apply new mode
                    if (Config.SilentAim)
                    {
                        SilentAim2.Stop();
                        SilentAim2.Start();
                    }

                    SetStatus("Silent Aim Mode: " + modeOptions[i], Color.FromArgb(120, 230, 120));
                    Invalidate();
                    return;
                }
            }
        }

        private void HandleVisualsClick(int x, int y)
        {
            int currentY = 60;
            for (int i = 0; i < visualOptions.Length; i++)
            {
                if (IsOptionHit(x, y, currentY))
                {
                    visualChecked[i] = !visualChecked[i];
                    ApplyVisualOption(i);
                    Invalidate();
                    return;
                }
                currentY += 16;
            }
        }

        private void HandleMiscClick(int x, int y)
        {
            int currentY = 60;
            for (int i = 0; i < miscOptions.Length; i++)
            {
                if (IsOptionHit(x, y, currentY))
                {
                    miscChecked[i] = !miscChecked[i];
                    ApplyMiscOption(i);
                    Invalidate();
                    return;
                }
                currentY += 16;
            }
        }

        private void HandleKeybindClick(int x, int y)
        {
            int currentY = 74 - keybindScrollOffset;
            for (int i = 0; i < keybindFunctions.Length; i++)
            {
                if (x >= 75 && x <= 295 && y >= currentY - 3 && y <= currentY + 16)
                {
                    listeningBind = i;
                    Invalidate();
                    return;
                }
                currentY += 19;
            }
        }

        private void HandleSettingsClick(int x, int y)
        {
            if (IsOptionHit(x, y, 60))
            {
                ToggleMenuVisibility();
                return;
            }

            if (x >= 80 && x <= 170 && y >= 110 && y <= 128)
            {
                StopAllThreads();
                Close();
                return;
            }

            if (x >= 80 && x <= 160 && y >= 185 && y <= 203)
            {
                ShowUid();
                return;
            }

            if (x >= 170 && x <= 250 && y >= 185 && y <= 203)
            {
                CopyUid();
                return;
            }

            if (x >= 80 && x <= 180 && y >= 210 && y <= 228)
            {
                ValidateUid();
                return;
            }

            if (x >= 190 && x <= 290 && y >= 210 && y <= 228)
            {
                ToggleMenuVisibility();
                return;
            }
        }

        private bool IsOptionHit(int x, int y, int optionY)
        {
            return x >= 75 && x <= 250 && y >= optionY - 2 && y <= optionY + CheckboxSize + 2;
        }

        // ===== STOP ALL THREADS =====
        private void StopAllThreads()
        {
            // Stop Silent Aim
            if (Config.SilentAim)
            {
                SilentAim2.Stop();
                Config.SilentAim = false;
                aimChecked[0] = false;
            }

            // Stop AimRage
            if (Config.AimBotRage)
            {
                AimRage.Stop();
                Config.AimBotRage = false;
                aimChecked[2] = false;
            }

            // Stop Enemy Pull
            if (Config.teliv2)
            {
                AotForms.teliv2.Stop();
                Config.teliv2 = false;
                aimChecked[1] = false;
            }

            // Stop Spawn Break
            if (Config.teliportwall)
            {
                Client.Teleportwall.Stop();
                Config.teliportwall = false;
                miscChecked[0] = false;
            }

            // Stop Speed Boost
            if (Config.speedint)
            {
                SpeedHack.Stop();
                Config.speedint = false;
                miscChecked[1] = false;
            }

            // Stop Dive Kill
            if (Config.undergroundkill)
            {
                Client.undergroundkill.Stop();
                Config.undergroundkill = false;
                miscChecked[2] = false;
            }

            // Stop Flip Enemy
            if (Config.FlipEnemyUpsideDown)
            {
                AotForms.FlipEnemy.Stop();
                Config.FlipEnemyUpsideDown = false;
                miscChecked[3] = false;
            }

            // Stop Climb Up
            if (Config.ClimbUpEnabled)
            {
                CLIMBUP.Stop();
                Config.ClimbUpEnabled = false;
                miscChecked[4] = false;
            }

            // Stop Teleport Mark
            if (Config.TeleportMarkEnabled)
            {
                TeleportMark.Stop();
                Config.TeleportMarkEnabled = false;
                miscChecked[5] = false;
            }

            // Stop Auto Refresh
            StopAutoRefresh();

            // Stop Game Timer
            StopGameTimer();

            // Invalidate to update UI
            Invalidate();

            // Any other threads will stop when the form closes
        }

        // ===== SILENT AIM MODE APPLICATION =====
        private void ApplyCurrentMode()
        {
            switch (selectedModeIndex)
            {
                case 0:
                    Config.SilentAimMode1 = true;
                    Config.SilentAimMode2 = false;
                    Config.SilentAimMode4 = false;
                    break;
                case 1:
                    Config.SilentAimMode1 = false;
                    Config.SilentAimMode2 = true;
                    Config.SilentAimMode4 = false;
                    break;
                case 2:
                    Config.SilentAimMode1 = false;
                    Config.SilentAimMode2 = false;
                    Config.SilentAimMode4 = true;
                    break;
            }
        }

        // ===== GAME TIMER =====
        private void StartGameTimer()
        {
            if (isGameTimerRunning) return;
            isGameTimerRunning = true;
            gameMonitorTimer.Start();
            SetStatus("Game Timer enabled", Color.FromArgb(120, 230, 120));
        }

        private void StopGameTimer()
        {
            if (!isGameTimerRunning) return;
            isGameTimerRunning = false;
            gameMonitorTimer.Stop();
            matchStopwatch.Reset();
            wasInCsRank = false;
            gameTimerOverlay.Hide();
            SetStatus("Game Timer disabled", Color.FromArgb(255, 150, 150));
        }

        private void GameMonitorTimer_Tick(object sender, EventArgs e)
        {
            if (!isGameTimerRunning) return;

            if (Core.CurrentGame == 0)
            {
                if (wasInCsRank)
                {
                    wasInCsRank = false;
                    matchStopwatch.Reset();
                    gameTimerOverlay.Hide();
                }
                return;
            }

            try
            {
                uint mode = 0;
                if (!InternalMemory.Read<uint>(Core.CurrentGame + Offsets.CurrentMode, out mode))
                {
                    if (wasInCsRank)
                    {
                        wasInCsRank = false;
                        matchStopwatch.Reset();
                        gameTimerOverlay.Hide();
                    }
                    return;
                }

                bool isCsRank = (mode == Offsets.RankingType_CS);

                if (isCsRank)
                {
                    bool started = false;
                    if (!InternalMemory.Read<bool>(Core.CurrentGame + Offsets.StartedFlag, out started))
                        started = false;

                    if (started)
                    {
                        if (!wasInCsRank)
                        {
                            wasInCsRank = true;
                            matchStopwatch.Restart();
                            gameTimerOverlay.Show();
                        }

                        TimeSpan elapsed = matchStopwatch.Elapsed;
                        if (elapsed.TotalSeconds > 180)
                        {
                            elapsed = TimeSpan.FromSeconds(180);
                            matchStopwatch.Stop();
                        }
                        string timeText = string.Format("{0:mm\\:ss}", elapsed);
                        gameTimerOverlay.UpdateTime(timeText);
                    }
                    else
                    {
                        if (!wasInCsRank)
                        {
                            wasInCsRank = true;
                            matchStopwatch.Reset();
                            gameTimerOverlay.UpdateTime("00:00");
                            gameTimerOverlay.Show();
                        }
                    }
                }
                else
                {
                    if (wasInCsRank)
                    {
                        wasInCsRank = false;
                        matchStopwatch.Reset();
                        gameTimerOverlay.Hide();
                    }
                }
            }
            catch
            {
                if (wasInCsRank)
                {
                    wasInCsRank = false;
                    matchStopwatch.Reset();
                    gameTimerOverlay.Hide();
                }
            }
        }

        // ===== UID WHITELIST METHODS =====
        private void ShowUid()
        {
            try
            {
                if (Core.LocalPlayer == 0)
                {
                    SetStatus("Not in a match. Join a game to get UID.", Color.FromArgb(255, 200, 100));
                    currentUid = "";
                    Invalidate();
                    return;
                }

                string uid = GetPlayerUid();

                if (!string.IsNullOrEmpty(uid) && uid.Length > 5 && long.TryParse(uid, out _))
                {
                    currentUid = uid;
                    Config.UserUID = uid;
                    SetStatus("UID found: " + currentUid, Color.FromArgb(120, 230, 120));
                    _ = ValidateUidAsync();
                }
                else
                {
                    currentUid = "";
                    Config.UserUID = "";
                    SetStatus("UID not found. Make sure you're in a match.", Color.FromArgb(255, 100, 100));
                }
                Invalidate();
            }
            catch (Exception ex)
            {
                SetStatus("Error reading UID: " + ex.Message, Color.FromArgb(255, 100, 100));
            }
        }

        private string GetPlayerUid()
        {
            try
            {
                if (Core.LocalPlayer == 0)
                    return string.Empty;

                if (InternalMemory.Read<uint>(Core.LocalPlayer + Offsets.ProfileInfo, out uint profilePtr) && profilePtr != 0)
                {
                    if (InternalMemory.Read<ulong>(profilePtr + Offsets.Profile_UID, out ulong uidValue) && uidValue != 0)
                        return uidValue.ToString();

                    if (InternalMemory.Read<uint>(profilePtr + Offsets.Profile_UID, out uint uidValue32) && uidValue32 != 0)
                        return uidValue32.ToString();

                    if (InternalMemory.Read<long>(profilePtr + Offsets.Profile_UID, out long uidValue64) && uidValue64 != 0)
                        return uidValue64.ToString();
                }
                return string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private void CopyUid()
        {
            if (string.IsNullOrEmpty(currentUid))
            {
                SetStatus("No UID to copy. Click 'Show UID' first.", Color.FromArgb(255, 200, 100));
                return;
            }

            if (!long.TryParse(currentUid, out _))
            {
                SetStatus("Invalid UID. Click 'Show UID' first.", Color.FromArgb(255, 200, 100));
                return;
            }

            try
            {
                Clipboard.Clear();
                Thread.Sleep(10);
                Clipboard.SetText(currentUid);
                Thread.Sleep(50);

                string verify = Clipboard.GetText();
                if (verify == currentUid)
                {
                    SetStatus("UID copied to clipboard: " + currentUid, Color.FromArgb(120, 230, 120));
                }
                else
                {
                    Clipboard.SetDataObject(currentUid, true);
                    Thread.Sleep(50);
                    verify = Clipboard.GetText();
                    if (verify == currentUid)
                    {
                        SetStatus("UID copied to clipboard: " + currentUid, Color.FromArgb(120, 230, 120));
                    }
                    else
                    {
                        SetStatus("UID: " + currentUid + " (copy manually)", Color.FromArgb(255, 200, 100));
                    }
                }
            }
            catch
            {
                SetStatus("UID: " + currentUid + " (copy manually)", Color.FromArgb(255, 200, 100));
            }
        }

        private async void ValidateUid()
        {
            await ValidateUidAsync();
        }

        private async Task ValidateUidAsync()
        {
            if (string.IsNullOrEmpty(currentUid))
            {
                ShowUid();
                if (string.IsNullOrEmpty(currentUid))
                {
                    SetStatus("No UID to validate. Click 'Show UID' first.", Color.FromArgb(255, 200, 100));
                    return;
                }
            }

            SetStatus("Validating UID...", Color.FromArgb(255, 200, 100));

            try
            {
                isWhitelisted = await WhitelistHelper.CheckWhitelist(currentUid);

                if (isWhitelisted)
                {
                    SetStatus("✅ UID is whitelisted!", Color.FromArgb(120, 230, 120));
                }
                else
                {
                    SetStatus("❌ UID is NOT whitelisted.", Color.FromArgb(255, 100, 100));
                }

                Config.IsWhitelisted = isWhitelisted;
                Config.UserUID = currentUid;

                Invalidate();
            }
            catch (Exception ex)
            {
                SetStatus("Validation error: " + ex.Message, Color.FromArgb(255, 100, 100));
            }
        }

        private async Task RefreshWhitelistStatus()
        {
            if (string.IsNullOrEmpty(currentUid))
                return;

            try
            {
                bool previousStatus = isWhitelisted;
                isWhitelisted = await WhitelistHelper.CheckWhitelist(currentUid);

                if (isWhitelisted != previousStatus)
                {
                    Config.IsWhitelisted = isWhitelisted;
                    Invalidate();

                    if (isWhitelisted)
                        SetStatus("✅ Whitelist status updated: Whitelisted", Color.FromArgb(120, 230, 120));
                    else
                        SetStatus("❌ Whitelist status updated: Not Whitelisted", Color.FromArgb(255, 100, 100));
                }
            }
            catch { }
        }

        // ===== OPTION APPLICATION METHODS =====
        private void ApplyAimOption(int index)
        {
            switch (index)
            {
                case 0: // Silent Aim
                    if (aimChecked[0])
                    {
                        Config.SilentAim = true;
                        ApplyCurrentMode();
                        SilentAim2.Start();
                    }
                    else
                    {
                        Config.SilentAim = false;
                        SilentAim2.Stop();
                    }
                    SetStatus("Silent Aim: " + (aimChecked[0] ? "ON" : "OFF"),
                        aimChecked[0] ? Color.FromArgb(120, 230, 120) : Color.FromArgb(255, 150, 150));
                    break;
                case 1:
                    if (aimChecked[1]) { Config.teliv2 = true; AotForms.teliv2.Work(); }
                    else { Config.teliv2 = false; AotForms.teliv2.Stop(); }
                    SetStatus("Enemy Pull: " + (aimChecked[1] ? "ON" : "OFF"),
                        aimChecked[1] ? Color.FromArgb(120, 230, 120) : Color.FromArgb(255, 150, 150));
                    break;
                case 2:
                    if (aimChecked[2]) { Config.AimBotRage = true; AimRage.Start(); }
                    else { Config.AimBotRage = false; AimRage.Stop(); }
                    SetStatus("Aimbot Rage: " + (aimChecked[2] ? "ON" : "OFF"),
                        aimChecked[2] ? Color.FromArgb(120, 230, 120) : Color.FromArgb(255, 150, 150));
                    break;
                case 3:
                    Config.IgnoreKnocked = aimChecked[3];
                    SetStatus("Ignore Knocked: " + (aimChecked[3] ? "ON" : "OFF"),
                        aimChecked[3] ? Color.FromArgb(120, 230, 120) : Color.FromArgb(255, 150, 150));
                    break;
            }
        }

        private void ApplyVisualOption(int index)
        {
            if (index < 9)
            {
                switch (index)
                {
                    case 0: Config.ESPLine = visualChecked[0]; break;
                    case 1: Config.ESPBox = visualChecked[1]; break;
                    case 2: Config.ESPBox2 = visualChecked[2]; break;
                    case 3: Config.ESPDistance = visualChecked[3]; break;
                    case 4: Config.ESPName = visualChecked[4]; break;
                    case 5: Config.ESPHealth = visualChecked[5]; break;
                    case 6: Config.ESPFillBox = visualChecked[6]; break;
                    case 7: Config.ESPWinStreak = visualChecked[7]; break;
                    case 8: Config.ESPLevel = visualChecked[8]; break;
                }
                SetStatus(visualOptions[index] + ": " + (visualChecked[index] ? "ON" : "OFF"),
                    visualChecked[index] ? Color.FromArgb(120, 230, 120) : Color.FromArgb(255, 150, 150));
            }
            else if (index == 9)
            {
                if (visualChecked[9]) StartAutoRefresh();
                else StopAutoRefresh();
                SetStatus("ESP Auto Refresh: " + (visualChecked[9] ? "ON" : "OFF"),
                    visualChecked[9] ? Color.FromArgb(120, 230, 120) : Color.FromArgb(255, 150, 150));
            }
            else if (index == 10)
            {
                if (visualChecked[10]) StartGameTimer();
                else StopGameTimer();
                Config.GameTimerEnabled = visualChecked[10];
            }
        }

        private void ApplyMiscOption(int index)
        {
            switch (index)
            {
                case 0:
                    if (miscChecked[0]) { Config.teliportwall = true; Client.Teleportwall.Work(); }
                    else { Config.teliportwall = false; Client.Teleportwall.Stop(); }
                    SetStatus("Spawn Break: " + (miscChecked[0] ? "ON" : "OFF"),
                        miscChecked[0] ? Color.FromArgb(120, 230, 120) : Color.FromArgb(255, 150, 150));
                    break;
                case 1:
                    if (miscChecked[1]) { Config.speedint = true; SpeedHack.Start(); }
                    else { Config.speedint = false; SpeedHack.Stop(); }
                    SetStatus("Speed Boost: " + (miscChecked[1] ? "ON" : "OFF"),
                        miscChecked[1] ? Color.FromArgb(120, 230, 120) : Color.FromArgb(255, 150, 150));
                    break;
                case 2:
                    if (miscChecked[2]) { Config.undergroundkill = true; Client.undergroundkill.Work(); }
                    else { Config.undergroundkill = false; Client.undergroundkill.Stop(); }
                    SetStatus("Dive Kill: " + (miscChecked[2] ? "ON" : "OFF"),
                        miscChecked[2] ? Color.FromArgb(120, 230, 120) : Color.FromArgb(255, 150, 150));
                    break;
                case 3:
                    if (miscChecked[3]) { Config.FlipEnemyUpsideDown = true; AotForms.FlipEnemy.Start(); }
                    else { Config.FlipEnemyUpsideDown = false; AotForms.FlipEnemy.Stop(); }
                    SetStatus("Flip Enemy: " + (miscChecked[3] ? "ON" : "OFF"),
                        miscChecked[3] ? Color.FromArgb(120, 230, 120) : Color.FromArgb(255, 150, 150));
                    break;
                case 4:
                    if (miscChecked[4]) { Config.ClimbUpEnabled = true; CLIMBUP.Start(); }
                    else { Config.ClimbUpEnabled = false; CLIMBUP.Stop(); }
                    SetStatus("Climb Up: " + (miscChecked[4] ? "ON" : "OFF"),
                        miscChecked[4] ? Color.FromArgb(120, 230, 120) : Color.FromArgb(255, 150, 150));
                    break;
                case 5:
                    if (miscChecked[5])
                    {
                        Config.TeleportMarkEnabled = true;
                        TeleportMark.Work();
                    }
                    else
                    {
                        Config.TeleportMarkEnabled = false;
                        TeleportMark.Stop();
                    }
                    SetStatus("Teleport Mark: " + (miscChecked[5] ? "ON" : "OFF"),
                        miscChecked[5] ? Color.FromArgb(120, 230, 120) : Color.FromArgb(255, 150, 150));
                    break;
            }
        }

        // ===== AUTO REFRESH =====
        private bool isAutoRefreshRunning = false;
        private CancellationTokenSource cancellationTokenSourceAutoRefresh;

        private void StartAutoRefresh()
        {
            if (isAutoRefreshRunning) return;

            try
            {
                cancellationTokenSourceAutoRefresh = new CancellationTokenSource();
                CancellationToken token = cancellationTokenSourceAutoRefresh.Token;
                isAutoRefreshRunning = true;

                Task.Run(() =>
                {
                    while (!token.IsCancellationRequested && isAutoRefreshRunning)
                    {
                        try
                        {
                            Core.Entities = new();
                            InternalMemory.Cache = new();
                        }
                        catch { }
                        try { Thread.Sleep(4000); }
                        catch { break; }
                    }
                }, token);

                SetStatus("Auto Refresh Started", Color.FromArgb(120, 230, 120));
            }
            catch (Exception ex)
            {
                isAutoRefreshRunning = false;
                SetStatus("Auto Refresh Error: " + ex.Message, Color.FromArgb(255, 100, 100));
            }
        }

        private void StopAutoRefresh()
        {
            isAutoRefreshRunning = false;
            if (cancellationTokenSourceAutoRefresh != null)
            {
                try { cancellationTokenSourceAutoRefresh.Cancel(); cancellationTokenSourceAutoRefresh.Dispose(); }
                catch { }
                cancellationTokenSourceAutoRefresh = null;
            }
            SetStatus("Auto Refresh Stopped", Color.FromArgb(255, 150, 150));
        }

        // ===== TOGGLE MENU VISIBILITY =====
        private bool menuVisible = true;

        private void ToggleMenuVisibility()
        {
            menuVisible = !menuVisible;
            if (menuVisible)
            {
                Show();
                WindowState = FormWindowState.Normal;
                BringToFront();
                Activate();
                SetStatus("Menu Shown", Color.FromArgb(120, 230, 120));
            }
            else
            {
                Hide();
                SetStatus("Menu Hidden", Color.FromArgb(255, 200, 100));
            }
            Invalidate();
        }

        // ===== KEYBOARD BINDINGS (local + global) =====
        private void FormKeyDown(object sender, KeyEventArgs e)
        {
            if (listeningBind >= 0)
            {
                Keys newKey = e.KeyCode == Keys.Escape ? Keys.None : e.KeyCode;
                assignedKeys[listeningBind] = newKey;
                RegisterAllHotkeys();
                listeningBind = -1;
                Invalidate();
                e.SuppressKeyPress = true;
                e.Handled = true;
                return;
            }

            for (int i = 0; i < assignedKeys.Length; i++)
            {
                if (assignedKeys[i] != Keys.None && assignedKeys[i] == e.KeyCode)
                {
                    if (i == 8)
                    {
                        ToggleMenuVisibility();
                    }
                    e.SuppressKeyPress = true;
                    e.Handled = true;
                    return;
                }
            }
        }

        // ===== STATUS OVERLAY HELPERS =====
        private void UpdateStatusOverlayPosition()
        {
            if (statusOverlay != null && !statusOverlay.IsDisposed)
            {
                Screen screen = Screen.PrimaryScreen;
                int x = screen.Bounds.Width - statusOverlay.Width - 20;
                int y = screen.Bounds.Height - statusOverlay.Height - 40;
                statusOverlay.Location = new Point(x, y);
            }
        }

        public void SetStatus(string message, Color color)
        {
            if (statusOverlay != null && !statusOverlay.IsDisposed)
                statusOverlay.SetStatus(message, color);
        }

        // ===== FORM EVENTS =====
        private void Main_FormClosed(object sender, FormClosedEventArgs e)
        {
            StopAllThreads();
            UnregisterAllHotkeys();

            if (whitelistTimer != null)
            {
                whitelistTimer.Stop();
                whitelistTimer.Dispose();
            }

            if (gameTimerOverlay != null && !gameTimerOverlay.IsDisposed)
                gameTimerOverlay.Close();

            if (statusOverlay != null && !statusOverlay.IsDisposed)
            {
                statusOverlay.Close();
                statusOverlay.Dispose();
            }
            Environment.Exit(0);
        }

        private async void Main_Load(object sender, EventArgs e)
        {
            if (!string.IsNullOrEmpty(Config.UserUID) && !long.TryParse(Config.UserUID, out _))
            {
                Config.UserUID = "";
                currentUid = "";
            }
            else
            {
                currentUid = Config.UserUID;
            }

            using (var path = RoundedRect(new Rectangle(0, 0, this.Width, this.Height), (int)(6 * WindowScale)))
                this.Region = new Region(path);

            // Load states from Config
            aimChecked[0] = Config.SilentAim;
            aimChecked[1] = Config.teliv2;
            aimChecked[2] = Config.AimBotRage;
            aimChecked[3] = Config.IgnoreKnocked;

            visualChecked[0] = Config.ESPLine;
            visualChecked[1] = Config.ESPBox2;
            visualChecked[2] = Config.ESPBox;
            visualChecked[3] = Config.ESPDistance;
            visualChecked[4] = Config.ESPName;
            visualChecked[5] = Config.ESPHealth;
            visualChecked[6] = Config.ESPFillBox;
            visualChecked[7] = Config.ESPWinStreak;
            visualChecked[8] = Config.ESPLevel;
            visualChecked[9] = false;
            visualChecked[10] = Config.GameTimerEnabled;

            miscChecked[0] = Config.teliportwall;
            miscChecked[1] = Config.speedint;
            miscChecked[2] = Config.undergroundkill;
            miscChecked[3] = Config.FlipEnemyUpsideDown;
            miscChecked[4] = Config.ClimbUpEnabled;
            miscChecked[5] = Config.TeleportMarkEnabled;

            // Load Silent Aim mode
            if (Config.SilentAimMode1) selectedModeIndex = 0;
            else if (Config.SilentAimMode2) selectedModeIndex = 1;
            else if (Config.SilentAimMode4) selectedModeIndex = 2;
            else selectedModeIndex = 0; // Default

            isWhitelisted = Config.IsWhitelisted;
            currentUid = Config.UserUID;

            for (int i = 0; i < assignedKeys.Length; i++)
                assignedKeys[i] = Keys.None;

            RegisterAllHotkeys();

            if (visualChecked[10])
                StartGameTimer();

            whitelistTimer.Start();

            SetStatus("Ready", Color.FromArgb(120, 230, 120));
            UpdateStatusOverlayPosition();
            Invalidate();
        }
    }

    // ===== GAME TIMER OVERLAY FORM =====
    public class GameTimerOverlay : Form
    {
        private Label timeLabel;
        private string currentTime = "00:00";

        public GameTimerOverlay()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.Manual;
            this.TopMost = true;
            this.BackColor = Color.Magenta;
            this.TransparencyKey = Color.Magenta;
            this.DoubleBuffered = true;
            this.Size = new Size(180, 60);
            this.Opacity = 0.92;

            Screen screen = Screen.PrimaryScreen;
            this.Location = new Point((screen.Bounds.Width - this.Width) / 2, 20);

            timeLabel = new Label
            {
                Text = "00:00",
                Font = new Font("Segoe UI", 20f, FontStyle.Bold),
                ForeColor = Color.FromArgb(120, 230, 120),
                BackColor = Color.Transparent,
                TextAlign = ContentAlignment.MiddleCenter,
                Dock = DockStyle.Fill,
                AutoSize = false
            };
            this.Controls.Add(timeLabel);

            this.Paint += GameTimerOverlay_Paint;
        }

        private void GameTimerOverlay_Paint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle rect = new Rectangle(0, 0, this.Width, this.Height);
            using (GraphicsPath path = GetRoundedRect(rect, 12))
            using (Brush fill = new SolidBrush(Color.FromArgb(235, 10, 10, 10)))
            using (Pen outline = new Pen(Color.FromArgb(80, 80, 80), 1.0f))
            {
                g.FillPath(fill, path);
                g.DrawPath(outline, path);
            }
        }

        private GraphicsPath GetRoundedRect(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = radius * 2;
            Rectangle arc = new Rectangle(rect.Location, new Size(diameter, diameter));
            path.AddArc(arc, 180, 90);
            arc.X = rect.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = rect.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = rect.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        public void UpdateTime(string time)
        {
            if (timeLabel != null && timeLabel.Text != time)
            {
                timeLabel.Text = time;
                if (time == "03:00")
                    timeLabel.ForeColor = Color.FromArgb(255, 100, 100);
                else
                    timeLabel.ForeColor = Color.FromArgb(120, 230, 120);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                timeLabel?.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    // ===== STATUS OVERLAY FORM =====
    public class StatusOverlayForm : Form
    {
        private string statusMessage = "Ready";
        private Color statusColor = Color.FromArgb(120, 230, 120);
        private bool showStatus = true;
        private Timer fadeTimer;

        public StatusOverlayForm()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.ShowInTaskbar = false;
            this.StartPosition = FormStartPosition.Manual;
            this.TopMost = true;
            this.BackColor = Color.Magenta;
            this.TransparencyKey = Color.Magenta;
            this.DoubleBuffered = true;
            this.Size = new Size(220, 50);
            this.Opacity = 0.92;

            Screen screen = Screen.PrimaryScreen;
            this.Location = new Point(screen.Bounds.Width - this.Width - 20, screen.Bounds.Height - this.Height - 40);

            fadeTimer = new Timer();
            fadeTimer.Interval = 5000;
            fadeTimer.Tick += (s, e) =>
            {
                showStatus = false;
                this.Opacity = 0;
                fadeTimer.Stop();
                Invalidate();
            };
            fadeTimer.Start();
        }

        public void SetStatus(string message, Color color)
        {
            statusMessage = message;
            statusColor = color;
            showStatus = true;
            this.Opacity = 0.92;

            fadeTimer.Stop();
            fadeTimer.Start();

            using (Graphics g = this.CreateGraphics())
            using (Font font = new Font("Segoe UI", 9.0f, FontStyle.Regular))
            {
                SizeF textSize = g.MeasureString(message, font);
                int width = Math.Max(200, (int)textSize.Width + 50);
                this.Width = width;

                Screen screen = Screen.PrimaryScreen;
                this.Location = new Point(screen.Bounds.Width - this.Width - 20, screen.Bounds.Height - this.Height - 40);
            }

            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!showStatus) return;

            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;

            Rectangle rect = new Rectangle(0, 0, this.Width, this.Height);
            using (GraphicsPath path = GetRoundedRect(rect, 10))
            using (Brush fill = new SolidBrush(Color.FromArgb(235, 10, 10, 10)))
            using (Pen outline = new Pen(Color.FromArgb(80, 80, 80), 1.0f))
            {
                g.FillPath(fill, path);
                g.DrawPath(outline, path);
            }

            using (Brush dotBrush = new SolidBrush(statusColor))
                g.FillEllipse(dotBrush, 14, 20, 10, 10);

            using (Font font = new Font("Segoe UI", 9.0f, FontStyle.Regular))
            using (Brush textBrush = new SolidBrush(statusColor))
                g.DrawString(statusMessage, font, textBrush, 32, 16);
        }

        private GraphicsPath GetRoundedRect(Rectangle rect, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            int diameter = radius * 2;
            Rectangle arc = new Rectangle(rect.Location, new Size(diameter, diameter));
            path.AddArc(arc, 180, 90);
            arc.X = rect.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = rect.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = rect.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) fadeTimer?.Dispose();
            base.Dispose(disposing);
        }
    }
}