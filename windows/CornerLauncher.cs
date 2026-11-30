using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace AquariumDesktop
{
    // C# 5 so the Windows FishBowl build and independent .NET Framework apps can share it.
    internal sealed class CornerLauncher : IDisposable
    {
        internal const string SlimeSource = "https://dragonquest.fandom.com/wiki/File:DQERDTRI_HD2D_-_Slime_idle.gif";
        private const string SlimeGif = "https://static.wikia.nocookie.net/dragonquest/images/1/1b/DQERDTRI_HD2D_-_Slime_idle.gif/revision/latest?cb=20251114002556&format=original";
        private readonly Form owner;
        private readonly Action open;
        private readonly string path;
        private readonly int slot;
        private readonly bool sprites;
        private readonly string appName;
        private Dictionary<string, object> options;
        private string revision;
        private string warning;
        private Form bubble;
        private Image image;
        private CharacterImage character;
        private bool disposed;
        private Func<CancellationToken, Task<byte[]>> downloadCharacter = delegate(CancellationToken token)
        { return Task.Run(delegate { return DownloadSlime(token); }, token); };

        internal CornerLauncher(Form owner, string profile, int slot, bool sprites, Action open)
        {
            this.owner = owner; this.open = open; this.slot = slot; this.sprites = sprites;
            appName = string.IsNullOrEmpty(owner.AccessibleName) ? owner.GetType().Assembly.GetName().Name : owner.AccessibleName;
            path = Path.Combine(profile, "corner-launcher.json");
            try
            {
                if (File.Exists(path) && new FileInfo(path).Length > 16384) throw new InvalidDataException("Settings are too large.");
                revision = File.Exists(path) ? File.ReadAllText(path) : null;
                if (revision != null && revision.Length > 16384) throw new InvalidDataException("Settings are too large.");
                options = revision == null ? new Dictionary<string, object>() : new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(revision);
                if (options == null || options.ContainsKey("Version") && (!(options["Version"] is int) || (int)options["Version"] != 1))
                    throw new InvalidDataException("Settings version is unsupported.");
                foreach (var key in new[] { "Enabled", "Animate" })
                    if (options.ContainsKey(key) && !(options[key] is bool)) throw new InvalidDataException("Invalid launcher preference.");
                if (options.ContainsKey("Sprite") && !(options["Sprite"] is string)) throw new InvalidDataException("Invalid character preference.");
                if (Flag("Enabled", false)) Refresh();
            }
            catch (Exception ex) { warning = "Corner launcher settings were preserved: " + ex.Message; }
            owner.FormClosed += delegate { Dispose(); };
            owner.Disposed += delegate { Dispose(); };
            owner.LocationChanged += OwnerMoved; owner.Resize += OwnerMoved;
            Microsoft.Win32.SystemEvents.DisplaySettingsChanged += DisplayChanged;
        }

        private bool Flag(string key, bool fallback) { object value; return options != null && options.TryGetValue(key, out value) && value is bool ? (bool)value : fallback; }
        private string Sprite { get { object value; return options != null && options.TryGetValue("Sprite", out value) ? value as string : null; } }
        private void Save(bool enabled, bool animate, string sprite)
        {
            if (warning != null) throw new IOException(warning);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (var writer = new FileStream(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
            {
                string current = File.Exists(path) ? File.ReadAllText(path) : null;
                if (current != revision) throw new IOException("Preferences changed. Reopen the app before saving.");
                var next = new Dictionary<string, object>(options);
                next["Version"] = 1; next["Enabled"] = enabled; next["Animate"] = animate; next["Sprite"] = sprite ?? "";
                var json = new JavaScriptSerializer().Serialize(next);
                var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.WriteAllText(temporary, json);
                    if (File.Exists(path)) File.Replace(temporary, path, null); else File.Move(temporary, path);
                    options = next; revision = json;
                }
                finally { if (File.Exists(temporary)) File.Delete(temporary); }
            }
            Refresh();
        }

        internal void Edit()
        {
            using (var downloadLifetime = new CancellationTokenSource())
            using (var dialog = new Form { Text = appName + " · Corner launcher", Size = new Size(600, 430),
                MinimumSize = new Size(500, 400), StartPosition = FormStartPosition.CenterParent, AutoScaleMode = AutoScaleMode.Dpi })
            {
                var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(18) };
                dialog.Controls.Add(panel);
                var enabled = new CheckBox { Text = "Show a small app icon in the desktop corner", AutoSize = true, Checked = Flag("Enabled", false) };
                var animate = new CheckBox { Text = "Animate character GIFs", AutoSize = true, Checked = Flag("Animate", true), Visible = sprites };
                string selected = Sprite;
                panel.Controls.Add(enabled);
                panel.Controls.Add(new Label { Text = "Click the icon to restore the app. It stays available while minimized. Closing the app closes its icon.", AutoSize = true, MaximumSize = new Size(500, 0) });
                panel.Controls.Add(animate);
                var status = new Label { Text = warning ?? (string.IsNullOrEmpty(selected) ? "Appearance: app icon" : "Appearance: custom character"), AutoSize = true, MaximumSize = new Size(500, 0) };
                panel.Controls.Add(status);
                var apply = new Button { Text = "Apply", AutoSize = true, Enabled = warning == null };
                if (sprites)
                {
                    var appIcon = new Button { Text = "Use app icon", AutoSize = true };
                    appIcon.Click += delegate { selected = ""; status.Text = "Appearance: app icon"; };
                    panel.Controls.Add(appIcon);
                    var custom = new Button { Text = "Choose character PNG or GIF…", AutoSize = true };
                    custom.Click += delegate
                    {
                        using (var picker = new OpenFileDialog { Filter = "Character images|*.png;*.gif", CheckFileExists = true })
                            if (picker.ShowDialog(dialog) == DialogResult.OK)
                                try { selected = Import(ReadImage(picker.FileName)); status.Text = "Appearance: custom character"; }
                                catch (Exception ex) { status.Text = "Character was not selected: " + ex.Message; }
                    };
                    panel.Controls.Add(custom);
                    var slime = new Button { Text = "Get Dragon Quest slime GIF", AutoSize = true };
                    slime.Click += async delegate
                    {
                        slime.Enabled = custom.Enabled = appIcon.Enabled = apply.Enabled = false;
                        status.Text = "Downloading the transparent slime sprite from Dragon Quest Wiki…";
                        try
                        {
                            byte[] bytes;
                            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(downloadLifetime.Token))
                            {
                                timeout.CancelAfter(TimeSpan.FromSeconds(30));
                                bytes = await downloadCharacter(timeout.Token);
                            }
                            if (dialog.IsDisposed || disposed) return;
                            selected = Import(bytes); status.Text = "Appearance: Dragon Quest slime · Dragon Quest Wiki / Square Enix";
                        }
                        catch (OperationCanceledException) { if (!dialog.IsDisposed) status.Text = "Slime download canceled. The current appearance is unchanged."; }
                        catch (Exception ex) { if (!dialog.IsDisposed) status.Text = "Slime download failed; the current appearance is unchanged. " + ex.Message; }
                        finally { if (!dialog.IsDisposed) { slime.Enabled = custom.Enabled = appIcon.Enabled = true; apply.Enabled = warning == null; } }
                    };
                    panel.Controls.Add(slime);
                    var source = new LinkLabel { Text = "View slime GIF source and creator", AutoSize = true };
                    source.LinkClicked += delegate { System.Diagnostics.Process.Start(SlimeSource); };
                    panel.Controls.Add(source);
                }
                apply.Click += delegate
                {
                    try { Save(enabled.Checked, animate.Checked, selected); dialog.Close(); }
                    catch (Exception ex) { status.Text = "Launcher was not updated: " + ex.Message; }
                };
                panel.Controls.Add(apply);
                dialog.AcceptButton = apply;
                try { dialog.ShowDialog(owner); }
                finally { downloadLifetime.Cancel(); }
            }
        }

        private static byte[] DownloadSlime(CancellationToken token)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var request = (HttpWebRequest)WebRequest.Create(SlimeGif);
            request.Accept = "image/gif";
            request.AllowAutoRedirect = false; request.Timeout = 15000; request.ReadWriteTimeout = 15000;
            try
            {
                using (token.Register(request.Abort))
                using (var response = (HttpWebResponse)request.GetResponse())
                using (var input = response.GetResponseStream())
                using (var buffer = new MemoryStream())
                {
                    if (response.StatusCode != HttpStatusCode.OK) throw new IOException("The GIF source did not return an image.");
                    byte[] chunk = new byte[8192]; int count;
                    while ((count = input.Read(chunk, 0, chunk.Length)) != 0)
                    { if (buffer.Length + count > 4 * 1024 * 1024) throw new IOException("Character images must be 4 MB or smaller."); buffer.Write(chunk, 0, count); }
                    return buffer.ToArray();
                }
            }
            catch (WebException) { token.ThrowIfCancellationRequested(); throw; }
        }

        internal sealed class CharacterImage : IDisposable
        {
            internal readonly Image Image;
            private readonly Stream source;
            internal CharacterImage(Image image, Stream source) { Image = image; this.source = source; }
            public void Dispose() { Image.Dispose(); source.Dispose(); }
        }

        internal static CharacterImage Decode(byte[] bytes)
        {
            if (bytes.Length > 4 * 1024 * 1024) throw new InvalidDataException("Character images must be 4 MB or smaller.");
            var stream = new MemoryStream(bytes, false);
            Image decoded = null;
            try
            {
                decoded = Image.FromStream(stream, false, true);
                if (!decoded.RawFormat.Equals(ImageFormat.Png) && !decoded.RawFormat.Equals(ImageFormat.Gif)) throw new InvalidDataException("Choose a PNG or GIF.");
                if (decoded.Width > 1024 || decoded.Height > 1024 || decoded.Width < 1 || decoded.Height < 1) throw new InvalidDataException("Images must fit within 1024 × 1024 pixels.");
                int frames = decoded.GetFrameCount(new FrameDimension(decoded.FrameDimensionsList[0]));
                if (frames > 300 || (long)decoded.Width * decoded.Height * frames > 32000000) throw new InvalidDataException("Animation is too large.");
                // GDI+ reads later GIF frames lazily. Keep the encoded stream alive
                // until the character is replaced or the launcher closes.
                return new CharacterImage(decoded, stream);
            }
            catch { if (decoded != null) decoded.Dispose(); stream.Dispose(); throw; }
        }

        private static byte[] ReadImage(string file)
        {
            using (var input = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (input.Length > 4 * 1024 * 1024) throw new InvalidDataException("Character images must be 4 MB or smaller.");
                using (var output = new MemoryStream()) { input.CopyTo(output); return output.ToArray(); }
            }
        }

        private string Import(byte[] bytes)
        {
            using (var check = Decode(bytes)) { }
            var directory = Path.Combine(Path.GetDirectoryName(path), "LauncherCharacters"); Directory.CreateDirectory(directory);
            var name = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".image");
            using (var output = new FileStream(name, FileMode.CreateNew, FileAccess.Write, FileShare.None)) output.Write(bytes, 0, bytes.Length);
            return name;
        }

        private void Refresh()
        {
            Hide();
            if (disposed || !Flag("Enabled", false)) return;
            if (sprites && !string.IsNullOrEmpty(Sprite))
                try
                {
                    character = Decode(ReadImage(Sprite));
                    if (Flag("Animate", true)) image = character.Image;
                    else { image = new Bitmap(character.Image); character.Dispose(); character = null; }
                }
                catch { if (character != null) character.Dispose(); character = null; image = null; }
            if (image == null) image = (owner.Icon ?? SystemIcons.Application).ToBitmap();
            bubble = new FloatingIcon { Text = "Open " + appName, AccessibleName = "Open " + appName,
                AccessibleRole = AccessibleRole.PushButton, FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false,
                TopMost = true, StartPosition = FormStartPosition.Manual, AutoScaleMode = AutoScaleMode.None,
                BackColor = Color.Fuchsia, TransparencyKey = Color.Fuchsia };
            var picture = new PictureBox { Dock = DockStyle.Fill, Image = image, SizeMode = PictureBoxSizeMode.Zoom,
                AccessibleName = bubble.AccessibleName, AccessibleRole = AccessibleRole.PushButton, TabStop = true, Cursor = Cursors.Hand };
            var menu = new ContextMenuStrip();
            var tooltip = new ToolTip(); tooltip.SetToolTip(picture, "Open " + appName);
            menu.Items.Add("Open app", null, delegate { open(); });
            menu.Items.Add("Corner launcher settings…", null, delegate { Edit(); });
            picture.ContextMenuStrip = menu;
            picture.MouseClick += delegate(object sender, MouseEventArgs e) { if (e.Button == MouseButtons.Left) open(); };
            picture.KeyDown += delegate(object sender, KeyEventArgs e) { if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { e.Handled = true; open(); } };
            bubble.Controls.Add(picture);
            bubble.Disposed += delegate { menu.Dispose(); tooltip.Dispose(); };
            Position(); bubble.Show();
        }
        private sealed class FloatingIcon : Form { protected override bool ShowWithoutActivation { get { return true; } } }
        internal static bool IsLauncher(Form form) { return form is FloatingIcon; }
        private void Position()
        {
            if (bubble == null) return;
            float scale; using (var graphics = owner.CreateGraphics()) scale = graphics.DpiX / 96f;
            int side = Math.Max(32, (int)(40 * scale)); var area = Screen.FromControl(owner).WorkingArea;
            bubble.Bounds = new Rectangle(Math.Max(area.Left, area.Right - side - (int)(12 * scale)),
                Math.Max(area.Top, area.Bottom - side - (int)((12 + slot * 48) * scale)), side, side);
        }
        private void DisplayChanged(object sender, EventArgs e)
        { if (!disposed && owner.IsHandleCreated) try { owner.BeginInvoke((Action)Position); } catch (InvalidOperationException) { } }
        private void OwnerMoved(object sender, EventArgs e) { if (!disposed) Position(); }
        private void Hide()
        {
            if (bubble != null) { bubble.Dispose(); bubble = null; }
            if (character != null) { character.Dispose(); character = null; image = null; }
            if (image != null) { image.Dispose(); image = null; }
        }
        public void Dispose() { if (disposed) return; disposed = true; owner.LocationChanged -= OwnerMoved; owner.Resize -= OwnerMoved; Microsoft.Win32.SystemEvents.DisplaySettingsChanged -= DisplayChanged; Hide(); }
    }
}
