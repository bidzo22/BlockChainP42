using System.Globalization;
using System.Text;
using BlockChainP42.Models;
using BlockChainP42.Services;

Console.OutputEncoding = Encoding.UTF8;
if (OperatingSystem.IsWindows())
    Console.InputEncoding = Encoding.Unicode;

var blockChain = new BlockChainService();
var display = new DisplayService();

blockChain.AddBlock("Alisa Send Bob 10$", "Alisa");
blockChain.AddBlock("Alisa Send Alex 20$", "Alisa");
blockChain.AddBlock("Alex Send Oleg 30$", "Alex");
blockChain.AddBlock("Oleg Send Bob 5$", "Oleg");

var repairTotal = new MiningResult();

display.ShowChain(blockChain.Chain);
display.ShowStatus(blockChain);

while (true)
{
    Console.WriteLine();
    Console.WriteLine("1 - Показати ланцюг");
    Console.WriteLine("2 - Змінити дані блоку");
    Console.WriteLine("3 - Перемайнити один блок");
    Console.WriteLine("4 - Відновити весь ланцюг (RepairChain)");
    Console.WriteLine("5 - Симуляція атаки");
    Console.WriteLine("6 - Створити транзакцію");
    Console.WriteLine($"7 - Створити блок із транзакцій (очікують: {blockChain.Mempool.Count})");
    Console.WriteLine("8 - Показати транзакції за типом");
    Console.WriteLine("9 - Перевірка підписів");
    Console.WriteLine("10 - Аудит економіки поточного ланцюга");
    Console.WriteLine("11 - Демонстрація аудиту з підробками");
    Console.WriteLine("12 - Показати Mempool");
    Console.WriteLine("13 - Скасувати транзакцію");
    Console.WriteLine("14 - Демонстрація скасування");
    Console.WriteLine("15 - Перевірити нагороди поточного ланцюга");
    Console.WriteLine("16 - Демонстрація Halving");
    Console.WriteLine("17 - Демонстрація Merkle Proof");
    Console.WriteLine("18 - Запустити ноду");
    Console.WriteLine("19 - Демонстрація правил Mempool і синхронізації");
    Console.WriteLine("0 - Вихід");
    Console.Write("Вибір: ");

    string? choice = Console.ReadLine();
    Console.WriteLine();

    switch (choice?.Trim())
    {
        case "1":
            display.ShowChain(blockChain.Chain);
            display.ShowStatus(blockChain);
            break;

        case "2":
            int changeIndex = ReadIndex();
            Console.WriteLine($"Поточні дані: {blockChain.Chain[changeIndex].Data}");
            Console.Write("Нові дані: ");
            blockChain.ChangeData(changeIndex, Console.ReadLine() ?? "");
            display.ShowStatus(blockChain);
            break;

        case "3":
            if (blockChain.IsValid())
            {
                Console.WriteLine("Ланцюг уже VALID, майнити нічого.");
                break;
            }
            int mineIndex = ReadIndex();
            var result = blockChain.RemineBlock(mineIndex);
            repairTotal.Add(result);
            display.ShowMiningResult($"Блок {mineIndex} перемайнено", result);
            FinishRepair();
            break;

        case "4":
            if (blockChain.IsValid())
            {
                Console.WriteLine("Ланцюг уже VALID, відновлювати нічого.");
                break;
            }
            repairTotal.Add(blockChain.RepairChain());
            FinishRepair();
            break;

        case "5":
            new AttackSimulation().Run();
            break;

        case "6":
            var transaction = ReadTransaction();
            blockChain.AddTransaction(transaction);
            Console.WriteLine("Транзакцію додано:");
            Console.WriteLine($"  Id: {transaction.Id}");
            display.ShowTransaction(transaction);
            display.ShowWalletBalance(blockChain, transaction.From);
            break;

        case "7":
            if (!blockChain.IsValid())
            {
                Console.WriteLine("Ланцюг INVALID, спочатку відновіть його (пункт 4).");
                break;
            }
            var newBlock = blockChain.CreateBlockFromTransactions(ReadText("Ім'я майнера: "));
            Console.WriteLine($"Створено блок {newBlock.Index}, транзакцій: {newBlock.Transactions.Count}");
            display.ShowStatus(blockChain);
            break;

        case "8":
            display.ShowTransactionsByType(blockChain);
            break;

        case "9":
            new SignatureDemo().Run();
            break;

        case "10":
            display.ShowBalances(blockChain);
            display.ShowEconomyAudit(blockChain);
            break;

        case "11":
            new EconomyDemo().Run();
            break;

        case "12":
            display.ShowMempool(blockChain);
            break;

        case "13":
            display.ShowMempool(blockChain);
            if (blockChain.Mempool.Count == 0)
                break;
            string transactionId = ReadText("Id транзакції: ");
            string sender = ReadText("Ваша адреса: ");
            display.ShowOperationResult(blockChain.CancelTransaction(transactionId, sender));
            display.ShowWalletBalance(blockChain, sender);
            break;

        case "14":
            new CancelDemo().Run();
            break;

        case "15":
            display.ShowMiningRewards(blockChain);
            break;

        case "16":
            new HalvingDemo().Run();
            break;

        case "17":
            new MerkleDemo().Run();
            break;

        case "18":
            new NodeApp().Run();
            break;

        case "19":
            new NetworkRulesDemo().Run();
            break;

        case "0":
        case null:
            return;

        default:
            Console.WriteLine("Немає такого пункту.");
            break;
    }
}

