using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

class CornerLauncherTests
{
    static int checks;
    static void Check(bool ok, string message) { checks++; if (!ok) throw new Exception(message); }
    static readonly Type Launcher = typeof(EmulatorHub.MainForm).Assembly.GetType("AquariumDesktop.CornerLauncher", true);
    static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static object Create(Form owner, string profile, Action open)
    { return Activator.CreateInstance(Launcher, Private, null, new object[] { owner, profile, 1, true, open }, null); }
    static Form Bubble { get { return Application.OpenForms.Cast<Form>().FirstOrDefault(f => f.AccessibleName == "Open Launcher fixture"); } }
    static void Save(object launcher, bool enabled)
    { Launcher.GetMethod("Save", Private).Invoke(launcher, new object[] { enabled, false, "" }); Application.DoEvents(); }
    [STAThread] static int Main()
    {
        var directory = Path.Combine(Path.GetTempPath(), "FB-Corner-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            Application.EnableVisualStyles();
            using (var owner = new Form { AccessibleName = "Launcher fixture", ShowInTaskbar = false, StartPosition = FormStartPosition.Manual, Location = new Point(-4000,-4000) })
            {
                owner.Show(); int opens = 0;
                var launcher = (IDisposable)Create(owner, directory, delegate { opens++; });
                Check(Bubble == null && !File.Exists(Path.Combine(directory, "corner-launcher.json")), "launcher is opt-in without a startup write");
                Save(launcher, true);
                Check(Bubble != null && Bubble.TopMost && !Bubble.ShowInTaskbar, "enabled launcher is an independent small topmost tool");
                owner.WindowState = FormWindowState.Minimized; Application.DoEvents();
                Check(Bubble.Visible, "minimizing owner retains launcher");
                var picture = Bubble.Controls.OfType<PictureBox>().Single();
                typeof(Control).GetMethod("OnMouseClick", Private).Invoke(picture, new object[] { new MouseEventArgs(MouseButtons.Left,1,5,5,0) });
                Check(opens == 1, "one click invokes the existing app restore callback once");
                Save(launcher, false); Check(Bubble == null, "disabling launcher disposes its window");
                launcher.Dispose();
                var path = Path.Combine(directory, "corner-launcher.json");
                File.WriteAllText(path, "{\"Version\":1,\"Enabled\":false,\"Future\":17}");
                launcher = (IDisposable)Create(owner, directory, delegate { }); Save(launcher, true);
                Check(File.ReadAllText(path).Contains("\"Future\":17"), "unknown preference fields survive an edit");
                File.WriteAllText(path, "{\"Version\":1,\"Enabled\":false}");
                bool stale = false; try { Save(launcher, false); } catch (TargetInvocationException ex) { stale = ex.InnerException is IOException; }
                Check(stale && File.ReadAllText(path) == "{\"Version\":1,\"Enabled\":false}", "conflicting preference edits preserve current bytes");
                launcher.Dispose();
                foreach (var invalid in new[] { "broken", "{\"Version\":99,\"Enabled\":true}", "{\"Version\":1,\"Enabled\":\"yes\"}" })
                {
                    File.WriteAllText(path, invalid); launcher = (IDisposable)Create(owner, directory, delegate { });
                    Check(Bubble == null && File.ReadAllText(path) == invalid, "unreadable or unsupported preference is preserved and never enabled"); launcher.Dispose();
                }
                File.Delete(path); launcher = (IDisposable)Create(owner, directory, delegate { }); Save(launcher, true);
                owner.Close(); Application.DoEvents(); Check(Bubble == null, "closing app disposes launcher"); launcher.Dispose();
            }
            var decode = Launcher.GetMethod("Decode", BindingFlags.Static | BindingFlags.NonPublic);
            using (var image = new Bitmap(32,32)) using (var bytes = new MemoryStream())
            {
                image.Save(bytes, ImageFormat.Png);
                using (var decoded = (Image)decode.Invoke(null, new object[] { bytes.ToArray() })) Check(decoded.Size == image.Size, "PNG characters decode independently from their source stream");
            }
            bool refused = false; try { decode.Invoke(null,new object[]{new byte[4 * 1024 * 1024 + 1]}); } catch(TargetInvocationException ex) { refused=ex.InnerException is InvalidDataException; }
            Check(refused,"oversize character is refused before decoding");
            Console.WriteLine("PASS: " + checks + " corner launcher lifecycle, preferences and image checks."); return 0;
        }
        catch(Exception ex) { Console.Error.WriteLine(ex); return 1; }
        finally { Directory.Delete(directory,true); }
    }
}
