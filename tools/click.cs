using System;
using System.Runtime.InteropServices;
class Click {
  [StructLayout(LayoutKind.Sequential)] struct POINT { public int X; public int Y; }
  [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr v);
  [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] static extern void mouse_event(uint f, uint dx, uint dy, uint d, IntPtr e);
  [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
  static void Main(string[] a) {
    SetProcessDpiAwarenessContext(new IntPtr(-4));
    int x=int.Parse(a[0]), y=int.Parse(a[1]);
    string mode = a.Length>2 ? a[2] : "l";
    POINT old; GetCursorPos(out old);
    SetCursorPos(x,y); System.Threading.Thread.Sleep(150);
    POINT now; GetCursorPos(out now);
    Console.WriteLine("moved to " + now.X + "," + now.Y + " mode=" + mode);
    if (mode=="r") { mouse_event(0x0008,0,0,0,IntPtr.Zero); System.Threading.Thread.Sleep(40); mouse_event(0x0010,0,0,0,IntPtr.Zero); }
    else if (mode=="d") {
      for (int i=0;i<2;i++) {
        mouse_event(0x0002,0,0,0,IntPtr.Zero); System.Threading.Thread.Sleep(30);
        mouse_event(0x0004,0,0,0,IntPtr.Zero);
        if (i==0) System.Threading.Thread.Sleep(80);
      }
    }
    else { mouse_event(0x0002,0,0,0,IntPtr.Zero); System.Threading.Thread.Sleep(40); mouse_event(0x0004,0,0,0,IntPtr.Zero); }
    if (a.Length>3) { System.Threading.Thread.Sleep(400); SetCursorPos(old.X, old.Y); }
  }
}
