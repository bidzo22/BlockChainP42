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