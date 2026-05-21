using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace FloatingKeyboard
{
    public class FloatingKeyboardForm : Form
    {
        // Win32 API
        [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr h, int n, int d);
        [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr h, int n);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr a, int x, int y, int cx, int cy, uint f);
        [DllImport("user32.dll")] static extern void keybd_event(byte bVk, byte bScan, uint dwFlags, UIntPtr dwExtraInfo);
        [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();

        const int GWL_EXSTYLE = -20;
        const int WS_EX_NOACTIVATE = 0x08000000;
        const int WS_EX_TOOLWINDOW = 0x00000080;
        const int WS_EX_TOPMOST = 0x00000008;
        static readonly IntPtr HWND_TOPMOST = new IntPtr(-1);
        const uint SWP_NOMOVE = 0x0002, SWP_NOSIZE = 0x0001, SWP_NOACTIVATE = 0x0010;
        const byte VK_SHIFT = 0x10, VK_CONTROL = 0x11, VK_BACK = 0x08, VK_RETURN = 0x0D,
                   VK_TAB = 0x09, VK_SPACE = 0x20, VK_ESCAPE = 0x1B;
        const uint KEYEVENTF_KEYUP = 0x0002;

        Timer topMostTimer;
        bool shiftOn = false;
        Button btnShift;
        IntPtr lastForeground;
        Dictionary<Button, string> normalLabels = new Dictionary<Button, string>();
        Dictionary<Button, string> shiftLabels = new Dictionary<Button, string>();

        public FloatingKeyboardForm()
        {
            lastForeground = GetForegroundWindow();

            // Form settings
            this.Text = "";
            this.FormBorderStyle = FormBorderStyle.FixedToolWindow;
            this.StartPosition = FormStartPosition.Manual;
            this.Location = new Point(100, 300);
            this.TopMost = true;
            this.ShowInTaskbar = false;
            this.BackColor = Color.FromArgb(30, 30, 30);
            this.ForeColor = Color.White;
            this.Font = new Font("Segoe UI", 10f);
            this.Padding = new Padding(4);
            this.DoubleBuffered = true;

            // No-activate style
            this.Load += (s, e) =>
            {
                int style = GetWindowLong(this.Handle, GWL_EXSTYLE);
                SetWindowLong(this.Handle, GWL_EXSTYLE, style | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_TOPMOST);
            };

            // Timer to keep on top
            topMostTimer = new Timer { Interval = 80 };
            topMostTimer.Tick += (s, e) =>
            {
                SetWindowPos(this.Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);
            };
            topMostTimer.Start();

            // Dragging
            Point dragOffset = Point.Empty;
            bool dragging = false;
            this.MouseDown += (s, e) => { if (e.Button == MouseButtons.Left) { dragging = true; dragOffset = e.Location; } };
            this.MouseMove += (s, e) => { if (dragging) this.Location = new Point(this.Left + e.X - dragOffset.X, this.Top + e.Y - dragOffset.Y); };
            this.MouseUp += (s, e) => dragging = false;

            BuildUI();
        }

        void BuildUI()
        {
            int btnW = 46, btnH = 40, gap = 3, startX = 4, startY = 4;

            // Row definitions: {normal, shift}
            string[][] rows = new string[][]
            {
                new[] { "1/!","2/@","3/#","4/$","5/%","6/^","7/&","8/*","9/(","0/)" },
                new[] { "q/Q","w/W","e/E","r/R","t/T","y/Y","u/U","i/I","o/O","p/P" },
                new[] { "a/A","s/S","d/D","f/F","g/G","h/H","j/J","k/K","l/L" },
                new[] { "z/Z","x/X","c/C","v/V","b/B","n/N","m/M" }
            };

            // Shift symbols for number row
            string[] shiftSymbols = { "!", "@", "#", "$", "%", "^", "&", "*", "(", ")" };

            var panel = new Panel { Dock = DockStyle.Fill, AutoScroll = false, BackColor = Color.Transparent };
            this.Controls.Add(panel);

            int y = startY;

            // Number row + special keys
            for (int i = 0; i < 10; i++)
            {
                string num = i.ToString();
                string sym = shiftSymbols[i];
                var btn = MakeKey(num, startX + i * (btnW + gap), y, btnW, btnH);
                normalLabels[btn] = num;
                shiftLabels[btn] = sym;
                btn.Click += (s, e) => SendChar(shiftOn ? shiftLabels[(Button)s] : normalLabels[(Button)s]);
                panel.Controls.Add(btn);
            }
            // Backspace
            var btnBk = MakeKey("Bksp", startX + 10 * (btnW + gap), y, btnW + 20, btnH);
            btnBk.BackColor = Color.FromArgb(80, 80, 80);
            btnBk.Click += (s, e) => SendKey(VK_BACK);
            panel.Controls.Add(btnBk);
            y += btnH + gap;

            // QWERTY rows
            string[][] letterRows = new string[][]
            {
                new[] { "Q","W","E","R","T","Y","U","I","O","P" },
                new[] { "A","S","D","F","G","H","J","K","L" },
                new[] { "Z","X","C","V","B","N","M" }
            };
            int[] rowOffset = { 15, 30, 50 };

            for (int r = 0; r < letterRows.Length; r++)
            {
                for (int i = 0; i < letterRows[r].Length; i++)
                {
                    string letter = letterRows[r][i];
                    var btn = MakeKey(letter.ToLower(), startX + rowOffset[r] + i * (btnW + gap), y, btnW, btnH);
                    normalLabels[btn] = letter.ToLower();
                    shiftLabels[btn] = letter.ToUpper();
                    btn.Click += (s, e) => SendChar(shiftOn ? shiftLabels[(Button)s] : normalLabels[(Button)s]);
                    panel.Controls.Add(btn);
                }
                if (r == 0)
                {
                    // Tab
                    var btnTab = MakeKey("Tab", startX, y, rowOffset[0] - gap, btnH);
                    btnTab.BackColor = Color.FromArgb(80, 80, 80);
                    btnTab.Click += (s, e) => SendKey(VK_TAB);
                    panel.Controls.Add(btnTab);
                }
                if (r == 2)
                {
                    // Shift
                    btnShift = MakeKey("Shift", startX, y, rowOffset[2] - gap, btnH);
                    btnShift.BackColor = Color.FromArgb(80, 80, 80);
                    btnShift.Click += (s, e) => { shiftOn = !shiftOn; btnShift.BackColor = shiftOn ? Color.FromArgb(0, 120, 215) : Color.FromArgb(80, 80, 80); };
                    panel.Controls.Add(btnShift);
                }
                y += btnH + gap;
            }

            // Bottom row: Ctrl, Space, Enter, Arrow keys
            var btnCtrl = MakeKey("Ctrl", startX, y, 50, btnH);
            btnCtrl.BackColor = Color.FromArgb(80, 80, 80);
            btnCtrl.Click += (s, e) => SendKey(VK_CONTROL);
            panel.Controls.Add(btnCtrl);

            var btnEsc = MakeKey("Esc", startX + 53, y, 46, btnH);
            btnEsc.BackColor = Color.FromArgb(80, 80, 80);
            btnEsc.Click += (s, e) => SendKey(VK_ESCAPE);
            panel.Controls.Add(btnEsc);

            var btnSpace = MakeKey("Space", startX + 102, y, 180, btnH);
            btnSpace.Click += (s, e) => SendKey(VK_SPACE);
            panel.Controls.Add(btnSpace);

            var btnEnter = MakeKey("Enter", startX + 285, y, 70, btnH);
            btnEnter.BackColor = Color.FromArgb(0, 120, 80);
            btnEnter.Click += (s, e) => SendKey(VK_RETURN);
            panel.Controls.Add(btnEnter);

            // Arrow keys
            int arrowX = startX + 360;
            var btnUp = MakeKey("▲", arrowX + 30, y - btnH - gap, 30, btnH);
            btnUp.Click += (s, e) => SendArrow(0x26);
            panel.Controls.Add(btnUp);

            var btnLeft = MakeKey("◄", arrowX, y, 30, btnH);
            btnLeft.Click += (s, e) => SendArrow(0x25);
            panel.Controls.Add(btnLeft);

            var btnDown = MakeKey("▼", arrowX + 30, y, 30, btnH);
            btnDown.Click += (s, e) => SendArrow(0x28);
            panel.Controls.Add(btnDown);

            var btnRight = MakeKey("►", arrowX + 60, y, 30, btnH);
            btnRight.Click += (s, e) => SendArrow(0x27);
            panel.Controls.Add(btnRight);

            y += btnH + gap;

            // Common symbols row
            string[] symbols = { ",", ".", ";", "'", "/", "[", "]", "-", "=", "`" };
            string[] shiftSymbols2 = { "<", ">", ":", "\"", "?", "{", "}", "_", "~", "~" };
            for (int i = 0; i < symbols.Length; i++)
            {
                string sym = symbols[i];
                string sym2 = shiftSymbols2[i];
                var btn = MakeKey(sym, startX + i * (btnW + gap), y, btnW, btnH);
                normalLabels[btn] = sym;
                shiftLabels[btn] = sym2;
                btn.Click += (s, e) => SendChar(shiftOn ? shiftLabels[(Button)s] : normalLabels[(Button)s]);
                panel.Controls.Add(btn);
            }
            y += btnH + gap;

            // Clipboard paste button
            var btnPaste = MakeKey("Paste", startX, y, 80, btnH);
            btnPaste.BackColor = Color.FromArgb(100, 50, 0);
            btnPaste.Click += (s, e) =>
            {
                if (Clipboard.ContainsText())
                {
                    string text = Clipboard.GetText();
                    SendKeys.SendWait(text);
                }
            };
            panel.Controls.Add(btnPaste);

            // Size
            this.ClientSize = new Size(startX + 11 * (btnW + gap) + 20, y + btnH + 8);
        }

        Button MakeKey(string text, int x, int y, int w, int h)
        {
            var btn = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(50, 50, 50),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                Margin = new Padding(0),
                Padding = new Padding(0),
                Cursor = Cursors.Hand,
                TabStop = false
            };
            btn.FlatAppearance.BorderSize = 1;
            btn.FlatAppearance.BorderColor = Color.FromArgb(70, 70, 70);
            btn.FlatAppearance.MouseOverBackColor = Color.FromArgb(70, 70, 70);
            btn.FlatAppearance.MouseDownBackColor = Color.FromArgb(90, 90, 90);
            // Prevent stealing focus
            btn.GotFocus += (s, e) => { this.ActiveControl = null; };
            return btn;
        }

        void SendChar(string c)
        {
            // Save and restore foreground window
            IntPtr fg = GetForegroundWindow();
            if (fg != this.Handle)
                lastForeground = fg;

            // Use SendKeys for character input
            SetForegroundWindow(lastForeground);
            Application.DoEvents();
            foreach (char ch in c)
            {
                string escaped = ch.ToString();
                switch (ch)
                {
                    case '+': case '^': case '%': case '~': case '(': case ')': case '{': case '}': case '[': case ']':
                        escaped = "{" + ch + "}";
                        break;
                }
                SendKeys.SendWait(escaped);
            }
        }

        void SendKey(byte vk)
        {
            keybd_event(vk, 0, 0, UIntPtr.Zero);
            keybd_event(vk, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        void SendArrow(byte vk)
        {
            keybd_event(vk, 0, 0, UIntPtr.Zero);
            keybd_event(vk, 0, KEYEVENTF_KEYUP, UIntPtr.Zero);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (topMostTimer != null) topMostTimer.Stop();
            base.OnFormClosing(e);
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new FloatingKeyboardForm());
        }
    }
}
