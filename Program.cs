using ProductionPlanner.Data;
using ProductionPlanner.UI;

namespace ProductionPlanner;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Database.Initialize();
        Application.Run(new MainForm());
    }
}
