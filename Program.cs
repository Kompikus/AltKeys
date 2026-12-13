using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Security.Principal;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("Замена клавиш")]
[assembly: AssemblyProduct("AltKeys")]
[assembly: AssemblyDescription("Переназначение сочетаний клавиш для Windows")]
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

namespace AltKeys
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            bool trayOnly = Array.Exists(args, a => String.Equals(a, "--tray", StringComparison.OrdinalIgnoreCase));
            try
            {
                string id = @"Local\AltKeys." + WindowsIdentity.GetCurrent().User.Value;
                bool first;
                using (var show = new EventWaitHandle(false, EventResetMode.AutoReset, id + ".Show"))
                using (var singleton = new Mutex(false, id + ".Instance", out first))
                {
                    if (!first) { if (!trayOnly) show.Set(); return; }
                    var store = new SettingsStore(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                        "AltKeys", "rules.xml"));
                    var rules = store.Load();
                    using (var icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath))
                    using (var keyboard = new Keyboard(rules))
                    using (var form = new MainWindow(store, rules, keyboard, icon))
                    {
                        IntPtr handle = form.Handle;
                        var wait = ThreadPool.RegisterWaitForSingleObject(show, delegate {
                            try { form.BeginInvoke(new Action(form.ShowSettings)); }
                            catch (InvalidOperationException) { }
                        }, null, Timeout.Infinite, false);
                        try
                        {
                            form.FormClosed += delegate { Application.ExitThread(); };
                            if (!trayOnly) form.ShowSettings();
                            Application.Run();
                        }
                        finally { wait.Unregister(null); }
                    }
                }
            }
            catch (Exception ex) { Ui.Error(null, ex.Message); }
        }
    }
}
