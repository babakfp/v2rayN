namespace v2rayN.Desktop.Views;

public partial class StartupErrorWindow : Window
{
    public StartupErrorWindow()
        : this(string.Empty)
    {
    }

    public StartupErrorWindow(string message)
    {
        InitializeComponent();
        Title = Global.AppName;
        txtMessage.Text = message;
    }

    private void CloseButton_Click(object? sender, RoutedEventArgs e)
    {
        Close();
    }
}
