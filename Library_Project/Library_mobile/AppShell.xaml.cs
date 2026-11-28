using Library_mobile.Views;

namespace Library_mobile;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute(nameof(HistoryPage), typeof(HistoryPage));
    }
}