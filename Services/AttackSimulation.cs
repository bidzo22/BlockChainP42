namespace BlockChainP42.Services
{
    public class AttackSimulation
    {
        private const int TargetIndex = 2;

        private readonly DisplayService _display = new DisplayService();

        public void Run()
        {
            var blockChain = new BlockChainService();
            blockChain.AddBlock("Alisa Send Bob 10$", "Alisa");
            blockChain.AddBlock("Alisa Send Alex 20$", "Alisa");
            blockChain.AddBlock("Alex Send Oleg 30$", "Alex");
            blockChain.AddBlock("Oleg Send Bob 5$", "Oleg");

            var target = blockChain.Chain[TargetIndex];

            ShowTitle("КРОК 1. Ланцюг до атаки");
            _display.ShowChain(blockChain.Chain);
            ShowCheck(blockChain);

            ShowTitle($"КРОК 2. Атака: змінюємо Data у блоці {TargetIndex}");
            Console.WriteLine($"Було:  {target.Data}");
            target.Data = "Alisa Send Hacker 2000$";
            Console.WriteLine($"Стало: {target.Data}");
            ShowCheck(blockChain);

            ShowTitle($"КРОК 3. Зловмисник перераховує Hash блоку {TargetIndex}");
            Console.WriteLine($"Старий Hash: {target.Hash}");
            blockChain.RecalculateHash(TargetIndex);
            Console.WriteLine($"Новий Hash:  {target.Hash}");
            ShowCheck(blockChain);

            ShowTitle($"КРОК 4. Зловмисник ще й перемайнює блок {TargetIndex}");
            blockChain.RemineBlock(TargetIndex);
            Console.WriteLine($"Новий Hash:            {target.Hash}");
            Console.WriteLine($"PrevHash у блоці {TargetIndex + 1}:    {blockChain.Chain[TargetIndex + 1].PrevHash}");
            ShowCheck(blockChain);

            ShowTitle("ВИСНОВОК");
            Console.WriteLine("Підробити один блок непомітно не можна: наступний блок");
            Console.WriteLine("зберігає старий хеш у PrevHash, і ланцюг розривається.");
        }

        private void ShowCheck(BlockChainService blockChain)
        {
            Console.WriteLine();
            _display.ShowStatus(blockChain);

            if (blockChain.IsValid())
                return;

            int index = blockChain.FindFirstInvalidIndex();
            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine($"Ланцюг порушився на блоці {index}. Причина: {blockChain.GetBlockError(index)}.");
            Console.ResetColor();
        }

        private void ShowTitle(string title)
        {
            Console.WriteLine();
            Console.WriteLine($"=== {title} ===");
        }
    }
}
