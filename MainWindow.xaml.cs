using System.Numerics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace ThreadsAndAsyncHomework;

public partial class MainWindow : Window
{
    private readonly CancellationTokenSource closing = new();

    public MainWindow()
    {
        InitializeComponent();
        for (int i = 0; i < 5; i++)
            AddBar(RaceBars, $"Кінь {i + 1}");
        Closed += (_, _) => closing.Cancel();
    }

    private static ProgressBar AddBar(Panel panel, string name)
    {
        panel.Children.Add(new TextBlock { Text = name, Margin = new Thickness(4, 3, 4, 0) });
        var bar = new ProgressBar { Minimum = 0, Maximum = 100 };
        panel.Children.Add(bar);
        return bar;
    }

    private Action<BarUpdate> CreateUpdate(ProgressBar bar)
    {
        var progress = new Progress<BarUpdate>(update =>
        {
            if (closing.IsCancellationRequested) return;
            bar.Value = update.Value;
            bar.Foreground = new SolidColorBrush(Color.FromRgb(update.Red, update.Green, update.Blue));
        });
        return ((IProgress<BarUpdate>)progress).Report;
    }

    /*
    Завдання 1
    Створіть додаток "Танцюючі прогрес-бари". Додаток відображає набір прогрес-барів.
    Їх кількість визначається користувачем. Після натискання на кнопку прогрес-бари
    починають заповнюватися (величини процесу заповнення і колір визначаються
    випадковим чином). Використовуйте механізм багатопоточності.
    */
    private async void Dance_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(BarCount.Text, out int count) || count < 1)
        {
            MessageBox.Show("Введіть додатну кількість прогрес-барів.");
            return;
        }

        DanceButton.IsEnabled = false;
        DanceBars.Children.Clear();
        DanceStatus.Text = "Заповнення...";

        try
        {
            var workers = new List<Task>();
            for (int i = 0; i < count; i++)
            {
                var bar = AddBar(DanceBars, $"Прогрес-бар {i + 1}");
                var update = CreateUpdate(bar);
                workers.Add(Task.Run(() => HomeworkTasks.FillBar(update, true, closing.Token), closing.Token));
            }
            await Task.WhenAll(workers);
            DanceStatus.Text = "Завершено";
        }
        catch (OperationCanceledException) { }
        finally { DanceButton.IsEnabled = true; }
    }

    /*
    Завдання 2
    Створіть емуляцію кінних перегонів. У перегонах беруть участь п'ять коней.
    Кожен кінь — це окремий прогрес-бар. При натисканні кнопки Старт починаються
    перегони. Швидкість бігу кожного коня визначається в процесі перегонів
    випадковим чином. За підсумками перегонів потрібно показати таблицю результатів.
    Використовуйте механізм багатопоточності.
    */
    private async void Race_Click(object sender, RoutedEventArgs e)
    {
        RaceButton.IsEnabled = false;
        RaceResults.ItemsSource = null;
        var bars = RaceBars.Children.OfType<ProgressBar>().ToArray();
        foreach (var bar in bars) bar.Value = 0;

        try
        {
            RaceResults.ItemsSource = await HomeworkTasks.RunRace(bars.Select(CreateUpdate).ToArray(), closing.Token);
        }
        catch (OperationCanceledException) { }
        finally { RaceButton.IsEnabled = true; }
    }

    /*
    Завдання 3
    Створіть додаток для підрахунку всіх чисел Фібоначчі від 0 до межі, зазначеної
    користувачем. Використовуйте віконний інтерфейс і механізми асинхронності.
    */
    private async void Fib_Click(object sender, RoutedEventArgs e)
    {
        if (!BigInteger.TryParse(FibLimit.Text, out BigInteger limit) || limit < 0)
        {
            MessageBox.Show("Введіть невід'ємну цілу межу.");
            return;
        }

        FibButton.IsEnabled = false;
        FibStatus.Text = "Обчислення...";
        FibResults.ItemsSource = null;
        try
        {
            var values = await Task.Run(() => HomeworkTasks.Fibonacci(limit, closing.Token), closing.Token);
            FibResults.ItemsSource = values;
            FibStatus.Text = $"Кількість чисел: {values.Count}";
        }
        catch (OperationCanceledException) { }
        finally { FibButton.IsEnabled = true; }
    }

    /*
    Завдання 4
    Створіть додаток для пошуку слова в деякому файлі. Слово і шлях до файлу
    вказуються користувачем. Для розв'язання задачі використовуйте віконний
    інтерфейс і асинхронність. За підсумками пошуку додаток має показати
    скільки разів слово зустрілося у файлі.
    */
    private async void File_Click(object sender, RoutedEventArgs e)
    {
        string path = FilePath.Text.Trim();
        string word = FileWord.Text.Trim();
        if (!File.Exists(path) || word.Length == 0)
        {
            MessageBox.Show("Вкажіть існуючий файл і слово.");
            return;
        }

        FileButton.IsEnabled = false;
        FileResult.Text = "Пошук...";
        try
        {
            long count = await Task.Run(() => HomeworkTasks.CountWordAsync(path, word, closing.Token), closing.Token);
            FileResult.Text = $"Слово «{word}» зустрілося {count} раз(ів).";
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            FileResult.Text = ex.Message;
        }
        finally { FileButton.IsEnabled = true; }
    }

    /*
    Завдання 5
    Створіть додатки для пошуку слова у файлах деякої директорії. Вхід у піддиректорії
    обов'язковий. Слово і шлях до директорії вказуються користувачем. Для розв'язання
    задачі використовуйте віконний інтерфейс і асинхронність. За підсумками пошуку
    додаток має показати звіт у форматі:
    - Назва файлу: ......
    - Шлях до файлу: ....
    - Кількість входжень слова: ....
    */
    private async void Folder_Click(object sender, RoutedEventArgs e)
    {
        string path = FolderPath.Text.Trim();
        string word = FolderWord.Text.Trim();
        if (!Directory.Exists(path) || word.Length == 0)
        {
            MessageBox.Show("Вкажіть існуючу директорію і слово.");
            return;
        }

        FolderButton.IsEnabled = false;
        FolderStatus.Text = "Пошук...";
        FolderResults.ItemsSource = null;
        try
        {
            var results = await Task.Run(() => HomeworkTasks.SearchDirectoryAsync(path, word, closing.Token), closing.Token);
            FolderResults.ItemsSource = results.Select(result =>
                $"Назва файлу: {result.Name}\nШлях до файлу: {result.Path}\nКількість входжень слова: {result.Count?.ToString() ?? "Недоступно"}" +
                (result.Error == null ? "" : $"\nПомилка: {result.Error}")).ToList();
            FolderStatus.Text = $"Опрацьовано файлів: {results.Count(r => r.Count.HasValue)}";
        }
        catch (OperationCanceledException) { }
        finally { FolderButton.IsEnabled = true; }
    }

    private void SelectFile_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog();
        if (dialog.ShowDialog() == true)
            FilePath.Text = dialog.FileName;
    }

    private void SelectFolder_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog();
        if (dialog.ShowDialog() == true)
            FolderPath.Text = dialog.FolderName;
    }
}
