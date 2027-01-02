using BlockChainP42.Models;

namespace BlockChainP42.Services
{
    public class SignatureDemo
    {
        private readonly SignatureService _signatureService = new SignatureService();
        private readonly DisplayService _display = new DisplayService();

        public void Run()
        {
            var wallet1 = new Wallet("Alisa");
            var wallet2 = new Wallet("Bob");

            Console.WriteLine("=== ГАМАНЦІ ===");
            ShowWallet(wallet1);
            ShowWallet(wallet2);

            var transaction = new Transaction
            {
                From = wallet1.Address,
                To = wallet2.Address,
                Amount = 100,
                Type = TransactionType.Transfer
            };
            _signatureService.Sign(transaction, wallet1);

            Console.WriteLine($"=== ТРАНЗАКЦІЯ, ПІДПИСАНА ГАМАНЦЕМ {wallet1.Name} ===");
            _display.ShowTransaction(transaction);
            Console.WriteLine($"  Signature: {transaction.Signature}");
            Console.WriteLine();

            Console.WriteLine("=== ПЕРЕВІРКА 1. Правильний підпис ===");
            Console.WriteLine($"Сума: {transaction.Amount}, публічний ключ: {wallet1.Name}");
            ShowResult(_signatureService.Verify(transaction, wallet1.PublicKey));

            decimal originalAmount = transaction.Amount;
            transaction.Amount = 1000;

            Console.WriteLine("=== ПЕРЕВІРКА 2. Підпис після зміни суми ===");
            Console.WriteLine($"Сума: {originalAmount} -> {transaction.Amount}, публічний ключ: {wallet1.Name}");
            ShowResult(_signatureService.Verify(transaction, wallet1.PublicKey));

            transaction.Amount = originalAmount;

            Console.WriteLine("=== ПЕРЕВІРКА 3. Публічний ключ іншого гаманця ===");
            Console.WriteLine($"Сума: {transaction.Amount}, публічний ключ: {wallet2.Name}");
            ShowResult(_signatureService.Verify(transaction, wallet2.PublicKey));
        }

        private void ShowWallet(Wallet wallet)
        {
            Console.WriteLine($"Гаманець: {wallet.Name}");
            Console.WriteLine($"  Address: {wallet.Address}");
            Console.WriteLine($"  PublicKey: {wallet.PublicKey}");
            Console.WriteLine();
        }

        private void ShowResult(bool isValid)
        {
            Console.ForegroundColor = isValid ? ConsoleColor.Green : ConsoleColor.Red;
            Console.WriteLine($"Результат: {(isValid ? "підпис ДІЙСНИЙ" : "підпис НЕДІЙСНИЙ")}");
            Console.ResetColor();
            Console.WriteLine();
        }
    }
}
