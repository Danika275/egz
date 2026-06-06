using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;

namespace pozdeeva_demo;

public partial class MainWindow : Window
{
    // порядок плиток капчи в текущий момент
    public int[] tileOrder = { 1, 2, 3, 4 };

    // индекс выбранной плитки; -1 означает, что выбор ещё не сделан
    public int selectedIdx = -1;

    // счётчик ошибок на случай, если пользователь отсутствует в базе
    public int localFailCount = 0;

    public MainWindow()
    {
        InitializeComponent();
        ShuffleContent();
    }

    // инициализация разметки окна
    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }

    // нажатие кнопки входа
    private void Button_OnClick(object? sender, RoutedEventArgs e)
    {
        var msgBlock  = this.FindControl<TextBlock>("statusText")!;
        var loginBox  = this.FindControl<TextBox>("loginField")!;
        var passBox   = this.FindControl<TextBox>("passField")!;

        msgBlock.IsVisible = false;

        string login    = loginBox.Text ?? "";
        string password = passBox.Text  ?? "";

        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrWhiteSpace(password))
        {
            ShowError("Введите логин и пароль");
            return;
        }

        var db = new Database();

        // блокировка проверяется до ввода пароля
        if (db.IsUserBlocked(login))
        {
            ShowError("Учётная запись заблокирована. Обратитесь к администратору");
            return;
        }

        // неверная капча засчитывается как ошибка входа
        if (!IsPuzzleTrue())
        {
            RegisterFailedAttempt(db, login, "Капча собрана неверно");
            ShuffleContent();
            return;
        }

        string role = db.Login(login, password);

        if (role == "blocked")
        {
            ShowError("Учётная запись заблокирована. Обратитесь к администратору");
            return;
        }

        if (role == "admin")
        {
            // успешный вход обнуляет накопленные ошибки
            db.ResetFailedAttempts(login);
            localFailCount = 0;

            var adminWin = new AdminWindow();
            adminWin.Show();
            Close();
            return;
        }

        if (role == "user")
        {
            db.ResetFailedAttempts(login);
            localFailCount = 0;
            ShowInfo("Вы вошли как пользователь");
            return;
        }

        RegisterFailedAttempt(db, login, "Неверный логин или пароль");
    }

    // первый клик запоминает плитку, второй — меняет их местами
    private void PuzzleClick(object? sender, RoutedEventArgs e)
    {
        Button btn = (Button)sender!;
        int idx = 0;

        // FindControl используется для обращения к кнопкам по имени
        if (btn == this.FindControl<Button>("Tile1")) idx = 0;
        if (btn == this.FindControl<Button>("Tile2")) idx = 1;
        if (btn == this.FindControl<Button>("Tile3")) idx = 2;
        if (btn == this.FindControl<Button>("Tile4")) idx = 3;

        if (selectedIdx == -1)
        {
            selectedIdx = idx;
            return;
        }

        (tileOrder[selectedIdx], tileOrder[idx]) = (tileOrder[idx], tileOrder[selectedIdx]);
        selectedIdx = -1;
        UpdateButton();
    }

    // сброс и перемешивание капчи
    private void Button_ResetCaptcha(object? sender, RoutedEventArgs e)
    {
        ShuffleContent();
    }

    // случайная перестановка плиток капчи
    public void ShuffleContent()
    {
        Random rng = new Random();

        for (int i = 0; i < tileOrder.Length; i++)
        {
            int j = rng.Next(tileOrder.Length);
            (tileOrder[i], tileOrder[j]) = (tileOrder[j], tileOrder[i]);
        }

        UpdateButton();
    }

    // отображает актуальный порядок плиток на кнопках
    public void UpdateButton()
    {
        this.FindControl<Button>("Tile1")!.Content = tileOrder[0];
        this.FindControl<Button>("Tile2")!.Content = tileOrder[1];
        this.FindControl<Button>("Tile3")!.Content = tileOrder[2];
        this.FindControl<Button>("Tile4")!.Content = tileOrder[3];
    }

    // возвращает true, если порядок плиток верный
    public bool IsPuzzleTrue()
    {
        return tileOrder[0] == 1 &&
               tileOrder[1] == 2 &&
               tileOrder[2] == 3 &&
               tileOrder[3] == 4;
    }

    // увеличивает счётчик ошибок — в базе или локально
    private void RegisterFailedAttempt(Database db, string login, string message)
    {
        int count;

        if (db.UserExists(login))
            count = db.AddFailedAttempt(login);
        else
            count = ++localFailCount;

        if (count >= 3)
            ShowError("Учётная запись заблокирована. Обратитесь к администратору");
        else
            ShowError($"{message} ({count}/3)");
    }

    // выводит сообщение об ошибке
    private void ShowError(string message)
    {
        var msgBlock = this.FindControl<TextBlock>("statusText")!;
        msgBlock.Foreground = Avalonia.Media.Brushes.Firebrick;
        msgBlock.Text       = message;
        msgBlock.IsVisible  = true;
    }

    // выводит информационное сообщение
    private void ShowInfo(string message)
    {
        var msgBlock = this.FindControl<TextBlock>("statusText")!;
        msgBlock.Foreground = Avalonia.Media.Brushes.SeaGreen;
        msgBlock.Text       = message;
        msgBlock.IsVisible  = true;
    }
}
