using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
class Cap {
  [DllImport("user32.dll")] static extern bool SetProcessDpiAwarenessContext(IntPtr v);
  static void Main(string[] a) {
    SetProcessDpiAwarenessContext(new IntPtr(-4));
    int x=int.Parse(a[0]), y=int.Parse(a[1]), w=int.Parse(a[2]), h=int.Parse(a[3]);
    using (var bmp = new Bitmap(w,h))
    {
      using (var g = Graphics.FromImage(bmp)) { g.CopyFromScreen(x,y,0,0,new Size(w,h)); }
      bmp.Save(a[4], ImageFormat.Png);
    }
    Console.WriteLine("ok " + w + "x" + h);
  }
}
