using System.Windows.Forms;
namespace EmulatorHub
{
    public partial class MainForm
    {
        private AquariumDesktop.CornerLauncher cornerLauncher;
        private void InitializeCornerLauncher(bool preview)
        {
            if (preview) return;
            Shown += delegate
            {
                cornerLauncher = new AquariumDesktop.CornerLauncher(this, Store.DataDirectory, 1, true, delegate
                {
                    Show(); if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
                    Activate();
                });
            };
        }
        private void ShowCornerLauncherSettings() { if (cornerLauncher != null) cornerLauncher.Edit(); }
    }
}
