using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using Avalonia.Controls;
using Avalonia.Interactivity;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using Newtonsoft.Json;

namespace pozdeeva_demo_6;

public partial class MainWindow1 : Window
{
    // Инициализация главного окна приложения
    public MainWindow1()
    {
        InitializeComponent(); // Загружает элементы пользовательского интерфейса
    }

    // Событие загрузки клиентских данных с эмулятора
    private void GetDataFromAPI(object? sender, RoutedEventArgs e)
    {
        HttpClient httpClient = new HttpClient(); // Инициализация клиента для выполнения HTTP-запросов
        HttpRequestMessage httpRequest =
            new HttpRequestMessage(HttpMethod.Get, "http://prb.sylas.ru/TransferSimulator/fullName"); // API  !!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
        var httpResponse = httpClient.Send(httpRequest); // Выполняет GET-запрос к эмулятору
        dynamic parsedData = JsonConvert.DeserializeObject(httpResponse.Content.ReadAsStringAsync().Result); // Десериализация ответа — ожидается объект с полем "value"
        FIO.Text = parsedData.value; // Отображает полученное значение ФИО в соответствующем поле формы
    }

    // Событие проверки данных клиента и сохранения результата в тест-кейс
    private void SendResultTest(object? sender, RoutedEventArgs e)
    {
        string docxFilePath = "TestCase.docx"; // документ  !!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
        
        // ВАРИАНТ  !!!!!!!!!!!!!!!!!!!!!!!!!!!!!!
        string validationPattern = @"^[А-ЯЁ][а-яё]+ [А-ЯЁ][а-яё]+ [А-ЯЁ][а-яё]+$"; // Шаблон для проверки корректности ФИО
        string validationPattern = @"^\d{2} \d{2} \d{6}$"; // Шаблон для проверки серии и номера паспорта
        string validationPattern = @"^[^@]+@[^@]+\.[^@]+$"; // Шаблон для проверки адреса электронной почты
        string validationPattern = @"^\+7 \d{3} \d{3}-\d{2}-\d{2}$"; // Шаблон для проверки номера телефона
        Regex validator = new Regex(validationPattern); // Создаёт объект регулярного выражения по заданному шаблону

        // Проверяет, соответствует ли значение поля FIO установленному шаблону валидации
        if (validator.IsMatch(FIO.Text))
        {
            Result.Text = "ФИО не содержит запрещенные символы"; // Условие выполнено — выводит сообщение об успешной проверке
            ReplaceTextInDocx(docxFilePath, "Result", "Успешно"); // Фиксирует положительный результат в документе
        }
        else
        {
            Result.Text = "ФИО содержит запрещенные символы"; // Условие не выполнено — выводит сообщение об ошибке валидации
            ReplaceTextInDocx(docxFilePath, "#res#", "Не успешно"); // Фиксирует отрицательный результат в документе
        }
    }
    
    // Метод замены текста по заданному шаблону в документе .docx
    private void ReplaceTextInDocx(string docxFilePath, string searchText, string replaceText)
    {
        // Открывает документ Word на чтение и запись
        using (WordprocessingDocument wordDoc = WordprocessingDocument.Open(docxFilePath, true))
        {
            var documentBody = wordDoc.MainDocumentPart.Document.Body; // Получает основное содержимое документа
            var textFragments = documentBody.Descendants<Run>(); // Извлекает все фрагменты текста из тела документа

            // Перебирает каждый текстовый фрагмент для поиска совпадения
            foreach (var fragment in textFragments)
            {
                // Ищет внутри фрагмента текстовый элемент, начинающийся с искомой строки
                var targetText = fragment.Elements<Text>().Where(t => t.Text.StartsWith(searchText)).FirstOrDefault();

                // Если подходящий элемент найден — выполняет замену
                if (targetText != null)
                {
                    targetText.Text = replaceText; // Подставляет новое значение вместо найденного
                    break;
                }
            }
            wordDoc.MainDocumentPart.Document.Save(); // Сохраняет внесённые изменения в файл
        }
    }
    
}
