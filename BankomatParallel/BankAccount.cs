using System;
using System.Threading;

namespace BankomatParallel
{
    /// <summary>
    /// Класс банковского счёта - демонстрация синхронизации
    /// </summary>
    public class BankAccount
    {
        private decimal _balance;
        private readonly object _lockObj = new object();  // Объект для lock

        public BankAccount(decimal initialBalance = 0)
        {
            _balance = initialBalance;
        }

        // Безопасное получение баланса
        public decimal GetBalance()
        {
            lock (_lockObj)
            {
                return _balance;
            }
        }

        // ========== БЕЗОПАСНЫЕ МЕТОДЫ (с lock) ==========

        public void SafeDeposit(decimal amount)
        {
            if (amount <= 0) return;

            lock (_lockObj)
            {
                // НЕТ Thread.Sleep - никаких зависаний!
                _balance += amount;
            }
        }

        public bool SafeWithdraw(decimal amount)
        {
            if (amount <= 0) return false;

            lock (_lockObj)
            {
                if (_balance >= amount)
                {
                    _balance -= amount;
                    return true;
                }
                return false;
            }
        }

        // ========== НЕБЕЗОПАСНЫЕ МЕТОДЫ (без lock) ==========

        public void UnsafeDeposit(decimal amount)
        {
            if (amount <= 0) return;
            // ⚠️ НЕТ lock - здесь будет гонка данных!
            _balance += amount;
        }

        public bool UnsafeWithdraw(decimal amount)
        {
            if (amount <= 0) return false;
            // ⚠️ НЕТ lock - гонка данных!
            if (_balance >= amount)
            {
                _balance -= amount;
                return true;
            }
            return false;
        }
    }
}