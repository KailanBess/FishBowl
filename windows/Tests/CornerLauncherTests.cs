using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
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
    static Image CharacterImage(IDisposable character)
    { return (Image)character.GetType().GetField("Image", Private).GetValue(character); }
    static byte[] AnimatedFixture()
    {
        using(var bytes = new MemoryStream()) using(var writer = new BinaryWriter(bytes))
        {
            writer.Write(System.Text.Encoding.ASCII.GetBytes("GIF89a"));
            writer.Write(new byte[] {1,0,1,0,128,0,0,0,0,255,255,0,0});
            for(int frame=0;frame<2;frame++)
            {
                writer.Write(new byte[] {0x21,0xf9,4,0,10,0,0,0,0x2c,0,0,0,0,1,0,1,0,0});
                writer.Write(new byte[] {2,2,(byte)(frame == 0 ? 0x44 : 0x4c),1,0});
            }
            writer.Write((byte)0x3b); return bytes.ToArray();
        }
    }
    static void DownloadCase(Form owner, string directory, string mode)
    {
        var profile = Path.Combine(directory, mode);
        var launcher = (IDisposable)Create(owner, profile, delegate { });
        var completion = new TaskCompletionSource<byte[]>();
        bool canceled = false; Exception failure = null; int stage = 0;
        Launcher.GetField("downloadCharacter", Private).SetValue(launcher,
            new Func<CancellationToken,Task<byte[]>>(delegate(CancellationToken token)
            { token.Register(delegate { canceled = true; completion.TrySetCanceled(); }); return completion.Task; }));
        using (var tick = new System.Windows.Forms.Timer { Interval = 30 })
        {
            var started = System.Diagnostics.Stopwatch.StartNew();
            tick.Tick += delegate
            {
                var dialog = Application.OpenForms.Cast<Form>().FirstOrDefault(f => f.Text == "Launcher fixture · Corner launcher");
                if (dialog == null) return;
                try
                {
                    var buttons = dialog.Controls.OfType<FlowLayoutPanel>().Single().Controls.OfType<Button>().ToArray();
                    var apply = buttons.Single(b => b.Text == "Apply");
                    if (stage == 0)
                    {
                        stage = 1;
                        buttons.Single(b => b.Text == "Get Dragon Quest Monsters slime GIF").PerformClick();
                        Check(!apply.Enabled && !buttons.Single(b => b.Text == "Use app icon").Enabled,
                            "pending download prevents saving the previous choice or replacing its selection: " + mode);
                        if (mode == "cancel") { dialog.Close(); return; }
                        if (mode == "failure") completion.SetException(new IOException("Fixture download failure"));
                        else using (var image = new Bitmap(16,16)) using (var bytes = new MemoryStream())
                        { image.Save(bytes,ImageFormat.Png); completion.SetResult(bytes.ToArray()); }
                    }
                    else if (apply.Enabled)
                    {
                        Check(buttons.Single(b => b.Text == "Use app icon").Enabled, "download completion restores the choice controls: " + mode);
                        apply.PerformClick();
                    }
                    if (started.ElapsedMilliseconds > 5000) throw new Exception("Download dialog fixture timed out.");
                }
                catch(Exception ex) { failure = ex; dialog.Close(); }
            };
            tick.Start();
            try { Launcher.GetMethod("Edit", Private).Invoke(launcher, new object[0]); }
            finally { tick.Stop(); launcher.Dispose(); }
        }
        if (failure != null) throw failure;
        Application.DoEvents();
        var path = Path.Combine(profile,"corner-launcher.json");
        if (mode == "cancel") Check(canceled && !File.Exists(path) && !Directory.Exists(Path.Combine(profile,"LauncherCharacters")), "closing picker cancels its download without publishing preferences or importing an image");
        else
        {
            var record = new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<System.Collections.Generic.Dictionary<string,object>>(File.ReadAllText(path));
            var sprite = (string)record["Sprite"];
            Check(mode == "success" ? !string.IsNullOrEmpty(sprite) && File.Exists(sprite) : string.IsNullOrEmpty(sprite),
                "Apply uses completed image data and preserves the prior choice on failure: " + mode);
        }
    }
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
                foreach (var invalid in new[] { "broken", "{\"Version\":99,\"Enabled\":true}", "{\"Version\":1,\"Enabled\":\"yes\"}",
                    "{\"Version\":1.4,\"Enabled\":true}", "{\"Version\":\"1\",\"Enabled\":true}", "{\"Version\":true,\"Enabled\":true}" })
                {
                    File.WriteAllText(path, invalid); launcher = (IDisposable)Create(owner, directory, delegate { });
                    Check(Bubble == null && File.ReadAllText(path) == invalid, "unreadable or unsupported preference is preserved and never enabled"); launcher.Dispose();
                }
                owner.WindowState = FormWindowState.Normal;
                DownloadCase(owner, directory, "success"); DownloadCase(owner, directory, "failure"); DownloadCase(owner, directory, "cancel");
                File.Delete(path); launcher = (IDisposable)Create(owner, directory, delegate { }); Save(launcher, true);
                owner.Close(); Application.DoEvents(); Check(Bubble == null, "closing app disposes launcher"); launcher.Dispose();
            }
            var decode = Launcher.GetMethod("Decode", BindingFlags.Static | BindingFlags.NonPublic);
            using (var image = new Bitmap(32,32)) using (var bytes = new MemoryStream())
            {
                image.Save(bytes, ImageFormat.Png);
                using (var decoded = (IDisposable)decode.Invoke(null, new object[] { bytes.ToArray() })) Check(CharacterImage(decoded).Size == image.Size, "PNG character owns its input stream until disposed");
            }
            using(var source = new MemoryStream(AnimatedFixture())) using(var original = Image.FromStream(source))
            { original.SelectActiveFrame(FrameDimension.Time,1); using(var frame = new Bitmap(original)) Check(frame.GetPixel(0,0).R==255,"generated GIF fixture contains a decodable second frame"); }
            using(var character = (IDisposable)decode.Invoke(null,new object[]{AnimatedFixture()}))
            {
                var animation = CharacterImage(character);
                Check(animation.GetFrameCount(FrameDimension.Time)==2 && ImageAnimator.CanAnimate(animation), "GIF character retains its animation after import returns");
                animation.SelectActiveFrame(FrameDimension.Time,1);
                using(var frame = new Bitmap(animation)) Check(frame.GetPixel(0,0).R==255 && frame.GetPixel(0,0).B==0, "later animation frames remain decodable after import");
            }
            bool refused = false; try { decode.Invoke(null,new object[]{new byte[4 * 1024 * 1024 + 1]}); } catch(TargetInvocationException ex) { refused=ex.InnerException is InvalidDataException; }
            Check(refused,"oversize character is refused before decoding");
            Console.WriteLine("PASS: " + checks + " corner launcher lifecycle, preferences and image checks."); return 0;
        }
        catch(Exception ex) { Console.Error.WriteLine(ex); return 1; }
        finally { Directory.Delete(directory,true); }
    }
}
