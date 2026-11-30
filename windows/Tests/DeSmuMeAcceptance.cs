using System;using System.Diagnostics;using System.Drawing;using System.IO;using System.Runtime.InteropServices;using System.Threading;using System.Windows.Forms;using EmulatorHub;
// Optional native check against a locally installed emulator. No games or emulator binaries are committed.
class DeSmuMeAcceptance
{
    [StructLayout(LayoutKind.Sequential)]struct Rect{public int Left,Top,Right,Bottom;}
    [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr hwnd,out Rect rect);
    [DllImport("user32.dll")]static extern IntPtr GetMenu(IntPtr hwnd);
    [DllImport("user32.dll")]static extern int GetMenuItemCount(IntPtr menu);
    [DllImport("user32.dll")]static extern bool GetMenuItemRect(IntPtr hwnd,IntPtr menu,uint item,out Rect rect);
    [DllImport("user32.dll")]static extern bool PostMessage(IntPtr hwnd,uint message,IntPtr wparam,IntPtr lparam);
    delegate bool ChildCallback(IntPtr hwnd,IntPtr parameter);
    [DllImport("user32.dll")]static extern bool EnumChildWindows(IntPtr hwnd,ChildCallback callback,IntPtr parameter);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassName(IntPtr hwnd,System.Text.StringBuilder value,int size);
    static void Pump(int milliseconds){var watch=Stopwatch.StartNew();while(watch.ElapsedMilliseconds<milliseconds){Application.DoEvents();Thread.Sleep(10);}}
    static void Check(bool ok,string message){if(!ok)throw new Exception(message);Console.WriteLine("PASS: "+message);}
    [STAThread]static int Main(string[] args)
    {
        if(args.Length!=1)return 2;
        Process emulator=null;IntPtr hwnd=IntPtr.Zero;
        try
        {
            Application.EnableVisualStyles();
            emulator=Process.Start(new ProcessStartInfo(args[0]){WorkingDirectory=Path.GetDirectoryName(args[0]),UseShellExecute=false});
            var watch=Stopwatch.StartNew();
            while(hwnd==IntPtr.Zero&&watch.ElapsedMilliseconds<10000){emulator.Refresh();hwnd=emulator.MainWindowHandle;Pump(50);}
            Check(hwnd!=IntPtr.Zero,"DeSmuME 0.9.13 opens without loading a game");
            EnumChildWindows(hwnd,delegate(IntPtr child,IntPtr unused){var name=new System.Text.StringBuilder(256);GetClassName(child,name,name.Capacity);Rect bounds;GetWindowRect(child,out bounds);Console.WriteLine("Child class="+name+" size="+(bounds.Right-bounds.Left)+"x"+(bounds.Bottom-bounds.Top));return true;},IntPtr.Zero);
            using(var form=new Form{Text="FishBowl native fit acceptance",ShowInTaskbar=false,StartPosition=FormStartPosition.Manual,Location=Screen.PrimaryScreen.Bounds.Location,AutoScaleMode=AutoScaleMode.None})
            using(var host=new PlayWindowHost{PreserveRendererWindow=true,MaintainViewportBounds=true})
            {
                form.Controls.Add(host);
                form.Controls.Add(new Panel{Dock=DockStyle.Top,Height=180});
                form.Controls.Add(new Panel{Dock=DockStyle.Bottom,Height=44});
                form.Show();Pump(100);
                Check(host.AttachWindow(hwnd,emulator.Id,emulator.StartTime.ToUniversalTime().Ticks),"real DeSmuME renderer attaches");
                Check(host.KeepAspectRatio,"DeSmuME automatically preserves its initial screen layout proportions");
                host.ConfigureView(new PlayViewSettings{ShowControls=true});
                foreach(var size in new[]{new Size(1280,720),new Size(1920,1080),new Size(1024,768)})
                {
                    form.FormBorderStyle=FormBorderStyle.None;form.ClientSize=size;
                    Pump(500);
                    // Resizing again settles a native menu that wraps to a second row.
                    host.Width=Math.Max(1,host.Width-1);form.PerformLayout();Pump(100);
                    Rect area,actual;GetWindowRect(host.Handle,out area);GetWindowRect(hwnd,out actual);
                    Console.WriteLine("Geometry "+size+": host="+area.Left+","+area.Top+","+(area.Right-area.Left)+","+(area.Bottom-area.Top)+" emulator="+actual.Left+","+actual.Top+","+(actual.Right-actual.Left)+","+(actual.Bottom-actual.Top));
                    Check(actual.Left>=area.Left-1&&actual.Top>=area.Top-1&&actual.Right<=area.Right+1&&actual.Bottom<=area.Bottom+1,"complete emulator window fits fullscreen viewport "+size);
                    var menu=GetMenu(hwnd);Check(menu!=IntPtr.Zero,"native emulator menu remains attached");
                    for(uint item=0;item<GetMenuItemCount(menu);item++)
                    {
                        Rect menuItem;
                        Check(GetMenuItemRect(hwnd,menu,item,out menuItem)&&menuItem.Left>=actual.Left&&menuItem.Right<=actual.Right&&menuItem.Top>=actual.Top&&menuItem.Bottom<=actual.Bottom,"native top menu item "+item+" is fully visible at "+size);
                    }
                }
                Check(host.TryDetach(),"detach restores the emulator's own window");
            }
            PostMessage(hwnd,0x10,IntPtr.Zero,IntPtr.Zero);
            Check(emulator.WaitForExit(5000),"test emulator closes normally without a running game");return 0;
        }
        catch(Exception ex){Console.Error.WriteLine(ex);return 1;}
        finally{if(emulator!=null){if(!emulator.HasExited){PostMessage(hwnd,0x10,IntPtr.Zero,IntPtr.Zero);if(!emulator.WaitForExit(2000))emulator.Kill();}emulator.Dispose();}}
    }
}
