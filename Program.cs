using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ColorClicker;

internal static class Program
{
    [DllImport("user32.dll")]
    private static extern bool SetProcessDpiAwarenessContext(IntPtr value);

    private static readonly IntPtr DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2 = new(-4);

    [DllImport("user32.dll")]
    private static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint nInputs, INPUT[] pInputs, int cbSize);

    private const uint INPUT_MOUSE = 0;
    private const uint MOUSEEVENTF_MOVE = 0x0001;
    private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
    private const uint MOUSEEVENTF_LEFTUP = 0x0004;
    private const uint MOUSEEVENTF_ABSOLUTE = 0x8000;
    private const uint MOUSEEVENTF_VIRTUALDESK = 0x4000;

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint type;
        public MOUSEINPUT mi;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public UIntPtr dwExtraInfo;
    }

    private static int Main(string[] args)
    {
        SetProcessDpiAwarenessContext(DPI_AWARENESS_CONTEXT_PER_MONITOR_AWARE_V2);

        byte targetR = 166, targetG = 202, targetB = 76;
        int tolerance = 13; // ~5% of 0-255 per channel
        int intervalMs = 5000;
        Rectangle region = Rectangle.FromLTRB(200, 500, 2500, 1200);

        foreach (string arg in args)
        {
            string a = arg.StartsWith("--") ? arg[2..] : arg;
            int eq = a.IndexOf('=');
            if (eq < 0) continue;
            string key = a[..eq].ToLowerInvariant();
            string val = a[(eq + 1)..];
            switch (key)
            {
                case "color":
                    string[] parts = val.Split(',');
                    if (parts.Length == 3
                        && byte.TryParse(parts[0], out byte r)
                        && byte.TryParse(parts[1], out byte g)
                        && byte.TryParse(parts[2], out byte b))
                    {
                        targetR = r; targetG = g; targetB = b;
                    }
                    break;
                case "tolerance":
                    int.TryParse(val, out tolerance);
                    break;
                case "interval":
                    if (int.TryParse(val, out int iv)) intervalMs = iv;
                    break;
                case "region":
                    string[] rp = val.Split(',');
                    if (rp.Length == 4
                        && int.TryParse(rp[0], out int l) && int.TryParse(rp[1], out int t)
                        && int.TryParse(rp[2], out int rr) && int.TryParse(rp[3], out int bb))
                    {
                        region = Rectangle.FromLTRB(
                            Math.Min(l, rr), Math.Min(t, bb), Math.Max(l, rr), Math.Max(t, bb));
                    }
                    break;
            }
        }

        Console.WriteLine($"ColorClicker — looking for RGB ({targetR}, {targetG}, {targetB}), tolerance {tolerance}, every {intervalMs} ms.");
        Console.WriteLine($"Scan region: ({region.Left}, {region.Top}) to ({region.Right}, {region.Bottom}).");
        Console.WriteLine("Press Ctrl+C to stop.");

        while (true)
        {
            Point? hit = FindPixel(region, targetR, targetG, targetB, tolerance);
            if (hit is Point p)
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Found at ({p.X}, {p.Y}) — clicking.");
                Click(p.X, p.Y);
            }
            else
            {
                Console.WriteLine($"[{DateTime.Now:HH:mm:ss}] Not found on screen.");
            }

            Thread.Sleep(intervalMs);
        }
    }

    private static unsafe Point? FindPixel(Rectangle bounds, byte tr, byte tg, byte tb, int tol)
    {
        using Bitmap bmp = new(bounds.Width, bounds.Height, PixelFormat.Format32bppArgb);
        using (Graphics gfx = Graphics.FromImage(bmp))
        {
            gfx.CopyFromScreen(bounds.Left, bounds.Top, 0, 0, bounds.Size, CopyPixelOperation.SourceCopy);
        }

        BitmapData data = bmp.LockBits(
            new Rectangle(0, 0, bmp.Width, bmp.Height),
            ImageLockMode.ReadOnly,
            PixelFormat.Format32bppArgb);

        try
        {
            byte* basePtr = (byte*)data.Scan0;
            for (int y = 0; y < bmp.Height; y++)
            {
                byte* row = basePtr + (long)y * data.Stride;
                for (int x = 0; x < bmp.Width; x++)
                {
                    byte* px = row + x * 4; // BGRA
                    byte b = px[0], g = px[1], r = px[2];
                    if (tol == 0
                        ? (r == tr && g == tg && b == tb)
                        : (Math.Abs(r - tr) <= tol && Math.Abs(g - tg) <= tol && Math.Abs(b - tb) <= tol))
                    {
                        return new Point(bounds.Left + x, bounds.Top + y);
                    }
                }
            }
        }
        finally
        {
            bmp.UnlockBits(data);
        }

        return null;
    }

    private static void Click(int x, int y)
    {
        SetCursorPos(x, y);
        Thread.Sleep(40);

        Rectangle vs = SystemInformation.VirtualScreen;
        int ax = (int)((x - vs.Left) * 65535.0 / (vs.Width - 1));
        int ay = (int)((y - vs.Top) * 65535.0 / (vs.Height - 1));

        INPUT[] inputs =
        {
            MouseInput(ax, ay, MOUSEEVENTF_MOVE | MOUSEEVENTF_ABSOLUTE | MOUSEEVENTF_VIRTUALDESK),
            MouseInput(ax, ay, MOUSEEVENTF_LEFTDOWN | MOUSEEVENTF_ABSOLUTE | MOUSEEVENTF_VIRTUALDESK),
            MouseInput(ax, ay, MOUSEEVENTF_LEFTUP | MOUSEEVENTF_ABSOLUTE | MOUSEEVENTF_VIRTUALDESK),
        };

        uint sent = SendInput((uint)inputs.Length, inputs, Marshal.SizeOf<INPUT>());
        if (sent != inputs.Length)
        {
            Console.WriteLine($"  (warning: SendInput sent {sent}/{inputs.Length}, error {Marshal.GetLastWin32Error()})");
        }
    }

    private static INPUT MouseInput(int ax, int ay, uint flags) => new()
    {
        type = INPUT_MOUSE,
        mi = new MOUSEINPUT { dx = ax, dy = ay, dwFlags = flags },
    };
}
