using System.Configuration;
using System.Data;
using System.Windows;

namespace Ugiw;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnMainWindowClose;

        Bootstrapper.Run(this);
    }
}