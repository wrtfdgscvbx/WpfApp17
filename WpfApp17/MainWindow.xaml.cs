using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace WpfApp17
{
    public partial class MainWindow : Window
    {
        private Process _notepadProcess;
        private CancellationTokenSource _fileCts;
        private readonly object _lockObj = new();
        private int _counter = 0;
        private readonly SemaphoreSlim _semaphore = new(3);

        public MainWindow()
        {
            InitializeComponent();
        }


        private void StartNotepadBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_notepadProcess != null && !_notepadProcess.HasExited)
                {
                    MessageBox.Show("Notepad уже запущен!");
                    return;
                }

                _notepadProcess = new Process
                {
                    StartInfo = new ProcessStartInfo("notepad.exe"),
                    EnableRaisingEvents = true
                };
                _notepadProcess.Exited += Notepad_Exited;
                _notepadProcess.Start();

                NotepadStatus.Text = $"Статус: Notepad запущен (PID {_notepadProcess.Id})";
            }
            catch (Exception ex)
            {
                NotepadStatus.Text = $"Ошибка: {ex.Message}";
            }
        }

        private void Notepad_Exited(object sender, EventArgs e)
        {
            Dispatcher.Invoke(() => NotepadStatus.Text = "Статус: Notepad завершён");
        }


        private async void LoadFileBtn_Click(object sender, RoutedEventArgs e)
        {
            string path = "bigfile.txt";

            if (!File.Exists(path))
            {
                using var sw = new StreamWriter(path);
                for (int i = 0; i < 2000; i++)
                    sw.WriteLine($"Строка {i + 1}");
            }

            LoadFileBtn.IsEnabled = false;
            StopFileBtn.IsEnabled = true;
            ProgressLabel.Content = "Загрузка...";
            ProgressBar.Value = 0;

            _fileCts = new CancellationTokenSource();
            var token = _fileCts.Token;

            await Task.Run(() =>
            {
                var lines = File.ReadAllLines(path);
                int total = lines.Length;

                for (int i = 0; i < total; i++)
                {
                    if (token.IsCancellationRequested)
                    {
                        Dispatcher.Invoke(() => ProgressLabel.Content = "Остановлено пользователем");
                        return;
                    }

                    Thread.Sleep(2);
                    int progress = (i + 1) * 100 / total;

                    Dispatcher.Invoke(() =>
                    {
                        ProgressBar.Value = progress;
                        ProgressLabel.Content = $"Обработано {i + 1}/{total} ({progress}%)";
                    });
                }

                Dispatcher.Invoke(() => ProgressLabel.Content = "Загрузка завершена");
            }, token);

            LoadFileBtn.IsEnabled = true;
            StopFileBtn.IsEnabled = false;
        }

        private void StopFileBtn_Click(object sender, RoutedEventArgs e)
        {
            _fileCts?.Cancel();
            StopFileBtn.IsEnabled = false;
        }


        private async void StartCounterBtn_Click(object sender, RoutedEventArgs e)
        {
            StartCounterBtn.IsEnabled = false;
            _counter = 0;
            CounterLabel.Content = "Счётчик: 0";

            Task t1 = Task.Run(() => IncrementLoop());
            Task t2 = Task.Run(() => IncrementLoop());

            await Task.WhenAll(t1, t2);

            CounterLabel.Content = $"Счётчик: {_counter}";
            StartCounterBtn.IsEnabled = true;
        }

        private void IncrementLoop()
        {
            for (int i = 0; i < 50000; i++)
            {
                lock (_lockObj)
                {
                    _counter++;
                }
            }
        }


        private async void StartSemaphoreBtn_Click(object sender, RoutedEventArgs e)
        {
            StartSemaphoreBtn.IsEnabled = false;
            SemaphoreLog.Text = "";

            var tasks = new List<Task>();
            for (int i = 1; i <= 10; i++)
                tasks.Add(ProcessItemAsync(i));

            await Task.WhenAll(tasks);

            AppendLog("Все задачи завершены");
            StartSemaphoreBtn.IsEnabled = true;
        }

        private async Task ProcessItemAsync(int item)
        {
            await _semaphore.WaitAsync();
            try
            {
                AppendLog($"→ Старт {item} (поток {Thread.CurrentThread.ManagedThreadId})");
                await Task.Delay(1000 + item * 100);
                AppendLog($"✓ Завершено {item}");
            }
            finally
            {
                _semaphore.Release();
            }
        }

        private void AppendLog(string text)
        {
            Dispatcher.Invoke(() =>
            {
                SemaphoreLog.AppendText($"{DateTime.Now:HH:mm:ss} — {text}\n");
                SemaphoreLog.ScrollToEnd();
            });
        }
    }
}

