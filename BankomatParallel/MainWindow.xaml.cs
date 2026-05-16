using System;
using System.Threading;
using System.Windows;

namespace BankomatParallel
{
    public partial class MainWindow : Window
    {
        private BankAccount _account;
        private int _completedThreads = 0;  // Счётчик завершённых потоков

        public MainWindow()
        {
            InitializeComponent();
            _account = new BankAccount(1000);
            UpdateBalanceDisplay();
        }

        // Обновление баланса на экране
        private void UpdateBalanceDisplay()
        {
            // Вызываем в UI-потоке
            Dispatcher.Invoke(() =>
            {
                BalanceText.Text = _account.GetBalance().ToString("F2") + " руб.";
            });
        }

        // Логирование в текстовое поле
        private void LogMessage(string message)
        {
            Dispatcher.Invoke(() =>
            {
                LogTextBox.AppendText($"{DateTime.Now:HH:mm:ss.fff} - {message}{Environment.NewLine}");
                LogTextBox.ScrollToEnd();
            });
        }

        // Кнопка пополнения
        private void DepositBtn_Click(object sender, RoutedEventArgs e)
        {
            _account.SafeDeposit(100);
            UpdateBalanceDisplay();
            LogMessage("✅ Пополнение на 100 руб.");
        }

        // Кнопка снятия
        private void WithdrawBtn_Click(object sender, RoutedEventArgs e)
        {
            bool success = _account.SafeWithdraw(100);
            UpdateBalanceDisplay();
            LogMessage(success ? "✅ Снятие 100 руб." : "❌ Недостаточно средств");
        }

        // Кнопка запуска потоков (самое важное)
        private void StartThreadsBtn_Click(object sender, RoutedEventArgs e)
        {
            // Спрашиваем режим
            MessageBoxResult result = MessageBox.Show(
                "Выберите режим:\n\n" +
                "ДА - НЕБЕЗОПАСНЫЙ (будет гонка данных, но не зависнет)\n" +
                "НЕТ - БЕЗОПАСНЫЙ (всё корректно)",
                "Режим работы",
                MessageBoxButton.YesNo);

            bool useSafeMode = (result == MessageBoxResult.No);

            LogMessage("=========================================");
            LogMessage(useSafeMode ? "🔒 БЕЗОПАСНЫЙ РЕЖИМ" : "⚠️ НЕБЕЗОПАСНЫЙ РЕЖИМ");
            LogMessage($"Начальный баланс: {_account.GetBalance()} руб.");

            _completedThreads = 0;

            // Запускаем 10 потоков
            for (int i = 0; i < 10; i++)
            {
                int threadNum = i;  // Важно! Локальная копия

                // Создаём и запускаем поток
                Thread thread = new Thread(() => WorkerThread(threadNum, useSafeMode));
                thread.Name = $"Thread-{threadNum}";
                thread.Start();
            }

            LogMessage("✅ 10 потоков запущено, ждём завершения...");
        }

        // Метод, который выполняется в каждом потоке
        private void WorkerThread(int threadId, bool useSafeMode)
        {
            LogMessage($"▶️ Поток {threadId} начал работу");

            Random rnd = new Random(threadId * 100 + DateTime.Now.Millisecond);

            // Каждый поток делает 5 операций
            for (int op = 0; op < 5; op++)
            {
                bool isDeposit = rnd.Next(2) == 0;  // Случайно: пополнение или снятие
                decimal amount = rnd.Next(50, 151); // Сумма от 50 до 150

                if (useSafeMode)
                {
                    // Безопасный режим
                    if (isDeposit)
                    {
                        _account.SafeDeposit(amount);
                        LogMessage($"💰 Поток {threadId}: +{amount} руб.");
                    }
                    else
                    {
                        bool ok = _account.SafeWithdraw(amount);
                        LogMessage(ok ? $"💸 Поток {threadId}: -{amount} руб." : $"⛔ Поток {threadId}: -{amount} (НЕТ ДЕНЕГ)");
                    }
                }
                else
                {
                    // НЕБЕЗОПАСНЫЙ режим - БЕЗ lock, НО И БЕЗ Thread.Sleep
                    if (isDeposit)
                    {
                        _account.UnsafeDeposit(amount);
                        LogMessage($"⚠️ Поток {threadId}: +{amount} (UNSAFE)");
                    }
                    else
                    {
                        bool ok = _account.UnsafeWithdraw(amount);
                        LogMessage(ok ? $"⚠️ Поток {threadId}: -{amount} (UNSAFE)" : $"⚠️ Поток {threadId}: -{amount} (НЕТ ДЕНЕГ, UNSAFE)");
                    }
                }

                // НЕТ Thread.Sleep - всё летает быстро и не зависает
            }

            LogMessage($"✅ Поток {threadId} завершил работу");

            // Увеличиваем счётчик завершённых потоков
            int completed = Interlocked.Increment(ref _completedThreads);

            // Если все 10 потоков завершились - показываем итог
            if (completed == 10)
            {
                Dispatcher.Invoke(() =>
                {
                    LogMessage("=========================================");
                    LogMessage($"🏁 ВСЕ ПОТОКИ ЗАВЕРШЕНЫ");
                    LogMessage($"📊 ИТОГОВЫЙ БАЛАНС: {_account.GetBalance()} руб.");
                    UpdateBalanceDisplay();

                    if (!useSafeMode)
                    {
                        LogMessage("⚠️ ВНИМАНИЕ: В небезопасном режиме баланс НЕВЕРНЫЙ!");
                        LogMessage("💡 Это из-за гонки данных - несколько потоков меняли баланс одновременно");
                    }
                });
            }
        }
    }
}