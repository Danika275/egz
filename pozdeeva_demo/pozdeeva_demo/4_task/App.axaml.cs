using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace pozdeeva_demo;

public partial class App : Application
{
    // загрузка разметки App.axaml и общих стилей приложения
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    // после инициализации открывается главное окно авторизации
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow();
        }

        base.OnFrameworkInitializationCompleted();
    }
}