using System.Linq;
using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Win32;
using System.Threading;

[assembly: System.Reflection.AssemblyTitle("Screen Switcher")]
[assembly: System.Reflection.AssemblyProduct("Screen Switcher")]
[assembly: System.Reflection.AssemblyDescription("Switch monitor inputs with a USB peripheral switch")]

class Switch
{
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern int CM_Get_Device_ID_List_SizeW(out uint n, string filter, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern int CM_Get_Device_ID_ListW(string filter, char[] buf, uint n, uint flags);
    static string usb = "VID_0BDA&PID_4A15,VID_2F68&PID_0082", monitors = "AUS2722";
    static int expected = 2;
    static string Clean(string value)
    {
        return value.ToUpperInvariant().Replace(" ", "");
    }

    static bool Valid(string value, bool device)
    {
        foreach (string id in value.Split(','))
            if (!System.Text.RegularExpressions.Regex.IsMatch(id, device ? @"^VID_[0-9A-F]{4}&PID_[0-9A-F]{4}$" : @"^[A-Z0-9]{3}[0-9A-F]{4}$"))
                return false;
        return true;
    }

    static bool Match(string id)
    {
        foreach (string model in monitors.Split(','))
            if (id.ToUpperInvariant().StartsWith(@"MONITOR\" + model + @"\"))
                return true;
        return false;
    }

    static void Hardware()
    {
        using (var d = new Form
        {
            Text = "Devices",
            StartPosition = FormStartPosition.CenterParent,
            Icon = appIcon,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            Font = form.Font,
            BackColor = Color.White,
            ClientSize = new Size(470, 330)
        }

        )
        {
            Add(d, new Label(), "Shared USB IDs, separated by commas", 20, 18, 430, 24);
            var ids = Add(d, new TextBox(), usb, 20, 46, 430, 30);
            Add(d, new Label(), "All connected selects this machine. None connected selects the other device. Partial matches do nothing.", 20, 80, 430, 50);
            Add(d, new Label(), "Monitor model IDs, separated by commas", 20, 144, 430, 26);
            var models = Add(d, new TextBox(), monitors, 20, 172, 430, 30);
            Add(d, new Label(), "Expected number of screens", 20, 218, 270, 26);
            var count = Add(d, new NumericUpDown { Minimum = 1, Maximum = 16, Value = expected }, "", 345, 216, 105, 30);
            Add(d, new Button(), "Save devices", 310, 270, 140, 36).Click += delegate
            {
                string u = Clean(ids.Text), m = Clean(models.Text);
                if (!Valid(u, true) || !Valid(m, false))
                {
                    MessageBox.Show("Use USB IDs like VID_0BDA&PID_4A15 and model IDs like AUS2722.");
                    return;
                }

                try
                {
                    File.WriteAllLines(hardware, new[] { u, m, count.Value.ToString() });
                    usb = u;
                    monitors = m;
                    expected = (int)count.Value;
                    d.Close();
                    Sync();
                    if (!auto)
                        Cancel();
                }
                catch (Exception e)
                {
                    MessageBox.Show(e.Message);
                }
            };
            d.ShowDialog(form);
        }
    }

    static readonly string hardware = Path.ChangeExtension(Application.ExecutablePath, "devices");
    static int Owner()
    {
        uint n;
        if (CM_Get_Device_ID_List_SizeW(out n, "USB", 257) != 0)
            return -1;
        char[] b = new char[n];
        if (CM_Get_Device_ID_ListW("USB", b, n, 257) != 0)
            return -1;
        string s = new string (b).ToUpperInvariant();
        if (!s.Contains("ROOT_HUB"))
            return -1;
        int found = 0;
        string[] ids = usb.Split(',');
        foreach (string id in ids)
            if (s.Contains(id))
                found++;
        return found == 0 ? 0 : found == ids.Length ? 1 : -1;
    }

    delegate bool Callback(IntPtr h, IntPtr dc, IntPtr rect, IntPtr data);
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Info
    {
        public int size;
        public Rectangle monitor, work;
        public int flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string name;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Device
    {
        public int size;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string label;
        public int flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string id;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string key;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode, Pack = 1)]
    struct Physical
    {
        public IntPtr handle;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
        public string label;
    }

    [DllImport("user32.dll")]
    static extern bool EnumDisplayMonitors(IntPtr dc, IntPtr clip, Callback cb, IntPtr data);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool GetMonitorInfo(IntPtr h, ref Info i);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool EnumDisplayDevices(string name, int index, ref Device d, int flags);
    [DllImport("dxva2.dll")]
    static extern bool GetNumberOfPhysicalMonitorsFromHMONITOR(IntPtr h, out uint count);
    [DllImport("dxva2.dll")]
    static extern bool GetPhysicalMonitorsFromHMONITOR(IntPtr h, uint count, [Out] Physical[] p);
    [DllImport("dxva2.dll")]
    static extern bool DestroyPhysicalMonitor(IntPtr h);
    [DllImport("dxva2.dll", SetLastError = true)]
    static extern bool GetVCPFeatureAndVCPFeatureReply(IntPtr h, byte code, out uint type, out uint value, out uint max);
    [DllImport("dxva2.dll", SetLastError = true)]
    static extern bool SetVCPFeature(IntPtr h, byte code, uint value);
    static string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Switch.log");
    static void Log(string s)
    {
        Console.WriteLine(s);
        try
        {
            File.AppendAllText(path, DateTime.Now.ToString("s") + " " + s + Environment.NewLine);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    static int SparePort(int here, int other)
    {
        if (here < 0 || other < 0 || here == other) return -1;
        for (int i = 0; i < codes.Length; i++)
            if (i != here && i != other) return i;
        return -1;
    }

    static int Screens(int target, bool fallback = false, Step step = Step.Normal, bool firstRestore = false)
    {
        int ok = 0;
        var list = new System.Collections.Generic.List<Physical>();
        try
        {
            EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, delegate (IntPtr h, IntPtr dc, IntPtr rect, IntPtr data)
            {
                Info i = new Info();
                i.size = Marshal.SizeOf(i);
                Device d = new Device();
                d.size = Marshal.SizeOf(d);
                uint count;
                if (GetMonitorInfo(h, ref i) && EnumDisplayDevices(i.name, 0, ref d, 0))
                {
                    if (target < 0)
                        Log(i.name + " " + d.id);
                    if (Match(d.id) && GetNumberOfPhysicalMonitorsFromHMONITOR(h, out count) && count == 1)
                    {
                        Physical[] p = new Physical[1];
                        if (GetPhysicalMonitorsFromHMONITOR(h, 1, p))
                        {
                            p[0].label = step == Step.Normal ? i.name : d.id;
                            list.Add(p[0]);
                        }
                    }
                }

                return true;
            }, IntPtr.Zero);
            foreach (Physical p in list)
            {
                uint type, v, max, want = (uint)target;
                bool read = GetVCPFeatureAndVCPFeatureReply(p.handle, 96, out type, out v, out max);
                string msg = p.label + " input " + (read ? v.ToString() : "unreadable");
                if (step == Step.Capture)
                {
                    if (!read || v == 0 || v > 255 || previous.ContainsKey(p.label)) return -1;
                    previous.Add(p.label, v);
                    ok++;
                    continue;
                }
                if (step != Step.Normal)
                {
                    uint original;
                    if (!previous.TryGetValue(p.label, out original)) continue;
                    if (step == Step.Restore) want = original;
                    if (read && v == want && step != Step.Restore)
                    {
                        ok++;
                        continue;
                    }
                    // Always send the first restore, even if the monitor still reports
                    // the old input while processing the initial switch.
                    if (step == Step.Restore && read && v == want && !firstRestore)
                    {
                        ok++;
                        continue;
                    }
                    Thread.Sleep(100);
                    bool changed = SetVCPFeature(p.handle, 96, want);
                    Log(msg + " " + step + " -> " + want + (changed ? " sent" : " failed"));
                    if (step == Step.Apply && changed) ok++;
                    continue;
                }

                if (target == -2)
                {
                    if (list.Count < 1 || !read || v != 15)
                        return 0;
                    bool hdmi = false, back = false;
                    try
                    {
                        Thread.Sleep(150);
                        bool sent = SetVCPFeature(p.handle, 96, 17);
                        Log(sent ? "HDMI sent" : "HDMI error " + Marshal.GetLastWin32Error());
                        Thread.Sleep(6000);
                        hdmi = GetVCPFeatureAndVCPFeatureReply(p.handle, 96, out type, out v, out max) && v == 17;
                        Log("HDMI confirmed: " + hdmi);
                    }
                    finally
                    {
                        Thread.Sleep(150);
                        for (int j = 0; j < 3 && !back; j++)
                        {
                            bool sent = SetVCPFeature(p.handle, 96, 15);
                            Log(sent ? "DP sent" : "DP error " + Marshal.GetLastWin32Error());
                            Thread.Sleep(2500);
                            back = GetVCPFeatureAndVCPFeatureReply(p.handle, 96, out type, out v, out max) && v == 15;
                        }
                    }

                    Log("DP confirmed: " + back);
                    return back ? (hdmi ? 2 : 1) : 0;
                }

                if (!fallback && target == codes[mac] && check > 0 && accepted.Contains(p.label))
                    continue;
                if (fallback)
                {
                    int spare = SparePort(pc, mac);
                    if (spare < 0 || !read || v == target || v == codes[spare] || !accepted.Contains(p.label))
                    {
                        Log(msg + "; fallback skipped");
                        continue;
                    }

                    Thread.Sleep(300);
                    if (Owner() != 0 || !GetVCPFeatureAndVCPFeatureReply(p.handle, 96, out type, out v, out max) || v == target || v == codes[spare])
                        continue;
                    want = (uint)codes[spare];
                }

                if (target >= 0 && (!read || v != want))
                {
                    Thread.Sleep(100);
                    bool sent = SetVCPFeature(p.handle, 96, want);
                    msg += " -> " + want + (sent ? " sent" : " error " + Marshal.GetLastWin32Error());
                    if (sent && !fallback && target == codes[mac])
                        accepted.Add(p.label);
                }
                else if (read)
                {
                    ok++;
                    if (target == codes[mac])
                        accepted.Add(p.label);
                }

                Log(msg);
            }

            Log("Reachable monitor handles: " + list.Count);
            return ok;
        }
        finally
        {
            foreach (Physical p in list)
                DestroyPhysicalMonitor(p.handle);
        }
    }

    static readonly System.Collections.Generic.HashSet<string> accepted = new System.Collections.Generic.HashSet<string>();
    static readonly string[] ports =
    {
        "DisplayPort",
        "HDMI 1",
        "HDMI 2"
    };
    static readonly int[] codes =
    {
        15,
        17,
        18
    };
    const string run = @"Software\Microsoft\Windows\CurrentVersion\Run";
    static readonly string prefs = Path.ChangeExtension(Application.ExecutablePath, "ini");
    static int pc = 0, mac = 1, delay = 10;
    static bool localOnly = false, auto = true, backup = false, wake = true;
    const string ProductName = "Screen Switcher";
    const string LegacyName = "DeskSwitch";

    static void ImportIfMissing(string destination)
    {
        string old = Path.Combine(Application.StartupPath, LegacyName + Path.GetExtension(destination));
        if (!File.Exists(destination) && File.Exists(old))
            File.Copy(old, destination);
    }

    static bool LegacyStartup(RegistryKey key)
    {
        string old = key.GetValue(LegacyName) as string;
        return old != null && string.Equals(old.Trim('"'), Path.Combine(Application.StartupPath, LegacyName + ".exe"), StringComparison.OrdinalIgnoreCase);
    }

    static void MigrateStartup()
    {
        try
        {
            using (var key = Registry.CurrentUser.OpenSubKey(run, true))
            {
                if (key == null || !LegacyStartup(key)) return;
                if (key.GetValue(ProductName) == null)
                    key.SetValue(ProductName, "\"" + Application.ExecutablePath + "\"");
                key.DeleteValue(LegacyName, false);
            }
        }
        catch (Exception e) { Log("Could not update sign-in entry: " + e.Message); }
    }

    static void Load()
    {
        try
        {
            ImportIfMissing(hardware);
            ImportIfMissing(prefs);
            if (File.Exists(hardware))
            {
                var dev = File.ReadAllLines(hardware);
                int count;
                if (dev.Length != 3 || !Valid(dev[0], true) || !Valid(dev[1], false) || !int.TryParse(dev[2], out count) || count < 1 || count > 16)
                    throw new InvalidDataException("Invalid device configuration. Automatic switching disabled.");
                usb = dev[0];
                monitors = dev[1];
                expected = count;
            }

            if (!File.Exists(prefs))
                return;
            var lines = File.ReadAllLines(prefs);
            foreach (string line in lines)
            {
                var pair = line.Split('=');
                int v;
                if (pair.Length != 2 || !int.TryParse(pair[1], out v))
                    continue;
                switch (pair[0])
                {
                    case "PC":
                        if (v >= 0 && v < 3)
                            pc = v;
                        break;
                    case "Mac":
                        if (v >= 0 && v < 3)
                            mac = v;
                        break;
                    case "Delay":
                        if (v >= 5 && v <= 60)
                            delay = v;
                        break;
                    case "LocalOnly": localOnly = v == 1; break; case "Auto":
                        auto = v == 1;
                        break;
                    case "Fallback":
                        backup = v == 1;
                        break;
                    case "Wake":
                        wake = v == 1;
                        break;
                }
            }
        }
        catch (Exception e)
        {
            auto = false;
            Log(e.Message);
        }
    }

    static int candidate = -2, tries;
    static long due, last, check;
    static volatile bool resume;
    static NotifyIcon tray;
    static Icon appIcon;
    static Form form;
    static Label status;
    static string Name(int n)
    {
        return n < 0 ? "Waiting for USB devices" : (n == 1 ? "This machine  /  " : "Other device (inferred)  /  ") + ports[n == 1 ? pc : mac];
    }

    static void Cancel()
    {
        tries = 4;
        check = 0;
        accepted.Clear();
    }

    static void Sync()
    {
        Cancel();
        candidate = Owner();
        last = DateTime.UtcNow.Ticks / 10000;
        due = last + (candidate == 0 ? 3500 : 1500);
        tries = 0;
        tray.Text = ProductName + " - " + Name(candidate);
        if (status != null && !status.IsDisposed)
            status.Text = Name(candidate);
    }

    static void Tick()
    {
        if (previewing) return;
        long now = DateTime.UtcNow.Ticks / 10000;
        int owner = Owner();
        bool power = resume || now - last > 15000;
        resume = false;
        last = now;
        if (owner != candidate || (wake && power))
        {
            Sync();
            if (!auto)
                Cancel();
            return;
        }

        if (owner < 0 || (localOnly && owner == 0) || now < due)
            return;
        int input = codes[owner == 1 ? pc : mac];
        if (check > 0 && now >= check)
        {
            Screens(input, true);
            Cancel();
            return;
        }

        if (tries >= 4)
            return;
        tries++;
        Log(Name(owner) + " attempt " + tries);
        bool watch = owner == 0 && backup && SparePort(pc, mac) >= 0;
        if (Screens(input) >= expected || (watch && accepted.Count >= expected))
            tries = 4;
        if (watch && accepted.Count > 0 && check == 0)
            check = now + delay * 1000;
        due = now + 3000 * tries;
        if (check > 0)
            due = Math.Min(due, check);
    }

    // Only reserve Escape while the user is trying a new input.
    sealed class InputPrompt : Form
    {
        [DllImport("user32.dll")]
        static extern bool RegisterHotKey(IntPtr window, int id, uint modifiers, uint key);
        [DllImport("user32.dll")]
        static extern bool UnregisterHotKey(IntPtr window, int id);

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312 && m.WParam.ToInt32() == 1)
            {
                DialogResult = DialogResult.Cancel;
                return;
            }
            base.WndProc(ref m);
        }

        public bool Confirm(Form owner)
        {
            Text = "Keep this input?";
            StartPosition = FormStartPosition.CenterParent;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            Font = owner.Font;
            Icon = owner.Icon;
            ClientSize = new Size(410, 146);
            var message = Add(this, new Label(), "", 18, 16, 378, 70);
            CancelButton = Add(this, new Button { DialogResult = DialogResult.Cancel },
                "Restore (Esc)", 110, 96, 138, 34);
            Add(this, new Button { DialogResult = DialogResult.OK }, "Keep input", 256, 96, 136, 34);
            using (var timer = new System.Windows.Forms.Timer { Interval = 200 })
            {
                var deadline = DateTime.UtcNow.AddSeconds(15);
                Action update = delegate
                {
                    int seconds = (int)Math.Ceiling((deadline - DateTime.UtcNow).TotalSeconds);
                    if (seconds <= 0) DialogResult = DialogResult.Cancel;
                    else message.Text = "Press Esc to restore the previous inputs.\r\nRestoring automatically in " + seconds + " seconds.";
                };
                timer.Tick += delegate { update(); };
                update();
                timer.Start();
                IntPtr window = Handle;
                bool registered = RegisterHotKey(window, 1, 0x4000, (uint)Keys.Escape);
                try { return ShowDialog(owner) == DialogResult.OK; }
                finally { if (registered) UnregisterHotKey(window, 1); }
            }
        }
    }

    enum Step { Normal, Capture, Apply, Restore }
    static readonly System.Collections.Generic.Dictionary<string, uint> previous =
        new System.Collections.Generic.Dictionary<string, uint>();
    static bool previewing;

    static bool Preview(int code)
    {
        if (previewing) return false;
        previewing = true;
        Cancel();
        previous.Clear();
        bool attempted = false, keep = false;
        try
        {
            int count = Screens(code, false, Step.Capture);
            if (count < expected || previous.Count != count)
            {
                MessageBox.Show(form, "Could not read every monitor's current input. No changes made. Try again in a moment.", ProductName);
                return false;
            }
            if (previous.Values.Any(v => v != code))
            {
                attempted = true;
                if (Screens(code, false, Step.Apply) != count) return false;
                using (var prompt = new InputPrompt()) keep = prompt.Confirm(form);
                return keep;
            }
            return true;
        }
        finally
        {
            try
            {
                if (attempted && !keep)
                {
                    bool restored = false;
                    for (int i = 0; i < 4 && !restored; i++)
                    {
                        if (i > 0) Thread.Sleep(1400);
                        restored = Screens(code, false, Step.Restore, i == 0) == previous.Count;
                    }
                    if (!restored)
                        MessageBox.Show(form, "Could not verify all inputs. Use the monitor controls if needed.", ProductName);
                }
            }
            finally
            {
                previous.Clear();
                previewing = false;
                last = DateTime.UtcNow.Ticks / 10000;
            }
        }
    }


    static void Manual(int code)
    {
        Cancel();
        Screens(code);
    }

    static T Add<T>(Control parent, T c, string text, int x, int y, int w, int h)
        where T : Control
    {
        if (text.Length > 0)
            c.Text = text;
        c.SetBounds(x, y, w, h);
        parent.Controls.Add(c);
        return c;
    }

    static ComboBox Port(int x, int index)
    {
        var c = Add(form, new ComboBox(), "", x, 134, 208, 32);
        c.DropDownStyle = ComboBoxStyle.DropDownList;
        c.Items.AddRange(ports);
        c.SelectedIndex = index;
        return c;
    }

    static void Settings()
    {
        if (form != null && !form.IsDisposed)
        {
            form.WindowState = FormWindowState.Normal;
            form.Activate();
            return;
        }

        form = new Form
        {
            Text = ProductName,
            Icon = appIcon,
            StartPosition = FormStartPosition.CenterScreen,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            BackColor = Color.White,
            ForeColor = Color.FromArgb(10, 30, 62),
            Font = new Font("Segoe UI", 10),
            ClientSize = new Size(480, 524)
        };
        var head = Add(form, new Panel(), "", 0, 0, 480, 76);
        head.BackColor = Color.FromArgb(5, 21, 55);
        Add(head, new PictureBox { Image = appIcon.ToBitmap(), SizeMode = PictureBoxSizeMode.Zoom }, "", 18, 14, 48, 48);
        Add(head, new Label { Font = new Font("Segoe UI", 13, FontStyle.Bold), ForeColor = Color.White }, ProductName, 78, 9, 300, 28);
        status = Add(head, new Label { ForeColor = Color.Cyan }, Name(Owner()), 79, 38, 370, 28);
        Add(form, new Label(), "This machine", 24, 104, 206, 26);
        Add(form, new Label(), "Other device", 248, 104, 206, 26);
        var a = Port(24, pc);
        var b = Port(248, mac);
        var follow = Add(form, new CheckBox { Checked = auto }, "Follow the USB switch automatically", 24, 184, 430, 28);
        var onWake = Add(form, new CheckBox { Checked = wake }, "Sync again on wake and unlock", 24, 216, 430, 28);
        bool startup = false, canStart = true;
        try
        {
            using (var k = Registry.CurrentUser.OpenSubKey(run))
                startup = k != null && (k.GetValue(ProductName) != null || LegacyStartup(k));
        }
        catch (System.Security.SecurityException)
        {
            canStart = false;
        }

        var start = Add(form, new CheckBox { Enabled = canStart, Checked = startup }, "Start at Windows sign-in", 24, 248, 430, 28);
        var local = Add(form, new CheckBox { Checked = localOnly }, "Only switch when USB connects to this machine", 24, 277, 432, 28);
        var fb = Add(form, new CheckBox { Checked = backup }, "", 24, 311, 292, 30);
        var wait = Add(form, new NumericUpDown { Minimum = 5, Maximum = 60, Value = delay }, "", 320, 312, 65, 30);
        Add(form, new Label(), "sec", 394, 315, 60, 26);
        var hint = Add(form, new Label { ForeColor = Color.SlateGray }, "", 24, 346, 432, 1);
        hint.Height = hint.Font.Height * 2 + 6;
        Action refresh = delegate
        {
            int spare = SparePort(a.SelectedIndex, b.SelectedIndex);
            fb.Enabled = !local.Checked && spare >= 0;
            fb.Text = spare < 0 ? "Input fallback unavailable"
                : "If " + ports[b.SelectedIndex] + " changes, try " + ports[spare] + " after";
            hint.Text = spare < 0 ? "Choose different inputs for the two devices to enable fallback."
                : "Checks once. If " + ports[b.SelectedIndex] + " stays selected with a blank screen, use the " + ports[spare] + " tray shortcut.";
            wait.Enabled = fb.Enabled && fb.Checked;
            onWake.Enabled = follow.Checked;
        };
        local.CheckedChanged += delegate { refresh(); };
        a.SelectedIndexChanged += delegate { refresh(); };
        b.SelectedIndexChanged += delegate
        {
            refresh();
        };
        fb.CheckedChanged += delegate
        {
            refresh();
        };
        follow.CheckedChanged += delegate
        {
            refresh();
        };
        refresh();
        var previewTitle = Add(form, new Label(), "Preview input (Esc to restore)", 24, hint.Bottom + 16, 432, 1);
        previewTitle.Height = previewTitle.PreferredHeight;
        int inputTop = previewTitle.Bottom + 8;
        int footerTop = inputTop + 32 + 22;
        form.ClientSize = new Size(form.ClientSize.Width, footerTop + 34 + 16);
        for (int i = 0; i < 3; i++)
        {
            int code = codes[i];
            Add(form, new Button(), ports[i], 24 + 148 * i, inputTop, 136, 32).Click += delegate
            {
                Preview(code);
            };
        }

        Add(form, new Button(), "Cancel", 220, footerTop, 98, 34).Click += delegate
        {
            form.Close();
        };
        Add(form, new Button(), "Devices...", 24, footerTop, 110, 34).Click += delegate
        {
            Hardware();
        };
        var save = Add(form, new Button { BackColor = head.BackColor, ForeColor = Color.White, FlatStyle = FlatStyle.Flat }, "Save", 328, footerTop, 128, 34);
        save.Click += delegate
        {
            try
            {
                int owner = Owner();
                if (follow.Checked && (owner == 1 || (owner == 0 && !local.Checked)))
                {
                    int selected = owner == 1 ? a.SelectedIndex : b.SelectedIndex;
                    if (selected != (owner == 1 ? pc : mac) && !Preview(codes[selected])) return;
                }
                if (start.Checked || startup)
                {
                    using (var k = Registry.CurrentUser.CreateSubKey(run))
                    {
                        if (start.Checked)
                            k.SetValue(ProductName, "\"" + Application.ExecutablePath + "\"");
                        else
                            k.DeleteValue(ProductName, false);
                        if (LegacyStartup(k)) k.DeleteValue(LegacyName, false);
                    }
                }

                File.WriteAllLines(prefs, new[] { "PC=" + a.SelectedIndex, "Mac=" + b.SelectedIndex, "LocalOnly=" + Convert.ToInt32(local.Checked), "Auto=" + Convert.ToInt32(follow.Checked), "Wake=" + Convert.ToInt32(onWake.Checked), "Fallback=" + Convert.ToInt32(fb.Checked), "Delay=" + wait.Value });
                Load();
                form.Close();
                Sync();
                if (!auto)
                    Cancel();
            }
            catch (Exception e)
            {
                MessageBox.Show(e.Message, "Could not save settings");
            }
        };
        form.Show();
    }

    [STAThread]
    static void Main(string[] args)
    {
        Load();
        if (args.Length > 0)
        {
            if (args[0] == "test")
            {
                int result = Screens(-2);
                MessageBox.Show(result == 2 ? "Verified HDMI 1 and return to DisplayPort." : result == 1 ? "DisplayPort confirmed. HDMI 1 could not be verified. See Switch.log." : "Test incomplete. Select DisplayPort manually if needed. See Switch.log.", ProductName);
            }

            if (args[0] == "probe")
            {
                Log(Name(Owner()));
                Screens(-1);
            }

            if (args[0] == "this" || args[0] == "pc")
                Screens(codes[pc]);
            if (args[0] == "other" || args[0] == "mac")
                Screens(codes[mac]);
            return;
        }

        bool first;
        // Share the lock with earlier versions to prevent competing monitor commands.
        using (var mutex = new Mutex(true, "DeskSwitch.AUS2722", out first))
        {
            if (!first)
                return;
            MigrateStartup();
            Application.EnableVisualStyles();
            using (appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
            using (var stream = typeof(Switch).Assembly.GetManifestResourceStream("Tray.ico"))
            using (var trayIcon = new Icon(stream, SystemInformation.SmallIconSize))
            using (tray = new NotifyIcon())
            {
                tray.Icon = trayIcon;
                var menu = new ContextMenuStrip();
                menu.Items.Add("Settings...", null, delegate
                {
                    Settings();
                });
                tray.DoubleClick += delegate
                {
                    Settings();
                };
                menu.Items.Add("Sync with USB now", null, delegate
                {
                    Sync();
                }).ToolTipText = "Reapply the input assigned to the current USB owner.";
                menu.Items.Add(new ToolStripSeparator());
                for (int i = 0; i < 3; i++)
                {
                    int code = codes[i];
                    menu.Items.Add("Select " + ports[i], null, delegate
                    {
                        Manual(code);
                    });
                }

                menu.Items.Add(new ToolStripSeparator());
                menu.Items.Add("Exit", null, delegate
                {
                    Application.Exit();
                });
                tray.ContextMenuStrip = menu;
                tray.Visible = true;
                SystemEvents.PowerModeChanged += delegate (object sender, PowerModeChangedEventArgs e)
                {
                    if (e.Mode == PowerModes.Resume)
                        resume = true;
                };
                SystemEvents.SessionSwitch += delegate (object sender, SessionSwitchEventArgs e)
                {
                    if (e.Reason == SessionSwitchReason.SessionUnlock)
                        resume = true;
                };
                var timer = new System.Windows.Forms.Timer();
                timer.Interval = 500;
                timer.Tick += delegate
                {
                    Tick();
                };
                timer.Start();
                Application.Run();
            }
        }
    }
}
