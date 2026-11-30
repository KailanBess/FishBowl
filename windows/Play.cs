using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace EmulatorHub
{
    internal static class PlayNative
    {
        internal const int Style = -16, ExStyle = -20;
        internal const long Child = 0x40000000L, Popup = 0x80000000L, Caption = 0x00c00000L, ThickFrame = 0x00040000L;
        [StructLayout(LayoutKind.Sequential)] internal struct Rect { internal int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] internal struct Point { internal int X, Y; }
        [StructLayout(LayoutKind.Sequential)] internal struct Placement
        {
            internal int Length, Flags, Show;
            internal Point Minimum, Maximum;
            internal Rect Normal;
        }
        internal delegate bool EnumCallback(IntPtr window, IntPtr data);
        [DllImport("user32.dll")] internal static extern bool EnumWindows(EnumCallback callback, IntPtr data);
        [DllImport("user32.dll")] internal static extern bool IsWindow(IntPtr window);
        [DllImport("user32.dll")] internal static extern bool IsWindowVisible(IntPtr window);
        [DllImport("user32.dll")] internal static extern bool IsWindowEnabled(IntPtr window);
        [DllImport("user32.dll")] internal static extern bool IsZoomed(IntPtr window);
        [DllImport("user32.dll")] internal static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")] internal static extern IntPtr GetMenu(IntPtr window);
        [DllImport("user32.dll")] internal static extern bool SetMenu(IntPtr window, IntPtr menu);
        [DllImport("user32.dll")] internal static extern bool DrawMenuBar(IntPtr window);
        [DllImport("user32.dll")] internal static extern uint GetDpiForWindow(IntPtr window);
        [DllImport("user32.dll")] internal static extern bool PostMessage(IntPtr window, uint message, IntPtr wparam, IntPtr lparam);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetWindowText(IntPtr window,System.Text.StringBuilder text,int capacity);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)] static extern int GetClassName(IntPtr window,System.Text.StringBuilder text,int capacity);
        internal static string WindowCaption(IntPtr window) { var value=new System.Text.StringBuilder(2048);GetWindowText(window,value,value.Capacity);return value.ToString(); }
        internal static string NormalizeCaption(string text) { return new string((text??"").Normalize(System.Text.NormalizationForm.FormD).Where(c=>char.IsLetterOrDigit(c)).Select(char.ToLowerInvariant).ToArray()); }
        internal static int Rank(IntPtr window,string title) {
            var name=new System.Text.StringBuilder(256);GetClassName(window,name,name.Capacity);string kind=name.ToString();
            if(kind.IndexOf("RenderWindow",StringComparison.OrdinalIgnoreCase)>=0 || kind.IndexOf("DolphinRender",StringComparison.OrdinalIgnoreCase)>=0 || kind.IndexOf("QWindowOwnDC",StringComparison.OrdinalIgnoreCase)>=0 || kind=="SDL_app" || kind=="GLFW30") return 2;
            string preferred=NormalizeCaption(title);return preferred.Length>2&&NormalizeCaption(WindowCaption(window)).Contains(preferred)?1:0;
        }
        [DllImport("user32.dll")] internal static extern int GetWindowRgn(IntPtr window, IntPtr region);
        [DllImport("user32.dll")] internal static extern int SetWindowRgn(IntPtr window, IntPtr region, bool redraw);
        [DllImport("gdi32.dll")] internal static extern IntPtr CreateRectRgn(int left, int top, int right, int bottom);
        [DllImport("gdi32.dll")] internal static extern int CombineRgn(IntPtr destination, IntPtr first, IntPtr second, int mode);
        [DllImport("gdi32.dll")] internal static extern bool DeleteObject(IntPtr value);
        [DllImport("user32.dll")] internal static extern bool IsHungAppWindow(IntPtr window);
        [DllImport("user32.dll")] internal static extern IntPtr GetParent(IntPtr window);
        [DllImport("user32.dll")] internal static extern IntPtr GetDesktopWindow();
        [DllImport("user32.dll")] internal static extern IntPtr GetWindow(IntPtr window, uint command);
        [DllImport("user32.dll")] internal static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
        [DllImport("user32.dll", SetLastError = true)] internal static extern IntPtr SetParent(IntPtr window, IntPtr parent);
        [DllImport("kernel32.dll")] internal static extern void SetLastError(uint error);
        [DllImport("kernel32.dll", SetLastError=true)] static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
        [DllImport("kernel32.dll", CharSet=CharSet.Unicode, SetLastError=true)] static extern bool QueryFullProcessImageName(IntPtr process, uint flags, System.Text.StringBuilder path, ref uint length);
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode)]static extern uint GetLongPathName(string path,System.Text.StringBuilder result,uint capacity);
        internal static bool SameExecutable(string first,string second) {
            if(string.IsNullOrWhiteSpace(first)||string.IsNullOrWhiteSpace(second))return false;
            try { return CanonicalPath(first).Equals(CanonicalPath(second),StringComparison.OrdinalIgnoreCase); }
            catch(ArgumentException){return false;}catch(NotSupportedException){return false;}catch(PathTooLongException){return false;}
        }
        static string CanonicalPath(string path) {
            string full=Path.GetFullPath(path);var result=new System.Text.StringBuilder(32768);uint length=GetLongPathName(full,result,(uint)result.Capacity);
            return length>0&&length<result.Capacity?Path.GetFullPath(result.ToString()):full;
        }
        internal static string Executable(Process process) {
            try { var module=process.MainModule; if(module!=null && !string.IsNullOrWhiteSpace(module.FileName)) return Path.GetFullPath(module.FileName); } catch (System.ComponentModel.Win32Exception) { } catch (InvalidOperationException) { }
            IntPtr handle=OpenProcess(0x1000, false, process.Id);
            if(handle==IntPtr.Zero) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            try {
                var path=new System.Text.StringBuilder(32768); uint length=(uint)path.Capacity;
                if(!QueryFullProcessImageName(handle,0,path,ref length) || length==0) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                return Path.GetFullPath(path.ToString());
            } finally { CloseHandle(handle); }
        }
        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)] static extern IntPtr GetLong64(IntPtr window, int index);
        [DllImport("user32.dll", EntryPoint = "GetWindowLongW", SetLastError = true)] static extern int GetLong32(IntPtr window, int index);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)] static extern IntPtr SetLong64(IntPtr window, int index, IntPtr value);
        [DllImport("user32.dll", EntryPoint = "SetWindowLongW", SetLastError = true)] static extern int SetLong32(IntPtr window, int index, int value);
        [DllImport("user32.dll", SetLastError = true)] internal static extern bool SetWindowPos(IntPtr window, IntPtr after, int x, int y, int width, int height, uint flags);
        [DllImport("user32.dll")] internal static extern bool GetClientRect(IntPtr window, out Rect bounds);
        [DllImport("user32.dll")] internal static extern bool GetWindowRect(IntPtr window,out Rect bounds);
        [DllImport("user32.dll")] internal static extern bool ClientToScreen(IntPtr window,ref Point point);
        [DllImport("user32.dll")] internal static extern bool GetWindowPlacement(IntPtr window, ref Placement placement);
        [DllImport("user32.dll")] internal static extern bool SetWindowPlacement(IntPtr window, ref Placement placement);
        [DllImport("user32.dll")] internal static extern bool ShowWindow(IntPtr window, int command);
        [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr window);
        [DllImport("user32.dll")] internal static extern IntPtr SetFocus(IntPtr window);
        [DllImport("user32.dll")] internal static extern IntPtr GetFocus();
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] internal static extern bool IsChild(IntPtr parent, IntPtr child);
        [DllImport("user32.dll")] internal static extern bool AttachThreadInput(uint caller, uint target, bool attach);
        [DllImport("kernel32.dll")] internal static extern uint GetCurrentThreadId();
        [DllImport("user32.dll")] internal static extern bool ShowWindowAsync(IntPtr window, int command);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] internal static extern bool SetProp(IntPtr window, string name, IntPtr value);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] internal static extern IntPtr GetProp(IntPtr window, string name);
        [DllImport("user32.dll", CharSet=CharSet.Unicode)] internal static extern IntPtr RemoveProp(IntPtr window, string name);
        [DllImport("user32.dll")] internal static extern IntPtr GetWindowDpiAwarenessContext(IntPtr window);
        [DllImport("user32.dll")] internal static extern bool AreDpiAwarenessContextsEqual(IntPtr first, IntPtr second);
        [DllImport("user32.dll")] internal static extern IntPtr SetThreadDpiAwarenessContext(IntPtr context);
        [DllImport("user32.dll")] internal static extern int SetThreadDpiHostingBehavior(int behavior);
        internal static long GetLong(IntPtr window, int index) { return IntPtr.Size == 8 ? GetLong64(window, index).ToInt64() : (long)(uint)GetLong32(window, index); }
        internal static bool PutLong(IntPtr window, int index, long value)
        {
            SetLastError(0);
            long previous=IntPtr.Size==8 ? SetLong64(window,index,new IntPtr(value)).ToInt64() : SetLong32(window,index,unchecked((int)value));
            return previous!=0 || Marshal.GetLastWin32Error()==0;
        }
        internal static bool Matches(IntPtr window, int pid, long started)
        {
            if (!IsWindow(window)) return false;
            uint actual; GetWindowThreadProcessId(window, out actual);
            if (actual != pid || pid == Process.GetCurrentProcess().Id) return false;
            try { using (var process = Process.GetProcessById(pid)) return !process.HasExited && process.StartTime.ToUniversalTime().Ticks == started; }
            catch (ArgumentException) { return false; }
            catch (InvalidOperationException) { return false; }
            catch (System.ComponentModel.Win32Exception) { return false; }
        }
        internal static bool IsAlive(SessionProcess identity)
        {
            if(identity == null || identity.Pid == Process.GetCurrentProcess().Id) return false;
            try { using(var process=Process.GetProcessById(identity.Pid)) return !process.HasExited && process.StartTime.ToUniversalTime().Ticks==identity.StartedUtcTicks; }
            catch(ArgumentException) { return false; }
            catch(InvalidOperationException) { return false; }
            catch(System.ComponentModel.Win32Exception) { return true; } // Access denial must not silently permit exit.
        }
        internal static IntPtr Find(IEnumerable<SessionProcess> identities)
        { return Find(identities,null); }
        internal static IntPtr Find(IEnumerable<SessionProcess> identities,string title)
        {
            var known = identities.GroupBy(p => p.Pid).ToDictionary(g => g.Key, g => g.Last().StartedUtcTicks);
            IntPtr best = IntPtr.Zero; long area = 0;int rank=-1;
            EnumWindows(delegate(IntPtr window, IntPtr unused)
            {
                uint pid; GetWindowThreadProcessId(window, out pid);
                long started; Rect bounds;
                if (known.TryGetValue((int)pid, out started) && IsWindowVisible(window) && GetWindow(window,4)==IntPtr.Zero &&
                    (GetLong(window, Style) & Child) == 0 && !IsHungAppWindow(window) &&
                    GetClientRect(window, out bounds) && Matches(window, (int)pid, started))
                {
                    long size = (long)(bounds.Right - bounds.Left) * (bounds.Bottom - bounds.Top);
                    int priority=Rank(window,title);
                    if (size >= 4096 && (priority>rank || priority==rank && size>area)) { area = size; best = window;rank=priority; }
                }
                return true;
            }, IntPtr.Zero);
            return best;
        }
    }

    public class PlayWindowHost : Panel
    {
        IntPtr window, originalParent, originalRegion;
        IntPtr originalMenu;
        bool menuAltered;
        PlayViewSettings view = new PlayViewSettings();
        int pid;
        long started, originalStyle, originalExStyle;
        Process identityProcess;
        PlayNative.Placement originalPlacement;
        PlayNative.Rect originalBounds;
        Size originalContent;
        bool automaticAspect;
        public bool KeepAspectRatio { get { return view.KeepAspectRatio ?? automaticAspect; } }
        bool attached, disposing, transitioning, embedding, anchored, altered;
        bool placementValid, windowHidden, clipValid;
        Size clipSize;
        Padding clipInsets;
        Rectangle lastViewport;
        public int PlacementUpdates { get; private set; }
        public string LastError { get; private set; }
        Form anchorOwner;
        readonly string ownership = "FishBowl.Play." + Guid.NewGuid().ToString("N");
        readonly IntPtr ownershipValue = new IntPtr(1);
        IntPtr desiredDpi;
        bool OwnsWindow { get {
            uint actual;
            if(identityProcess==null || !PlayNative.IsWindow(window) || PlayNative.GetProp(window,ownership)!=ownershipValue) return false;
            PlayNative.GetWindowThreadProcessId(window,out actual);
            try { return actual==pid && !identityProcess.HasExited; } catch(InvalidOperationException) { return false; }
        } }
        public bool IsAttached { get { return attached && IsHandleCreated && OwnsWindow && (anchored ? anchorOwner!=null && anchorOwner.IsHandleCreated && PlayNative.GetWindow(window,4)==anchorOwner.Handle : PlayNative.GetParent(window)==Handle); } }
        public bool IsAnchored { get { return IsAttached && anchored; } }
        public bool PreserveRendererWindow { get; set; }
        public bool MaintainViewportBounds { get; set; }
        public IntPtr GameWindow { get { return window; } }
        public PlayWindowHost() { Dock = DockStyle.Fill; BackColor = FishBowlPalette.ThemeBottom; TabStop = true; }
        public void ConfigureView(PlayViewSettings settings)
        {
            view=settings ?? new PlayViewSettings(); placementValid=false;
            if(IsAttached) {
                if(originalMenu!=IntPtr.Zero) { if(PrepareHandleChange())Embed(); }
                else ResizeGame();
            }
        }
        void ApplyMenu()
        {
            if(!OwnsWindow || originalMenu==IntPtr.Zero) return;
            if(PlayNative.SetMenu(window,view.ShowControls ? originalMenu : IntPtr.Zero)) {
                menuAltered=!view.ShowControls; PlayNative.DrawMenuBar(window);
            }
        }
        Padding Insets()
        {
            if(view.ShowControls) return Padding.Empty;
            uint dpi=96; try { uint current=PlayNative.GetDpiForWindow(window); if(current>0) dpi=current; } catch(EntryPointNotFoundException) { }
            return new Padding((int)(Math.Max(0,Math.Min(400,view.Left))*dpi/96), (int)(Math.Max(0,Math.Min(400,view.Top))*dpi/96),
                (int)(Math.Max(0,Math.Min(400,view.Right))*dpi/96), (int)(Math.Max(0,Math.Min(400,view.Bottom))*dpi/96));
        }
        public bool AttachWindow(IntPtr candidate, int processId, long processStarted)
        {
            return AttachWindow(candidate, processId, processStarted, IntPtr.Zero);
        }
        internal bool AttachExitPrompt(IntPtr candidate, int processId, long processStarted, IntPtr root)
        {
            if (!PlayShutdown.OwnedPrompt(candidate, processId, processStarted, root)) return false;
            return AttachWindow(candidate, processId, processStarted, root);
        }
        bool AttachWindow(IntPtr candidate, int processId, long processStarted, IntPtr promptRoot)
        {
            LastError = null;
            if (disposing || !PlayNative.Matches(candidate, processId, processStarted)) { LastError = "The game window changed or the process ended. Choose Show in Play to retry."; return false; }
            if (PlayNative.IsHungAppWindow(candidate)) { LastError = "The emulator is busy. Wait for it to respond, then choose Show in Play."; return false; }
            if (window == candidate && IsAttached) return true;
            IntPtr owner=PlayNative.GetWindow(candidate,4);
            if ((PlayNative.GetLong(candidate,PlayNative.Style)&PlayNative.Child)!=0 || owner!=IntPtr.Zero && promptRoot==IntPtr.Zero) return false;
            if (!TryDetach()) return false;
            window = candidate; pid = processId; started = processStarted;
            originalParent = PlayNative.GetParent(window);
            originalStyle = PlayNative.GetLong(window, PlayNative.Style);
            originalExStyle = PlayNative.GetLong(window, PlayNative.ExStyle);
            originalMenu = PlayNative.GetMenu(window); menuAltered=false;
            PlayNative.Rect content;
            originalContent = PlayNative.GetClientRect(window, out content) ? new Size(content.Right-content.Left, content.Bottom-content.Top) : Size.Empty;
            PlayNative.GetWindowRect(window,out originalBounds);
            originalPlacement = new PlayNative.Placement { Length = Marshal.SizeOf(typeof(PlayNative.Placement)) };
            if (!PlayNative.GetWindowPlacement(window, ref originalPlacement)) { window = IntPtr.Zero; return false; }
            if (!PlayNative.SetProp(window, ownership, ownershipValue)) { window=IntPtr.Zero; return false; }
            try {
                identityProcess=Process.GetProcessById(pid);
                if(identityProcess.Handle==IntPtr.Zero || identityProcess.StartTime.ToUniversalTime().Ticks!=started) throw new InvalidOperationException();
                automaticAspect = identityProcess.ProcessName.StartsWith("desmume", StringComparison.OrdinalIgnoreCase);
            } catch(Exception) {
                PlayNative.RemoveProp(window,ownership);window=IntPtr.Zero;
                if(identityProcess!=null)identityProcess.Dispose();identityProcess=null;return false;
            }
            originalRegion = PlayNative.CreateRectRgn(0, 0, 0, 0);
            if (originalRegion != IntPtr.Zero && PlayNative.GetWindowRgn(window, originalRegion) == 0)
            { PlayNative.DeleteObject(originalRegion); originalRegion = IntPtr.Zero; }
            try
            {
                desiredDpi=PlayNative.GetWindowDpiAwarenessContext(window);
                if (IsHandleCreated && !PlayNative.AreDpiAwarenessContextsEqual(PlayNative.GetWindowDpiAwarenessContext(Handle),desiredDpi)) RecreateHandle();
            }
            catch (EntryPointNotFoundException) { LastError = "This Windows version cannot host this renderer. Use Open in window."; Restore(true); return false; }
            return Embed();
        }
        protected override void CreateHandle()
        {
            IntPtr old=IntPtr.Zero; int hosting=-1;
            try
            {
                if(desiredDpi!=IntPtr.Zero)
                {
                    hosting=PlayNative.SetThreadDpiHostingBehavior(1);
                    old=PlayNative.SetThreadDpiAwarenessContext(desiredDpi);
                }
                base.CreateHandle();
            }
            catch(EntryPointNotFoundException) { base.CreateHandle(); }
            finally
            {
                if(old!=IntPtr.Zero) PlayNative.SetThreadDpiAwarenessContext(old);
                if(hosting>=0) PlayNative.SetThreadDpiHostingBehavior(hosting);
            }
        }
        bool Embed()
        {
            if (window == IntPtr.Zero || disposing || embedding || !OwnsWindow) return false;
            embedding = true;
            try
            {
                IntPtr target = Handle;
                if(desiredDpi==IntPtr.Zero) throw new InvalidOperationException();
                if(PreserveRendererWindow || view.ShowControls && originalMenu!=IntPtr.Zero || !PlayNative.AreDpiAwarenessContextsEqual(PlayNative.GetWindowDpiAwarenessContext(target),desiredDpi)) return EmbedAnchored();
                anchored=false;
                altered=true;
                ApplyMenu();
                long childStyle = (originalStyle & ~(PlayNative.Popup | PlayNative.Caption | PlayNative.ThickFrame)) | PlayNative.Child;
                if (!PlayNative.PutLong(window, PlayNative.Style, childStyle) || !PlayNative.PutLong(window, PlayNative.ExStyle, originalExStyle & ~0x00040008L)) throw new InvalidOperationException();
                PlayNative.SetLastError(0); PlayNative.SetParent(window, target);
                if (Marshal.GetLastWin32Error() != 0 || PlayNative.GetParent(window) != target) throw new InvalidOperationException();
                attached = true; placementValid = false; windowHidden = false;
                ResizeGame();
                return true;
            }
            catch (Exception error) {
                LastError = "Windows could not host this game window. Use Open in window, or retry when the emulator responds.";
                Store.Log("Play attachment failed (PID " + pid + "): " + error.Message + "; native error " + Marshal.GetLastWin32Error());
                Restore(true); return false;
            }
            finally { embedding = false; }
        }
        bool EmbedAnchored()
        {
            Form owner=FindForm();
            if(owner==null || !owner.IsHandleCreated) return false;
            if(anchorOwner!=owner)
            {
                UnbindOwner(); anchorOwner=owner;
                owner.LocationChanged+=OwnerChanged;owner.SizeChanged+=OwnerChanged;
                owner.VisibleChanged+=OwnerChanged;owner.EnabledChanged+=OwnerChanged;
            }
            anchored=true;altered=true;
            ApplyMenu();
            long style=(originalStyle & ~(PlayNative.Child|PlayNative.Caption|PlayNative.ThickFrame))|PlayNative.Popup;
            if(!PlayNative.PutLong(window,PlayNative.Style,style)||!PlayNative.PutLong(window,PlayNative.ExStyle,originalExStyle&~0x00040008L)||!PlayNative.PutLong(window,-8,owner.Handle.ToInt64())) throw new InvalidOperationException();
            if(PlayNative.GetWindow(window,4)!=owner.Handle || !PlayNative.AreDpiAwarenessContextsEqual(PlayNative.GetWindowDpiAwarenessContext(window),desiredDpi)) throw new InvalidOperationException();
            // Recalculate native menu/border metrics before measuring the game viewport.
            PlayNative.SetWindowPos(window, IntPtr.Zero, 0, 0, 0, 0, 0x37);
            anchored=true;attached=true;placementValid=false;windowHidden=false;ResizeGame();return true;
        }
        void OwnerChanged(object sender,EventArgs e) { ResizeGame(); }
        void UnbindOwner()
        {
            if(anchorOwner!=null)
            {
                anchorOwner.LocationChanged-=OwnerChanged;anchorOwner.SizeChanged-=OwnerChanged;
                anchorOwner.VisibleChanged-=OwnerChanged;anchorOwner.EnabledChanged-=OwnerChanged;
                anchorOwner=null;
            }
        }
        public bool PrepareHandleChange() { return Restore(false); }
        public void ResumeHandleChange() { if(window!=IntPtr.Zero && !disposing) Embed(); }
        public void Detach() { TryDetach(); }
        public bool TryDetach() { return Restore(true); }
        bool Restore(bool forget)
        {
            if (transitioning) return false;
            transitioning = true;
            try
            {
                if (window != IntPtr.Zero && OwnsWindow && altered)
                {
                    if(!forget)PlayNative.ShowWindowAsync(window,0);
                    IntPtr parent = PlayNative.IsWindow(originalParent) ? originalParent : IntPtr.Zero;
                    if(anchored)
                    {
                        PlayNative.PutLong(window,-8,parent.ToInt64());
                        if(PlayNative.GetWindow(window,4)!=parent) return false;
                    }
                    else
                    {
                        PlayNative.SetParent(window,parent);
                        IntPtr actualParent=PlayNative.GetParent(window);
                        if(actualParent!=parent && !(parent==IntPtr.Zero && actualParent==PlayNative.GetDesktopWindow())) return false;
                    }
                    PlayNative.PutLong(window, PlayNative.Style, originalStyle);
                    PlayNative.PutLong(window, PlayNative.ExStyle, originalExStyle);
                    if(menuAltered && !PlayNative.SetMenu(window,originalMenu)) return false;
                    if(menuAltered) PlayNative.DrawMenuBar(window);
                    menuAltered=false;
                    if(PlayNative.GetParent(window)!=parent) return false;
                    if (!RestoreRegion()) return false;
                    var placement=originalPlacement; placement.Flags|=4;
                    if(!forget) placement.Show=0;
                    PlayNative.SetWindowPlacement(window, ref placement);
                    if(originalPlacement.Show==1 || originalPlacement.Show==9)
                        PlayNative.SetWindowPos(window,IntPtr.Zero,originalBounds.Left,originalBounds.Top,originalBounds.Right-originalBounds.Left,originalBounds.Bottom-originalBounds.Top,0x4034);
                    else PlayNative.SetWindowPos(window,IntPtr.Zero,0,0,0,0,0x4037);
                    if(forget && (originalStyle & 0x10000000L)!=0) PlayNative.ShowWindowAsync(window,originalPlacement.Show==0 ? 1 : originalPlacement.Show);
                }
                if(forget && window!=IntPtr.Zero && OwnsWindow) PlayNative.RemoveProp(window,ownership);
                attached = false;anchored=false;altered=false;placementValid=false;clipValid=false;windowHidden=false;UnbindOwner();
                if (forget)
                {
                    window = IntPtr.Zero;
                    if (originalRegion != IntPtr.Zero) PlayNative.DeleteObject(originalRegion);
                    originalRegion = IntPtr.Zero;
                    if(identityProcess!=null)identityProcess.Dispose();identityProcess=null;
                }
                return true;
            }
            finally { transitioning = false; }
        }
        bool RestoreRegion()
        {
            if (originalRegion == IntPtr.Zero) return PlayNative.SetWindowRgn(window, IntPtr.Zero, false) != 0;
            IntPtr copy = PlayNative.CreateRectRgn(0, 0, 0, 0);
            if (copy == IntPtr.Zero) return false;
            if (PlayNative.CombineRgn(copy, originalRegion, IntPtr.Zero, 5) == 0 || PlayNative.SetWindowRgn(window, copy, false) == 0)
            { PlayNative.DeleteObject(copy); return false; }
            // A successful SetWindowRgn transfers the copy to Windows; the saved region remains ours.
            return true;
        }
        internal void RefreshPlacement() { ResizeGame(); }
        internal static Rectangle FitViewport(Rectangle available, Size content, Padding crop, int chromeHeight, bool keepAspect)
        {
            if (!keepAspect || content.Width <= crop.Horizontal || content.Height <= crop.Vertical) return available;
            int sourceWidth = content.Width - crop.Horizontal, sourceHeight = content.Height - crop.Vertical;
            int usableHeight = Math.Max(1, available.Height - Math.Max(0, chromeHeight));
            double scale = Math.Min((double)available.Width / sourceWidth, (double)usableHeight / sourceHeight);
            int width = Math.Max(1, Math.Min(available.Width, (int)Math.Floor(sourceWidth * scale)));
            int height = Math.Max(1, Math.Min(available.Height, (int)Math.Floor(sourceHeight * scale) + Math.Max(0, chromeHeight)));
            return new Rectangle(available.Left + (available.Width-width)/2, available.Top + (available.Height-height)/2, width, height);
        }
        Rectangle Fitted(Rectangle viewport, Padding inset)
        {
            int chrome = 0; PlayNative.Rect outer, inner;
            if (view.ShowControls && PlayNative.GetWindowRect(window, out outer) && PlayNative.GetClientRect(window, out inner))
                chrome = Math.Max(0, outer.Bottom-outer.Top-(inner.Bottom-inner.Top));
            return FitViewport(viewport, originalContent, inset, chrome, KeepAspectRatio);
        }
        void ResizeGame()
        {
            if (IsAttached)
            {
                Padding inset=Insets();
                // DeSmuME otherwise quantizes/clamps WINDOWPOS before WM_SIZE, which can
                // enlarge the renderer past the host and clip menu/status pixels.
                uint placementFlags = automaticAspect ? 0x4474u : 0x4074u;
                PlayNative.Rect client;
                if(anchored)
                {
                    if(!Visible || anchorOwner==null || !anchorOwner.Visible || !anchorOwner.Enabled || !PlayNative.IsWindowEnabled(anchorOwner.Handle) || anchorOwner.WindowState==FormWindowState.Minimized)
                    { if (!windowHidden) PlayNative.ShowWindowAsync(window,0); windowHidden = true; placementValid = false; return; }
                    IntPtr previous=PlayNative.SetThreadDpiAwarenessContext(desiredDpi);
                    try
                    {
                        if(PlayNative.GetWindowRect(Handle,out client))
                        {
                            int width = Math.Max(1, client.Right-client.Left), height = Math.Max(1, client.Bottom-client.Top);
                            var viewport = Fitted(new Rectangle(client.Left, client.Top, width, height), inset);
                            width = viewport.Width; height = viewport.Height;
                            client.Left = viewport.Left; client.Top = viewport.Top;
                            bool matches=true;
                            if(MaintainViewportBounds) {
                                if(PlayNative.IsZoomed(window) || PlayNative.IsIconic(window)) { PlayNative.ShowWindowAsync(window,9);placementValid=false;return; }
                                PlayNative.Rect actual;
                                matches=PlayNative.GetWindowRect(window,out actual) && actual.Left==client.Left-inset.Left && actual.Top==client.Top-inset.Top &&
                                    actual.Right-actual.Left==width+inset.Horizontal && actual.Bottom-actual.Top==height+inset.Vertical;
                            }
                            if (placementValid && matches && !windowHidden && viewport == lastViewport && PlayNative.IsWindowVisible(window)) return;
                            if (!clipValid || clipSize != viewport.Size || clipInsets != inset) {
                            IntPtr clip = PlayNative.CreateRectRgn(inset.Left, inset.Top, inset.Left+width, inset.Top+height);
                            if (clip == IntPtr.Zero) { PlayNative.ShowWindowAsync(window, 0); return; }
                            if (PlayNative.SetWindowRgn(window, clip, false) == 0)
                            { PlayNative.DeleteObject(clip); PlayNative.ShowWindowAsync(window, 0); return; }
                            clipValid=true; clipSize=viewport.Size; clipInsets=inset;
                            }
                            if (PlayNative.SetWindowPos(window,IntPtr.Zero,client.Left-inset.Left,client.Top-inset.Top,width+inset.Horizontal,height+inset.Vertical,placementFlags)) {
                                lastViewport = viewport; placementValid = true; windowHidden = false; PlacementUpdates++;
                            }
                        }
                    }
                    finally{if(previous!=IntPtr.Zero)PlayNative.SetThreadDpiAwarenessContext(previous);}
                }
                else if(PlayNative.GetClientRect(Handle,out client)) {
                    var viewport = Fitted(new Rectangle(0, 0, Math.Max(1,client.Right-client.Left), Math.Max(1,client.Bottom-client.Top)), inset);
                    if (placementValid && viewport == lastViewport) return;
                    if (PlayNative.SetWindowPos(window, IntPtr.Zero, viewport.Left-inset.Left, viewport.Top-inset.Top, viewport.Width+inset.Horizontal, viewport.Height+inset.Vertical,placementFlags)) {
                        lastViewport = viewport; placementValid = true; PlacementUpdates++;
                    }
                }
            }
        }
        protected override void OnResize(EventArgs e) { base.OnResize(e); ResizeGame(); }
        protected override void OnLocationChanged(EventArgs e) { base.OnLocationChanged(e);ResizeGame(); }
        protected override void OnVisibleChanged(EventArgs e) { base.OnVisibleChanged(e);ResizeGame(); }
        protected override void OnEnabledChanged(EventArgs e) { base.OnEnabledChanged(e);ResizeGame(); }
        public bool FocusGame()
        {
            if (!Visible || !IsAttached || !PlayNative.IsWindowVisible(window) ||
                !PlayNative.IsWindowEnabled(window) || PlayNative.IsHungAppWindow(window)) return false;

            // An owned renderer is still a top-level window with its own input queue.
            if (anchored)
            {
                return PlayNative.GetForegroundWindow() == window || PlayNative.SetForegroundWindow(window);
            }

            uint processId;
            uint rendererThread = PlayNative.GetWindowThreadProcessId(window, out processId);
            uint callerThread = PlayNative.GetCurrentThreadId();
            if (rendererThread == 0) return false;
            bool attachedInput = rendererThread != callerThread;
            if (attachedInput && !PlayNative.AttachThreadInput(callerThread, rendererThread, true)) return false;
            try
            {
                var focused = PlayNative.GetFocus();
                if (focused != window && !PlayNative.IsChild(window, focused)) PlayNative.SetFocus(window);
                focused = PlayNative.GetFocus();
                return focused == window || PlayNative.IsChild(window, focused);
            }
            finally
            {
                if (attachedInput) PlayNative.AttachThreadInput(callerThread, rendererThread, false);
            }
        }

        protected override void OnEnter(EventArgs e) { base.OnEnter(e); FocusGame(); }
        protected override void OnMouseDown(MouseEventArgs e) { base.OnMouseDown(e); FocusGame(); }
        protected override void DestroyHandle() { if(!Restore(false)) throw new InvalidOperationException("The game window could not be detached safely."); base.DestroyHandle(); }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); if (!transitioning && window != IntPtr.Zero && !disposing) Embed(); }
        protected override void WndProc(ref Message message)
        {
            if (message.Msg == 2) Restore(false);
            base.WndProc(ref message);
        }
        protected override void Dispose(bool disposingValue)
        {
            if (disposingValue) { disposing = true; Detach(); }
            base.Dispose(disposingValue);
        }
    }

    public sealed class PlayExitDialog : NextDialog
    {
        public PlayExitDialog(IEnumerable<string> games) : base("Close FishBowl?",720,460)
        {
            var fields=NextDialog.Fields(Body);
            NextDialog.Field(fields,"Running games",new TextBox { Text=string.Join(Environment.NewLine,games ?? new[]{"Running game"}),ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill },140);
            NextDialog.Field(fields,"",ExperienceUi.Label("Are you sure you want to close FishBowl and its running games? Save your progress first. Emulator save or exit prompts will be shown before FishBowl closes.",120),140);
            Action("Close games and exit",delegate { DialogResult=DialogResult.OK; Close(); });
            Action("Keep games running",delegate { DialogResult=DialogResult.Yes; Close(); });
            Action("Cancel",delegate { DialogResult=DialogResult.Cancel; Close(); });
            CancelButton=Actions.Controls.OfType<Button>().Last(); AcceptButton=Actions.Controls.OfType<Button>().Last();
        }
    }

    public sealed class PlaySurface : UserControl
    {
        sealed class MixedStage : Panel
        {
            protected override void CreateHandle()
            {
                int previous=-1;
                try { previous=PlayNative.SetThreadDpiHostingBehavior(1); base.CreateHandle(); }
                catch(EntryPointNotFoundException) { base.CreateHandle(); }
                finally { if(previous>=0) PlayNative.SetThreadDpiHostingBehavior(previous); }
            }
        }
        sealed class Session : IDisposable
        {
            internal sealed class Frontend { internal IntPtr Window;internal int Pid;internal long Started;internal PlayNative.Placement Placement; }
            internal readonly List<Frontend> Frontends=new List<Frontend>();
            internal readonly string FrontendMarker="FishBowl.Frontend."+Guid.NewGuid().ToString("N");
            internal string Title, Notice;
            internal bool? LastFocusRequest;
            internal EmulatorProfile ViewProfile;
            internal PlayViewSettings View = new PlayViewSettings();
            internal readonly List<SessionProcess> Known = new List<SessionProcess>();
            internal readonly Dictionary<string, Process> Handles = new Dictionary<string, Process>();
            internal HashSet<string> Before;
            internal PlayWindowHost Host;
            internal PlaySessionFrame Frame;
            internal RemotePlayDialog Sharing;
            internal bool External;
            internal DateTime Added = DateTime.UtcNow;
            public override string ToString() { return Title; }
            internal bool RestoreFrontends() {
                foreach(var item in Frontends.ToArray()) {
                    if(PlayNative.Matches(item.Window,item.Pid,item.Started)&&PlayNative.GetProp(item.Window,FrontendMarker)==new IntPtr(1)) {
                        var placement=item.Placement;if(!PlayNative.SetWindowPlacement(item.Window,ref placement))return false;
                        PlayNative.ShowWindowAsync(item.Window,placement.Show==0?1:placement.Show);PlayNative.RemoveProp(item.Window,FrontendMarker);
                    }
                    Frontends.Remove(item);
                }return true;
            }
            public void Dispose() { if(Sharing!=null)Sharing.Close();RestoreFrontends();if(Frame!=null)Frame.Dispose();else Host.Dispose(); foreach (Process process in Handles.Values) process.Dispose(); }
        }
        readonly LibraryData library;
        readonly Action fullscreen;
        readonly ComboBox choice;
        readonly Label status, empty;
        readonly Button fullscreenButton, externalButton, retryButton, shareButton, moreButton;
        readonly Button moveButton, fitButton;
        readonly Button controlsButton;
        bool fullScreenActive;
        readonly Panel stage;
        readonly Timer timer;
        readonly List<Session> sessions = new List<Session>();
        Task<List<SessionProcess>> snapshot;
        bool disposing;
        bool reportedSessions;
        public event EventHandler SessionStateChanged;
        public bool HasSessions { get { return sessions.Count > 0; } }
        public PlaySurface(LibraryData data, Action fullScreen)
        {
            library = data; fullscreen = fullScreen;
            Dock = DockStyle.Fill; BackColor = FishBowlPalette.ThemeSurface;
            var toolbar = ExperienceUi.Bar(); toolbar.Dock = DockStyle.Top; toolbar.Padding = new Padding(12, 6, 12, 6);
            // This toolbar already owns a More menu and wraps; avoid adding a second overflow menu.
            toolbar.Tag = "FishBowl overflow";
            choice = NextDialog.Choice(new string[0], null); choice.Width = 220; choice.AccessibleName = "Running games";
            toolbar.Controls.Add(choice);
            fullscreenButton = ExperienceUi.Button("Full screen", delegate { if (fullscreen != null) fullscreen(); });
            moveButton = ExperienceUi.Button("Move window", delegate { MoveSelectedWindow(); });
            fitButton = ExperienceUi.Button("Fit to Play", delegate { FitSelectedWindow(); });
            controlsButton = ExperienceUi.Button("Show emulator controls", ToggleEmulatorControls);
            externalButton = ExperienceUi.Button("Open in window", delegate { var selected=Selected();if(selected!=null&&selected.External)RetrySelected();else OpenSelectedInWindow(); });
            retryButton = ExperienceUi.Button("Show in Play", RetrySelected);
            shareButton = ExperienceUi.Button("Share session", ShareSelected);
            moreButton = ExperienceUi.Button("More", delegate { });
            var menu = new ContextMenuStrip(); NavigationController.Register(menu);
            var focusGame = menu.Items.Add("Focus game", null, delegate
            {
                var selected = Selected();
                if (selected == null || selected.External) return;
                bool focused = selected.Host.FocusGame();
                selected.LastFocusRequest = focused;
                selected.Notice = focused ? null : "Click the game or use Open in window to give the emulator focus.";
                RefreshStatus();
            });
            menu.Opening += delegate
            {
                var selected = Selected();
                focusGame.Enabled = selected != null && !selected.External && selected.Host.IsAttached;
            };
            menu.Items.Add("Input and session details", null, delegate { SessionDetails(); });
            menu.Items.Add("Performance and battery", null, delegate {
                var selected = Selected(); if (selected == null) return;
                SessionPerformance.Show(FindForm(), delegate { return selected.Known.Where(p => p.EndedUtcTicks == 0).ToArray(); });
            });
            menu.Items.Add("Game view settings", null, delegate { GameViewSettings(); });
            moreButton.ContextMenuStrip = menu;
            moreButton.Click += delegate { menu.Show(moreButton, new Point(0, moreButton.Height)); };
            moreButton.Disposed += delegate { menu.Dispose(); };
            toolbar.Controls.AddRange(new Control[] { fullscreenButton, externalButton, retryButton, shareButton, moreButton });
            stage = new MixedStage { Dock = DockStyle.Fill, BackColor = FishBowlPalette.ThemeBottom };
            empty = new ModernBlankState("Your play space") { Text = "Launch a game from Library or an emulator from Emulators. Your running sessions will appear here.", ForeColor = FishBowlPalette.ThemeSubtle, BackColor = FishBowlPalette.ThemeBottom };
            stage.Controls.Add(empty);
            stage.SizeChanged += delegate { empty.MaximumSize = new Size(Math.Max(1, stage.ClientSize.Width), 0); };
            status = new Label { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(8), ForeColor = FishBowlPalette.ThemeSubtle, BackColor = FishBowlPalette.ThemeSurface, Text = "Launch a game or emulator to show it here." };
            var header = new ModernWorkspaceHeader("Play", choice, shareButton, new[] { fullscreenButton, moveButton, fitButton, controlsButton }, new[] { externalButton, retryButton, moreButton });
            toolbar.Dispose();
            Controls.Add(stage); Controls.Add(status); Controls.Add(header);
            choice.SelectedIndexChanged += delegate { ShowSelected(); };
            timer = new Timer { Interval = 1000 }; timer.Tick += Tick;
            RefreshStatus();
        }
        Session Selected() { return choice.SelectedItem as Session; }
        void ToggleEmulatorControls()
        {
            var selected = Selected(); if (selected == null || selected.External) return;
            var value = new PlayViewSettings { ShowControls = !selected.View.ShowControls, KeepAspectRatio = selected.View.KeepAspectRatio,
                Top = selected.View.Top, Bottom = selected.View.Bottom, Left = selected.View.Left, Right = selected.View.Right };
            if (selected.ViewProfile != null)
            {
                var previous = selected.ViewProfile.PlayView;
                try { selected.ViewProfile.PlayView = value; Store.Save(library); }
                catch (Exception ex) { selected.ViewProfile.PlayView = previous; selected.Notice = "Emulator controls were not saved: " + ex.Message; RefreshStatus(); return; }
            }
            foreach (var session in sessions.Where(s => s == selected || selected.ViewProfile != null && s.ViewProfile == selected.ViewProfile))
            { session.View = value; session.Host.ConfigureView(value); if (value.ShowControls) session.RestoreFrontends(); }
            RefreshStatus();
        }
        public bool MoveSelectedWindow()
        {
            var selected = Selected(); if (selected == null || selected.External || !selected.Host.IsAttached) return false;
            selected.Frame.EnableMovement(); RefreshStatus(); return selected.Frame.Movable;
        }
        public bool FitSelectedWindow()
        {
            var selected = Selected(); if (selected == null || selected.External) return false;
            selected.Frame.Fit(); RefreshStatus(); return true;
        }
        public void SetFullscreen(bool active) { fullScreenActive = active; foreach (var session in sessions) session.Frame.SetFullscreen(active); RefreshStatus(); }
        protected override void OnLayout(LayoutEventArgs e) {
            WorkspaceInspector.Fit(status, ClientSize.Width, fullScreenActive);
            if (empty != null) empty.MaximumSize = new Size(Math.Max(1, stage.ClientSize.Width), 0);
            base.OnLayout(e);
        }
        public bool OpenSelectedInWindow() {
            var selected = Selected(); if (selected == null) return false;
            if (!selected.RestoreFrontends() || !selected.Host.TryDetach()) {
                selected.Notice = "The emulator window is busy. It remains in Play. Wait for it to respond, then retry.";
                Store.Log("Play detach failed for " + selected.Title); RefreshStatus(); return false;
            }
            selected.External = true; selected.Notice = null; RefreshStatus(); return true;
        }
        void RetrySelected() {
            var selected = Selected(); if (selected == null) return;
            selected.External = false; selected.Notice = null; selected.Added = DateTime.UtcNow;timer.Interval=150; timer.Start();
            IntPtr window=PlayNative.Find(selected.Known,selected.Title);
            var identity=selected.Known.FirstOrDefault(p=>PlayNative.Matches(window,p.Pid,p.StartedUtcTicks));
            if(identity!=null)selected.Host.AttachWindow(window,identity.Pid,identity.StartedUtcTicks);
            HideFrontend(selected);ShowSelected();RefreshStatus();
        }
        public void ShareSession() { ShareSelected(); }
        void ShareSelected() {
            var selected = Selected(); if (selected == null) return;
            if(selected.Sharing!=null&&!selected.Sharing.IsDisposed){selected.Sharing.BringToFront();return;}
            IntPtr window = selected.Host.GameWindow;
            if (window == IntPtr.Zero) window = PlayNative.Find(selected.Known,selected.Title);
            uint pid; PlayNative.GetWindowThreadProcessId(window, out pid);
            var identity = selected.Known.FirstOrDefault(p => p.Pid == pid && PlayNative.Matches(window, p.Pid, p.StartedUtcTicks));
            if (identity == null) { selected.Notice = "No responding game window is available. Wait for the emulator, then retry."; RefreshStatus(); return; }
            if(!selected.External&&!selected.Host.IsAnchored) {
                if(!selected.Host.PrepareHandleChange()){selected.Notice="The game window is busy. Wait for it to respond, then retry sharing.";RefreshStatus();return;}
                selected.Host.PreserveRendererWindow=true;selected.Host.ResumeHandleChange();
                if(!selected.Host.IsAttached){selected.Notice="The game window could not be prepared for sharing. Choose Show in Play to retry.";RefreshStatus();return;}
            }
            // A modeless dialog leaves the owner enabled, so anchored renderers stay visible in Play.
            var dialog=new RemotePlayDialog(library,null,new RemoteWindow{Pid=identity.Pid,Started=identity.StartedUtcTicks,Handle=window,Title=selected.Title});
            selected.Sharing=dialog;
            dialog.FormClosed+=delegate {selected.Sharing=null;dialog.Dispose();};
            dialog.Show(FindForm());
        }
        void SessionDetails() {
            var selected = Selected(); if (selected == null) return;
            using (var dialog = new NextDialog("Play session", 760, 520)) {
                var fields = NextDialog.Fields(dialog.Body);
                NextDialog.Field(fields, "Game", new Label { Text = selected.Title, AutoSize = true }, 60);
                NextDialog.Field(fields, "Status", new Label { Text = status.Text, AutoSize = true }, 100);
                string hosting = selected.External ? "Separate window" :
                    selected.Host.IsAnchored ? "Owned renderer" : selected.Host.IsAttached ? "Embedded renderer" : "Waiting for renderer";
                string profile = selected.ViewProfile == null ? "No emulator profile associated with this renderer" : selected.ViewProfile.Name;
                string focus = !selected.LastFocusRequest.HasValue ? "Focus game has not been used in this session" :
                    selected.LastFocusRequest.Value ? "Windows accepted the last Focus game request" : "The last Focus game request did not reach the renderer";
                string controller = NavigationController.HasConnectedController()
                    ? "XInput controller detected. Check the emulator mapping if buttons do not respond."
                    : "No XInput controller detected. Other input modes may still be available in the emulator.";
                NextDialog.Field(fields, "Renderer", new Label { Text = hosting + " · " + profile, AutoSize = true }, 58);
                NextDialog.Field(fields, "Input", new Label { Text = controller + "\n" + focus, AutoSize = true }, 100);
                NextDialog.Field(fields, "Controls", new Label { Text = "Switching menus keeps the game running. Use the fullscreen button to return from fullscreen while game controls have focus. Closing FishBowl asks before closing running games. Emulator save prompts remain available.", AutoSize = true }, 110);
                NextDialog.Field(fields, "Recovery", new Label { Text = "If the renderer is busy or unsupported, open it in its own window. Show in Play retries the same verified session. Details are recorded in the activity log.", AutoSize = true }, 100);
                dialog.Action("Close", dialog.Close); dialog.ShowDialog(FindForm());
            }
        }
        void GameViewSettings()
        {
            var selected=Selected(); if(selected==null) return;
            using(var dialog=new NextDialog("Game view settings",760,620)) {
                var fields=NextDialog.Fields(dialog.Body);
                var controls=new CheckBox { Text="Show emulator controls in Play", Checked=selected.View.ShowControls, AutoSize=true };
                NextDialog.Field(fields,"View",controls);
                var aspect=new CheckBox { Text="Keep emulator screen proportions", Checked=selected.Host.KeepAspectRatio, AutoSize=true };
                NextDialog.Field(fields,"Screen fit",aspect);
                var top=NextDialog.Number(Math.Max(0,Math.Min(400,selected.View.Top)),0,400);
                var bottom=NextDialog.Number(Math.Max(0,Math.Min(400,selected.View.Bottom)),0,400);
                var left=NextDialog.Number(Math.Max(0,Math.Min(400,selected.View.Left)),0,400);
                var right=NextDialog.Number(Math.Max(0,Math.Min(400,selected.View.Right)),0,400);
                NextDialog.Field(fields,"Hide top toolbar (pixels)",top); NextDialog.Field(fields,"Hide bottom status bar (pixels)",bottom);
                NextDialog.Field(fields,"Hide left edge (pixels)",left); NextDialog.Field(fields,"Hide right edge (pixels)",right);
                NextDialog.Field(fields,"",ExperienceUi.Label("Standard window borders and menus are hidden in Play. Set edge sizes for controls drawn by the emulator. Start at zero, then adjust until only the game is visible. Open in window restores the original emulator view. " + (selected.ViewProfile==null ? "These adjustments apply to this session." : "These adjustments are saved for this emulator."),130),150);
                dialog.Action("Apply",delegate {
                    var value=new PlayViewSettings { ShowControls=controls.Checked, KeepAspectRatio=aspect.Checked, Top=(int)top.Value, Bottom=(int)bottom.Value, Left=(int)left.Value, Right=(int)right.Value };
                    selected.View=value;
                    if(selected.ViewProfile!=null) { selected.ViewProfile.PlayView=value; Store.Save(library); }
                    foreach(var session in sessions.Where(s=>s==selected || selected.ViewProfile!=null && s.ViewProfile==selected.ViewProfile)) { session.View=value;session.Host.ConfigureView(value);if(value.ShowControls)session.RestoreFrontends(); }
                    dialog.Close();
                });
                dialog.Action("Reset",delegate { controls.Checked=false;aspect.Checked=true;top.Value=bottom.Value=left.Value=right.Value=0; });
                dialog.Action("Cancel",dialog.Close);dialog.ShowDialog(FindForm());
            }
        }
        public bool HasRunningSessions { get { return sessions.Any(s=>s.Known.Any(PlayNative.IsAlive)); } }
        public bool ConfirmExit(IWin32Window owner)
        {
            if(!HasRunningSessions) return true;
            using(var dialog=new PlayExitDialog(sessions.Where(s=>s.Known.Any(PlayNative.IsAlive)).Select(s=>s.Title))) {
                DialogResult answer=dialog.ShowDialog(owner);
                if(answer==DialogResult.Yes) return TryDetachAll();
                if(answer!=DialogResult.OK) return false;
            }
            return RequestCloseAll();
        }
        public bool RequestCloseAll()
        {
            var identities=sessions.SelectMany(s=>s.Known).GroupBy(p=>p.Key).Select(g=>g.First()).ToList();
            var roots=sessions.Select(s=>s.Host.GameWindow).Where(w=>w!=IntPtr.Zero).ToList();
            foreach(var session in sessions) if(session.Sharing!=null && !session.Sharing.IsDisposed) session.Sharing.Close();
            // Keep renderers owned by FishBowl. The progress dialog hosts native save prompts.
            timer.Stop();
            bool closed;
            try { closed=PlayShutdown.Close(FindForm(),identities,roots); }
            finally { if(!disposing && sessions.Count>0) timer.Start(); }
            foreach(var session in sessions) session.Notice=closed ? null : "The game is still running. Save your progress and try closing again.";
            RefreshStatus();
            return closed;
        }
        public void Launch(Process process, string title) { Launch(process, title, new List<SessionProcess>()); }
        public void Launch(Process process, string title, IList<SessionProcess> before)
        {
            if (process == null || disposing) return;
            try
            {
                var identity = new SessionProcess { Pid = process.Id, StartedUtcTicks = process.StartTime.ToUniversalTime().Ticks };
                var existing=sessions.FirstOrDefault(s => s.Known.Any(p=>p.Key==identity.Key));
                if(existing!=null) { existing.External=false; existing.Notice=null; existing.Added=DateTime.UtcNow; timer.Start(); choice.SelectedItem=existing; ShowSelected(); return; }
                if ((before ?? new List<SessionProcess>()).Any(p => p.Key == identity.Key)) { status.Text = "This launcher is already running. Choose its window with Show in Play."; return; }
                var session = new Session { Title = string.IsNullOrWhiteSpace(title) ? "Running game" : title, Before = new HashSet<string>((before ?? new List<SessionProcess>()).Select(p => p.Key)), Host = new PlayWindowHost { PreserveRendererWindow = true } };
                try {
                    string executable=PlayNative.Executable(process);
                    session.ViewProfile=library.Emulators.FirstOrDefault(e=>PlayNative.SameExecutable(e.Executable,executable) || (e.Builds??new List<EmulatorBuild>()).Any(b=>PlayNative.SameExecutable(b.Executable,executable)));
                    if(session.ViewProfile!=null && session.ViewProfile.PlayView!=null) session.View=session.ViewProfile.PlayView;
                } catch(Exception error) { Store.Log("Play view profile: " + error.Message); }
                session.Host.ConfigureView(session.View);
                session.Known.Add(identity); timer.Start();
                try
                {
                    var owned = Process.GetProcessById(identity.Pid);
                    if (owned.StartTime.ToUniversalTime().Ticks != identity.StartedUtcTicks) { owned.Dispose(); return; }
                    session.Handles.Add(identity.Key, owned);
                }
                catch (ArgumentException) { if (process.HasExited) identity.EndedUtcTicks = process.ExitTime.ToUniversalTime().Ticks; }
                session.Frame = new PlaySessionFrame(session.Host, session.Title);
                session.Frame.ModeChanged += delegate { RefreshStatus(); };
                stage.Controls.Add(session.Frame); session.Frame.Visible = false;
                sessions.Add(session); choice.Items.Add(session); choice.SelectedItem = session;
                ShowSelected();
                IntPtr initial=PlayNative.Find(session.Known,session.Title);
                if(initial!=IntPtr.Zero) session.Host.AttachWindow(initial,identity.Pid,identity.StartedUtcTicks);
                RefreshStatus();
                timer.Interval=150;
            }
            catch (Exception) { status.Text = "The launched window could not be verified. It remains open outside FishBowl."; }
        }
        public void Adopt(string executable, string title)
        {
            string path;
            try { path = Path.GetFullPath(executable); } catch { status.Text = "Choose an emulator executable first."; return; }
            var matches = new List<Session>();
            foreach(var session in sessions)
                foreach(var identity in session.Known)
                    try
                    {
                        using(var running=Process.GetProcessById(identity.Pid))
                            if(!running.HasExited && running.StartTime.ToUniversalTime().Ticks==identity.StartedUtcTicks && string.Equals(PlayNative.Executable(running),path,StringComparison.OrdinalIgnoreCase))
                            { if (!matches.Contains(session)) matches.Add(session); }
                    }
                    catch { }
            if (matches.Count == 1)
            {
                var matched = matches[0]; matched.External=false; matched.Added=DateTime.UtcNow;
                choice.SelectedItem=matched; ShowSelected(); return;
            }
            if (matches.Count > 1)
            {
                using (var dialog = new NextDialog("Show running window in Play", 620, 300))
                {
                    var names = matches.Select(s => s.Title + " (" + s.Known[0].Pid + ")").ToList();
                    var select = NextDialog.Choice(names, names[0]); select.Dock=DockStyle.Top; dialog.Body.Controls.Add(select);
                    dialog.Action("Show in Play", delegate
                    {
                        var matched=matches[names.IndexOf(select.Text)];matched.External=false;matched.Added=DateTime.UtcNow;
                        choice.SelectedItem=matched;ShowSelected();dialog.Close();
                    });
                    dialog.Action("Cancel", dialog.Close);dialog.ShowDialog(FindForm());
                }
                return;
            }
            var candidates = new List<Process>(); bool unverified = false;
            foreach (Process process in Process.GetProcesses())
            {
                try
                {
                    if (!process.HasExited && string.Equals(PlayNative.Executable(process), path, StringComparison.OrdinalIgnoreCase) &&
                        PlayNative.Find(new[] { new SessionProcess { Pid = process.Id, StartedUtcTicks = process.StartTime.ToUniversalTime().Ticks } }) != IntPtr.Zero) candidates.Add(process);
                    else process.Dispose();
                }
                catch {
                    try { if (string.Equals(process.ProcessName, Path.GetFileNameWithoutExtension(path), StringComparison.OrdinalIgnoreCase)) unverified = true; } catch { }
                    process.Dispose();
                }
            }
            try
            {
                if (candidates.Count == 0) { status.Text = unverified ? "Windows could not verify the running emulator. Check its permissions and use its own window, then retry." : "No responding game window is available. Finish any emulator startup dialog, then retry opening it in Play."; return; }
                using (var dialog = new NextDialog("Show running window in Play", 620, 300))
                {
                    var names = candidates.Select(p => (string.IsNullOrWhiteSpace(p.MainWindowTitle) ? title : p.MainWindowTitle) + " (" + p.Id + ")").ToList();
                    var select = NextDialog.Choice(names, names[0]); select.Dock = DockStyle.Top; dialog.Body.Controls.Add(select);
                    dialog.Action("Show in Play", delegate { Launch(candidates[names.IndexOf(select.Text)], title); dialog.Close(); });
                    dialog.Action("Cancel", dialog.Close); dialog.ShowDialog(FindForm());
                }
            }
            finally { foreach (Process process in candidates) process.Dispose(); }
        }
        void ShowSelected()
        {
            var selected = Selected(); foreach (var session in sessions) session.Frame.Visible = session == selected && !session.External;
            if (selected != null && stage.Controls.GetChildIndex(selected.Frame) != 0) selected.Frame.BringToFront(); RefreshStatus();
        }
        void RefreshStatus()
        {
            if (reportedSessions != HasSessions) {
                reportedSessions = HasSessions;
                var changed = SessionStateChanged; if (changed != null) changed(this, EventArgs.Empty);
            }
            var selected = Selected();
            choice.Enabled = selected != null;
            fullscreenButton.Text = fullScreenActive ? "Exit full screen" : "Full screen";
            fullscreenButton.Enabled = selected != null || fullScreenActive;
            externalButton.Enabled = selected != null;
            externalButton.Text=selected!=null&&selected.External?"Return to Play":"Open in window";
            externalButton.AccessibleName=externalButton.Text;
            retryButton.Enabled = selected != null && (selected.External || !selected.Host.IsAttached);
            shareButton.Enabled = selected != null;
            moreButton.Enabled = selected != null;
            controlsButton.Enabled = selected != null && !selected.External;
            controlsButton.Text = selected != null && selected.View.ShowControls ? "Hide emulator controls" : "Show emulator controls";
            bool embedded = selected != null && !selected.External && selected.Host.IsAttached;
            if (selected != null) selected.Frame.Visible = !selected.External;
            moveButton.Enabled = embedded && (!selected.Frame.Movable || selected.Frame.FullscreenFit);
            fitButton.Enabled = embedded && selected.Frame.Movable;
            empty.Visible = selected == null;
            if (selected == null) status.Text = "Launch a game or emulator to show it here.";
            else if (!string.IsNullOrEmpty(selected.Notice)) status.Text = selected.Title + ": " + selected.Notice;
            else if (selected.External) status.Text = selected.Title + " is open in its own window. Return to Play brings the same game back.";
            else if (selected.Host.IsAttached) status.Text = selected.Title + " is running in Play. " +
                (selected.Frame.Movable && !selected.Frame.FullscreenFit ? "Drag its title bar to move it; Fit to Play restores the full viewport." : "Move window lets you reposition it within Play.") + " Click the game for input.";
            else if ((DateTime.UtcNow - selected.Added).TotalSeconds > 20) status.Text = selected.Title + ": " + (selected.Host.LastError ?? "No compatible game window is available yet. Finish any emulator startup dialog, then choose Show in Play; Open in window keeps the session available.");
            else status.Text = "Waiting for " + selected.Title + " to open its game window...";
        }
        void Tick(object sender, EventArgs e)
        {
            if (disposing || sessions.Count == 0) { timer.Stop(); return; }
            foreach (var session in sessions) if (session.Host.IsAnchored) session.Host.RefreshPlacement();
            if (snapshot == null) { snapshot = Task.Factory.StartNew<List<SessionProcess>>(delegate { return SessionLedger.ProcessSnapshot(); }); return; }
            if (!snapshot.IsCompleted) return;
            if (snapshot.IsFaulted) { snapshot = null; RefreshStatus(); return; }
            var live = snapshot.Result; snapshot = null;
            timer.Interval=sessions.Any(s=>!s.External&&!s.Host.IsAttached&&(DateTime.UtcNow-s.Added).TotalSeconds<=20) ? 150 : (Visible ? 1000 : 2000);
            var keys = new HashSet<string>(live.Select(p => p.Key));
            foreach (var session in sessions.ToArray())
            {
                foreach (var known in session.Known)
                {
                    Process handle;
                    if (session.Handles.TryGetValue(known.Key, out handle))
                        try { if (handle.HasExited) known.EndedUtcTicks = handle.ExitTime.ToUniversalTime().Ticks; } catch { }
                }
                bool added;
                do
                {
                    added = false;
                    foreach (var candidate in live)
                    {
                        if (session.Known.Count >= 128 || session.Before.Contains(candidate.Key) || session.Known.Any(p => p.Key == candidate.Key)) continue;
                        var parent = session.Known.FirstOrDefault(p => p.Pid == candidate.ParentPid && candidate.StartedUtcTicks >= p.StartedUtcTicks &&
                            (keys.Contains(p.Key) || p.EndedUtcTicks > 0 && candidate.StartedUtcTicks <= p.EndedUtcTicks));
                        if (parent == null) continue;
                        session.Known.Add(candidate); added = true;
                        try
                        {
                            var owned = Process.GetProcessById(candidate.Pid);
                            if (owned.StartTime.ToUniversalTime().Ticks == candidate.StartedUtcTicks) session.Handles.Add(candidate.Key, owned); else owned.Dispose();
                        }
                        catch { }
                    }
                } while (added);
                bool running = session.Known.Any(p => keys.Contains(p.Key));
                if (!running && (DateTime.UtcNow - session.Added).TotalSeconds > 3)
                {
                    sessions.Remove(session); choice.Items.Remove(session); session.Dispose();
                    Store.Log("Play session ended: " + session.Title); continue;
                }
                if (!session.External && ((!session.Host.IsAttached && ((DateTime.UtcNow - session.Added).TotalSeconds <= 20 || session.Host.GameWindow!=IntPtr.Zero)) || session.Host.IsAttached && (DateTime.UtcNow-session.Added).TotalSeconds<=20 && PlayNative.Rank(session.Host.GameWindow,session.Title)<2))
                {
                    IntPtr candidate = PlayNative.Find(session.Known.Where(p => keys.Contains(p.Key)),session.Title);
                    if (candidate != IntPtr.Zero && (!session.Host.IsAttached || PlayNative.Rank(candidate,session.Title)>PlayNative.Rank(session.Host.GameWindow,session.Title)))
                    {
                        uint pid; PlayNative.GetWindowThreadProcessId(candidate, out pid);
                        var identity = session.Known.First(p => p.Pid == pid && keys.Contains(p.Key));
                        session.Host.AttachWindow(candidate, identity.Pid, identity.StartedUtcTicks);
                    }
                }
                HideFrontend(session);
            }
            if (choice.SelectedIndex < 0 && choice.Items.Count > 0) choice.SelectedIndex = 0;
            ShowSelected();
            if (sessions.Count == 0) timer.Stop();
        }
        public bool PrepareHandleChange()
        {
            bool success=true;
            foreach(var session in sessions) if(!session.Host.PrepareHandleChange()) success=false;
            return success;
        }
        void HideFrontend(Session session)
        {
            if(session.External || !session.Host.IsAttached || session.View.ShowControls || session.ViewProfile==null) return;
            string vendor=PlayNative.NormalizeCaption(Path.GetFileNameWithoutExtension(session.ViewProfile.Executable??"").Split('-','_').FirstOrDefault());
            if(vendor.Length<3)return;
            PlayNative.EnumWindows(delegate(IntPtr window,IntPtr unused) {
                if(window==session.Host.GameWindow || session.Frontends.Any(f=>f.Window==window) || !PlayNative.IsWindowVisible(window) || !PlayNative.IsWindowEnabled(window) || PlayNative.IsHungAppWindow(window) || PlayNative.GetWindow(window,4)!=IntPtr.Zero || (PlayNative.GetLong(window,PlayNative.ExStyle)&1)!=0)return true;
                uint pid;PlayNative.GetWindowThreadProcessId(window,out pid);
                var identity=session.Known.FirstOrDefault(p=>p.Pid==pid&&PlayNative.Matches(window,p.Pid,p.StartedUtcTicks));if(identity==null)return true;
                string caption=PlayNative.WindowCaption(window);string normalized=PlayNative.NormalizeCaption(caption);
                if(!normalized.StartsWith(vendor,StringComparison.Ordinal) || caption.IndexOfAny(new[]{'|',':'})>=0 || new[]{"settings","configuration","error","warning","save","open","load"}.Any(normalized.Contains) || PlayNative.Rank(window,session.Title)>=PlayNative.Rank(session.Host.GameWindow,session.Title))return true;
                var placement=new PlayNative.Placement{Length=Marshal.SizeOf(typeof(PlayNative.Placement))};
                if(PlayNative.GetWindowPlacement(window,ref placement)&&PlayNative.SetProp(window,session.FrontendMarker,new IntPtr(1))) {
                    session.Frontends.Add(new Session.Frontend{Window=window,Pid=identity.Pid,Started=identity.StartedUtcTicks,Placement=placement});PlayNative.ShowWindowAsync(window,0);
                }return true;
            },IntPtr.Zero);
        }
        public void ResumeHandleChange()
        {
            foreach(var session in sessions) if(!session.External) session.Host.ResumeHandleChange();
            RefreshStatus();
        }
        public void DetachAll() { TryDetachAll(); }
        public bool TryDetachAll()
        {
            bool success=true;
            foreach(var session in sessions) if(session.RestoreFrontends() && session.Host.TryDetach()) session.External=true; else success=false;
            RefreshStatus(); return success;
        }
        protected override void Dispose(bool disposingValue)
        {
            if (disposingValue && !disposing)
            {
                disposing = true; timer.Stop(); timer.Dispose(); DetachAll();
                foreach (var session in sessions) session.Dispose(); sessions.Clear();
            }
            base.Dispose(disposingValue);
        }
    }
}
