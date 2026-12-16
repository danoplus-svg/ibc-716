using Ibc716Utility.Data;
using Ibc716Utility.Forms;

namespace Ibc716Utility;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        var repo = new ProfileRepository();
        Application.Run(new MainForm(repo));
    }
}