void FinishRepair()
{
    display.ShowStatus(blockChain);

    if (blockChain.IsValid())
    {
        display.ShowMiningResult("Ланцюг відновлено, усього", repairTotal);
        repairTotal = new MiningResult();
    }
    else
    {
        Console.WriteLine($"Цього недостатньо: перемайніть ще блок {blockChain.FindFirstInvalidIndex()}.");
    }
}

Transaction ReadTransaction()
{
    return new Transaction
    {
        From = ReadText("From: "),
        To = ReadText("To: "),
        Amount = ReadAmount(),
        Fee = ReadFee(),
        Type = ReadType()
    };
}

string ReadText(string title)
{
    while (true)
    {
        Console.Write(title);
        string? input = Console.ReadLine();
        if (input == null)
            Environment.Exit(0);
        if (!string.IsNullOrWhiteSpace(input))
            return input.Trim();
        Console.WriteLine("Поле не може бути порожнім.");
    }
}

decimal ReadAmount()
{
    while (true)
    {
        string input = ReadText("Amount: ").Replace(',', '.');
        if (decimal.TryParse(input, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal amount) && amount > 0)
            return amount;
        Console.WriteLine("Введіть число, більше за 0.");
    }
}

decimal ReadFee()
{
    while (true)
    {
        string input = ReadText("Fee: ").Replace(',', '.');
        if (decimal.TryParse(input, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal fee) && fee >= 0)
            return fee;
        Console.WriteLine("Введіть 0 або більше.");
    }
}

TransactionType ReadType()
{
    while (true)
    {
        Console.WriteLine("Тип: 1 - Transfer, 2 - Purchase, 3 - Gift");
        string input = ReadText("Type: ");
        if (int.TryParse(input, out int number) && number >= 1 && number <= 3)
            return (TransactionType)number;
        Console.WriteLine("Немає такого типу.");
    }
}

int ReadIndex()
{
    int max = blockChain.Chain.Count - 1;
    while (true)
    {
        Console.Write($"Номер блоку (0-{max}): ");
        string? input = Console.ReadLine();
        if (input == null)
            Environment.Exit(0);
        if (int.TryParse(input, out int index) && index >= 0 && index <= max)
            return index;
        Console.WriteLine("Невірний номер.");
    }
}
