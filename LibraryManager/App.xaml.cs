using System.Windows;
using LibraryManager.Data;

namespace LibraryManager;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        DbInitializer.Initialize();
        base.OnStartup(e);
    }
}
