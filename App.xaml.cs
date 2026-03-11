namespace SpaceMeteorDodge;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();

        // AppShell kullanılarak başlatılıyor
        MainPage = new AppShell();
    }
}

