using System.Windows;

namespace SyncAgentX.WindowsClient;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;
        
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            if (App.AgentClient != null)
            {
                await App.AgentClient.ConnectAsync();
                AppendLog("Connected to server");
            }
        }
        catch (Exception ex)
        {
            AppendLog($"Connection error: {ex.Message}");
        }
    }

    public void AppendLog(string message)
    {
        LogTextBox.AppendText($"[{DateTime.Now:HH:mm:ss}] {message}\n");
        LogTextBox.ScrollToEnd();
    }
}
