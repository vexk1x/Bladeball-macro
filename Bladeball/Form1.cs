using Bladeball.Properties;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Runtime.ConstrainedExecution;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace Bladeball
{
    public partial class Form1 : Form
    {
        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int Msg, IntPtr wParam, IntPtr lParam);

        private const int WM_NCLBUTTONDOWN = 0xA1;
        private const int HTCAPTION = 0x2;


        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, int fsModifiers, int vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private const int MOD_NONE = 0x0000;
        private const int WM_HOTKEY = 0x0312;


        [DllImport("winmm.dll")]
        private static extern uint timeEndPeriod(uint uPeriod);


        [DllImport("user32.dll")]
        private static extern uint MapVirtualKey(uint uCode, uint uMapType);

        private const uint MapVK_to_VSC = 0;


        private Version Current = new Version("1.1.8");

        private Button BlockKey1 = null;
        private Button BlockKey2 = null;
        private Button ToggleKey = null;

        private Slider slider;
        private Label val_slider;

        Macro macro;
        private Thread T;
        private CancellationTokenSource cts = null;


        private int KeyIndex = 0;
        public bool AssigningKey { get; set; } = false;

        public Form1()
        {
            InitializeComponent();

            Text = $"Onyx v{Current}";
            DoubleBuffered = true;
            FormBorderStyle = FormBorderStyle.None;
            ShowIcon = true;

            Size = new Size(400, 275);
            ClientSize = new Size(400, 275);
            RoundCorners(16, this);

            Load += Form1_Load;
            FormClosing += Form1_Close;
            

            KeyPreview = true;
            KeyDown += AssignHotkey;
            KeyUp += FinishAssigningHotkey;

            macro = new Macro();

            BackColor = Color.Black;

            DrawTitlebar();

            slider = new Slider
            {
                Size = new Size(300, 30),
                Location = new Point(30, 60)
            };

            val_slider = new Label
            {
                ForeColor = Color.White,
                Location = new Point(330, 70)
            };

            slider.ValueChanged += delegate
            {
                int iValueOfSlider = slider.Value;

                val_slider.Text = $"CPS: {iValueOfSlider.ToString()}";

                macro.CPS = iValueOfSlider;
            };

            BlockKey1 = CreateButton();
            BlockKey2 = CreateButton();
            ToggleKey = CreateButton();

            BlockKey1.Tag = 1;
            BlockKey2.Tag = 2;
            ToggleKey.Tag = 3;

            BlockKey1.Click += (sender, e) =>
            {
                Button_Clicked(sender, e);
            };

            BlockKey2.Click += (sender, e) =>
            {
                Button_Clicked(sender, e);
            };

            ToggleKey.Click += (sender, e) =>
            {
                Button_Clicked(sender, e);
            };

            SetButtonLocations(30, 120, 40, BlockKey1, BlockKey2, ToggleKey);
            RoundCorners(4, BlockKey1, BlockKey2, ToggleKey);

            Label InfoLabel_BlockKey1 = CreateInfoLabel(BlockKey1.Right + 20, BlockKey1.Top + 10, "Block Key 1", false);
            Label InfoLabel_BlockKey2 = CreateInfoLabel(BlockKey2.Right + 20, BlockKey2.Top + 10, "Block Key 2", false);
            Label InfoLabel_ToggleKey = CreateInfoLabel(ToggleKey.Right + 20, ToggleKey.Top + 10, "Start/Stop Key", false);

            Label InfoLabel_ESCtoReset = CreateInfoLabel(25, ToggleKey.Bottom + 5, "ESC to Reset Hotkeys", true);

            ToggleKey.Text = "F";

            Label Credits = CreateInfoLabel(255, 240, "Made with <3 by vexk1x", true);

            LinkLabel Github = new LinkLabel
            {
                Text = "Check for Updates here",
                ForeColor = Color.FloralWhite,
                Location = new Point(255, 255),
                AutoSize = true
            };

            Github.LinkClicked += delegate
            {
                Process.Start(
                    new ProcessStartInfo("https://github.com/vexk1x/Bladeball-macro") 
                { UseShellExecute = true });
            };

            Controls.AddRange(new Control[]
            {
                slider,
                val_slider,
                BlockKey1, 
                BlockKey2,
                ToggleKey,
                InfoLabel_BlockKey1,
                InfoLabel_BlockKey2,
                InfoLabel_ToggleKey,
                Credits,
                Github,
                InfoLabel_ESCtoReset
            });
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            LoadSettings();

            RegisterHotKey(Handle, 1, MOD_NONE, macro.iStartKey);
        }

        private void Form1_Close(object sender, EventArgs e)
        {
            SaveSettings();
            UnregisterHotKey(Handle, 1);
            if (cts != null && !cts.IsCancellationRequested)
                cts.Cancel();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();

                if (id == 1 && !AssigningKey)
                {
                    if (T == null || !T.IsAlive)
                    {
                        if (cts != null)
                            cts.Dispose();

                        cts = new CancellationTokenSource();

                        T = new Thread(() => macro.Start(cts.Token))
                        {
                            IsBackground = true
                        };

                        T.Start();
                    }
                    else
                    {
                        if (cts != null)
                            cts.Cancel();
                    }
                }
            }
            base.WndProc(ref m);
        }

        private void RoundCorners(int radius, params Control[] controls)
        {
            GraphicsPath gpath = new GraphicsPath();
            int diameter = radius * 2;

            foreach (Control control in controls)
            {
                Rectangle bounds = new Rectangle(0, 0, control.Width - 1, control.Height - 1);

                gpath.StartFigure();
                gpath.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
                gpath.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
                gpath.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
                gpath.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
                gpath.CloseFigure();

                control.Region = new Region(gpath);

                gpath.Reset();
            }

            gpath.Dispose();
        }

        private void DrawTitlebar()
        {
            Panel Titlebar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 36,
                BackColor = Color.Black
            };

            Titlebar.MouseDown += (sender, e) =>
            {
                if (e.Button == MouseButtons.Left)
                {
                    ReleaseCapture();
                    SendMessage(Handle, WM_NCLBUTTONDOWN, (IntPtr)HTCAPTION, IntPtr.Zero);
                }
            };

            Controls.Add(Titlebar);

            Panel Seperator = new Panel
            {
                Dock = DockStyle.Bottom,
                BackColor = Color.FloralWhite,
                Height = 1
            };

            Button Exit = new Button
            {
                FlatStyle = FlatStyle.Flat,
                FlatAppearance = { BorderSize = 0, MouseOverBackColor = Color.FromArgb(75, 200, 25, 25), MouseDownBackColor = Color.FromArgb(75, 200, 25, 25) },
                Size = new Size(40, Titlebar.Height),
                Text = "\u2715",
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.White,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            Exit.Click += delegate
            {
                Close();
            };

            Exit.Location = new Point(Titlebar.ClientSize.Width - Exit.Width, 0);


            Button Minimize = new Button
            {
                FlatStyle = FlatStyle.Flat,
                FlatAppearance = { BorderSize = 0, MouseOverBackColor = Color.FromArgb(75, 200, 200, 200), MouseDownBackColor = Color.FromArgb(75, 200, 200, 200) },
                Size = new Size(40, Titlebar.Height),
                Text = "\u0C7C",
                TextAlign = ContentAlignment.MiddleCenter,
                ForeColor = Color.White,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            Minimize.Click += delegate
            {
                WindowState = FormWindowState.Minimized;
            };

            Minimize.Location = new Point(Exit.Left - Minimize.Width, 0);

            Label Version = new Label
            {
                ForeColor = Color.White,
                TextAlign = ContentAlignment.MiddleCenter,
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left,
                Size = new Size(40, Titlebar.Height),
                AutoSize = true,
                Text = $"Onyx v{Current}",
            };

            Version.Location = new Point(Version.Width + 12, 12);

            PictureBox uiIcon = new PictureBox
            {
                Image = Icon.ToBitmap(),
                Size = new Size(20, 20)
            };

            uiIcon.Location = new Point(uiIcon.Width - 5, 8);

            Titlebar.Controls.AddRange(new Control[]
            {
                Seperator, 
                Exit, 
                Minimize, 
                Version,
                uiIcon
            });
        }

        private Button CreateButton()
        {
            Button b = new Button
            {
                BackColor = Color.FromArgb(25, 25, 25),
                ForeColor = Color.FloralWhite,

                FlatStyle = FlatStyle.Flat,
                Size = new Size(90, 34),

                Text = "None",

                Cursor = Cursors.Hand
            };

            b.FlatAppearance.BorderSize = 0;

            return b;
        }

        private Label CreateInfoLabel(int X, int Y, string Text, bool AutoSize)
        {
            return new Label
            {
                ForeColor = Color.FloralWhite,
                Text = Text,
                AutoSize = AutoSize,
                Location = new Point(X, Y),
            };
        }

        private void SetButtonLocations(int xStart, int yStart, int yPadding,params Button[] buttons)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                buttons[i].Location = new Point(xStart, yStart = i == 0 ? yStart : yStart + yPadding);
            }

            buttons[buttons.Length - 1].Location = new Point(xStart, yStart + yPadding / 2); // a little bit of extra padding for the last button in the array (start key in this case)
        }

        private void Button_Clicked(object sender, EventArgs e)
        {
            if (sender is null)
                return;

            Button pressed = (Button)sender;

            AssigningKey = true;

            KeyIndex = (int)pressed.Tag;

            pressed.Text = "Enter Hotkey";
        }

        private void AssignHotkey(object sender, KeyEventArgs e)
        {
            if (KeyIndex == 0)
                return;

            byte scancode = (byte)MapVirtualKey((uint)e.KeyCode, MapVK_to_VSC);

            switch (KeyIndex)
            {
                case 1:
                    {
                        macro.bBlockKey1 = scancode;
                        BlockKey1.Text = e.KeyCode.ToString();

                        if (scancode == 0x01 || scancode == macro.iStartKey)
                        {
                            macro.bBlockKey1 = 0;
                            BlockKey1.Text = "None";
                        }

                        break;
                    }
                case 2:
                    {
                        macro.bBlockKey2 = scancode;
                        BlockKey2.Text = e.KeyCode.ToString();

                        if (scancode == 0x01 || scancode == macro.iStartKey)
                        {
                            macro.bBlockKey2 = 0;
                            BlockKey2.Text = "None";
                        }

                        break;
                    }
                case 3:
                    {
                        macro.iStartKey = (int)e.KeyCode;
                        ToggleKey.Text = e.KeyCode.ToString();

                        UnregisterHotKey(Handle, 1);
                        RegisterHotKey(Handle, 1, MOD_NONE, macro.iStartKey);

                        if (e.KeyCode == Keys.Escape)
                        {
                            macro.iStartKey = 0;
                            ToggleKey.Text = "None";
                            UnregisterHotKey(Handle, 1);
                        }
                        break;
                    }
                default:
                    break;
            }

            SaveSettings();

            KeyIndex = 0;

            e.SuppressKeyPress = true;
        }

        private void FinishAssigningHotkey(object sender, KeyEventArgs e)
        {
            if (AssigningKey && KeyIndex == 0)
            {
                AssigningKey = false;
            }
        }

        private void LoadSettings()
        {
            Settings.LoadSettings();

            macro.iStartKey = Settings.data.StartKey;
            macro.bBlockKey1 = Settings.data.BlockKey1;
            macro.bBlockKey2 = Settings.data.BlockKey2;
            macro.CPS = Settings.data.CPS;
            ToggleKey.Text = Settings.data.StartKeyText;
            BlockKey1.Text = Settings.data.BlockKey1Text;
            BlockKey2.Text = Settings.data.BlockKey2Text;

            slider.Value = macro.CPS;
            val_slider.Text = $"CPS: {slider.Value}";
        }

        private void SaveSettings()
        {
            Settings.data.StartKey = macro.iStartKey;
            Settings.data.BlockKey1 = macro.bBlockKey1;
            Settings.data.BlockKey2 = macro.bBlockKey2;
            Settings.data.CPS = macro.CPS;
            Settings.data.StartKeyText = ToggleKey.Text;
            Settings.data.BlockKey1Text = BlockKey1.Text;
            Settings.data.BlockKey2Text = BlockKey2.Text;

            Settings.SaveSettings();
        }
    }

    public class Slider : Control
    {
        private int dotsize = 6;

        public int Value = 25;

        private bool beingdragged = false;

        public Slider()
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer, true); // Optimized Double Buffer so that the slider won't flicker while dragging

            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            int x = 10 + (int)((Width - 20) * Value / 1000f);

            int y = Height / 2;

            Graphics graphics = e.Graphics;

            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            using (Pen bar = new Pen(Color.FromArgb(55, 55, 55), 5))

            using (Pen prog = new Pen(Color.FloralWhite, 5))

            using (Brush dot = new SolidBrush(Color.FloralWhite))
            {
                bar.StartCap = bar.EndCap = LineCap.Round;
                prog.StartCap = prog.EndCap = LineCap.Round;

                graphics.DrawLine(bar, 10, y, Width - 10, y);

                graphics.DrawLine(prog, 10, y, x, y);

                graphics.FillEllipse(dot, x - dotsize, y - dotsize, dotsize * 2, dotsize * 2);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                beingdragged = true;
                ChangeVal(e.X);
            }

            base.OnMouseDown(e);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (beingdragged)
                ChangeVal(e.X);

            base.OnMouseMove(e);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            beingdragged = false;

            base.OnMouseUp(e);
        }

        private void ChangeVal(int x)
        {
            int newValue = (int)(Math.Max(0, Math.Min(1, (x - 10f) / (Width - 20))) * 1000);

            if (Value == newValue)
                return;

            Value = newValue;

            ValueChanged?.Invoke(this, EventArgs.Empty);

            Invalidate();
        }

        public event EventHandler ValueChanged;
    }
}