using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;

namespace pozdeeva_demo;

public partial class AdminWindow : Window
{
    public AdminWindow()
    {
        InitializeComponent();
    }

    // инициализация разметки окна
    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    // нажатие кнопки сохранения изменений
    private void ButtonClickEdit(object? sender, RoutedEventArgs e)
    {
        ClearStatus("addStatus");
        ClearStatus("unlockStatus");

        string currentLogin = this.FindControl<TextBox>("existLogin")!.Text  ?? "";
        string updatedLogin = this.FindControl<TextBox>("changedLogin")!.Text ?? "";
        string updatedPass  = this.FindControl<TextBox>("changedPass")!.Text  ?? "";

        // без текущего логина редактирование невозможно
        if (string.IsNullOrWhiteSpace(currentLogin))
        {
            SetStatus("editStatus", "Введите текущий логин", false);
            return;
        }

        // нужно изменить хотя бы один из параметров
        if (string.IsNullOrWhiteSpace(updatedLogin) && string.IsNullOrWhiteSpace(updatedPass))
        {
            SetStatus("editStatus", "Введите новый логин или новый пароль", false);
            return;
        }

        var database = new Database();

        if (!database.UserExists(currentLogin))
        {
            SetStatus("editStatus", "Пользователь не найден", false);
            return;
        }

        if (!string.IsNullOrWhiteSpace(updatedLogin) && updatedLogin != currentLogin && database.UserExists(updatedLogin))
        {
            SetStatus("editStatus", "Такой логин уже существует", false);
            return;
        }

        if (!database.UpdateUser(updatedLogin, updatedPass, currentLogin))
        {
            SetStatus("editStatus", "Не удалось изменить пользователя", false);
            return;
        }

        SetStatus("editStatus", "Пользователь изменён", true);
    }

    // нажатие кнопки добавления нового пользователя
    private void ButtonClickAdd(object? sender, RoutedEventArgs e)
    {
        ClearStatus("editStatus");
        ClearStatus("unlockStatus");

        string login = this.FindControl<TextBox>("newUserLogin")!.Text ?? "";
        string pass  = this.FindControl<TextBox>("newUserPass")!.Text  ?? "";

        // оба поля обязательны для регистрации
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(pass))
        {
            SetStatus("addStatus", "Введите логин и пароль", false);
            return;
        }

        var database = new Database();

        if (database.UserExists(login))
        {
            SetStatus("addStatus", "Такой логин уже существует", false);
            return;
        }

        if (!database.RegisterUser(login, pass))
        {
            SetStatus("addStatus", "Не удалось добавить пользователя", false);
            return;
        }

        SetStatus("addStatus", "Пользователь добавлен", true);
    }

    // нажатие кнопки снятия блокировки
    private void ButtonClickUnlock(object? sender, RoutedEventArgs e)
    {
        ClearStatus("addStatus");
        ClearStatus("editStatus");

        string login = this.FindControl<TextBox>("unlockLogin")!.Text ?? "";

        if (string.IsNullOrWhiteSpace(login))
        {
            SetStatus("unlockStatus", "Введите логин", false);
            return;
        }

        var database = new Database();

        if (!database.UserExists(login))
        {
            SetStatus("unlockStatus", "Пользователь не найден", false);
            return;
        }

        if (!database.UnblockUser(login))
        {
            SetStatus("unlockStatus", "Не удалось разблокировать пользователя", false);
            return;
        }

        SetStatus("unlockStatus", "Пользователь разблокирован", true);
    }

    // сбрасывает видимость статусного сообщения
    private void ClearStatus(string controlName)
    {
        var tb = this.FindControl<TextBlock>(controlName)!;
        tb.IsVisible = false;
    }

    // отображает статусное сообщение нужным цветом
    private void SetStatus(string controlName, string message, bool success)
    {
        var tb = this.FindControl<TextBlock>(controlName)!;
        tb.Foreground = success ? Brushes.SeaGreen : Brushes.Firebrick;
        tb.Text       = message;
        tb.IsVisible  = true;
    }
}
