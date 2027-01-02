using System.Text.Json;
using BlockChainP42.Models;

namespace BlockChainP42.Services
{
    public class NetworkRulesDemo
    {
        private readonly Wallet _alice = new Wallet("Alice");
        private readonly Wallet _bob = new Wallet("Bob");
        private readonly Wallet _charlie = new Wallet("Charlie");
        private readonly SignatureService _signatureService = new SignatureService();
        private readonly NodeDisplay _display;
        private DateTime _now = DateTime.UtcNow;

        public NetworkRulesDemo()
        {
            _display = new NodeDisplay(GetName);
        }

        public void Run()
        {
            ShowMempoolRules();
            ShowChainRules();
            ShowMempoolAfterSynchronization();
        }

        private void ShowMempoolRules()
        {
            var ledger = new NodeLedger(() => _now);
            ledger.MineBlock(_alice.Address);

            ShowTitle("1. ПРАВИЛА MEMPOOL");
            var old = CreateTransaction(_alice, _bob, 1, 4, 4);
            Add(ledger, "Транзакція, створена 4 хвилини тому", old);
            Add(ledger, "Та сама транзакція вдруге", old);
            Add(ledger, "Створена 6 хвилин тому", CreateTransaction(_alice, _bob, 1, 1, 6));
            Add(ledger, "Сума 1000 при балансі 64", CreateTransaction(_alice, _bob, 1000, 1));

            var changed = CreateTransaction(_alice, _bob, 1, 1);
            changed.Amount = 2;
            Add(ledger, "Суму змінено після підпису", changed);

            for (int i = 1; i < NodeLedger.MaxMempoolTransactions; i++)
                ledger.AddTransaction(CreateTransaction(_alice, _bob, 1, i % 4, 1 - i * 0.01));
            _display.ShowMempool(ledger.BlockChain);
            Add(ledger, "21-ша транзакція", CreateTransaction(_alice, _bob, 1, 1));

            ShowTitle("2. МАЙНІНГ ЧЕРЕЗ 2 ХВИЛИНИ");
            _now = _now.AddMinutes(2);
            ledger.BlockChain.Mempool.First(transaction => transaction.Fee == 3).Amount = 50;
            Console.WriteLine("Одній транзакції з Fee 3 підмінили Amount, найстаріша стала простроченою");
            _display.ShowMiningReport(ledger.MineBlock(_bob.Address));

            ShowTitle("★ СТАТИСТИКА НОДИ");
            _display.ShowStatistics(ledger.GetStatistics(2));
        }

        private void ShowChainRules()
        {
            ShowTitle("3. ПЕРЕВІРКА ОТРИМАНОГО CHAIN");
            var ledger = new NodeLedger(() => _now);
            ledger.MineBlock(_alice.Address);

            var other = CreateCopy(ledger);
            other.AddTransaction(CreateTransaction(_alice, _bob, 5, 1));
            other.MineBlock(_bob.Address);
            other.MineBlock(_bob.Address);
            var valid = other.BlockChain.Chain;

            var foreign = new NodeLedger(() => _now);
            for (int i = 0; i < 3; i++)
                foreign.MineBlock(_charlie.Address);

            Receive(ledger, "Chain такої самої довжини", ledger.BlockChain.Chain);

            Receive(ledger, "Інший Genesis Block", Change(valid, chain =>
            {
                chain.Chain[0].Data = "fake";
                chain.RepairChain();
            }));

            Receive(ledger, "Блок 2 з чужого ланцюга", Change(valid, chain =>
                chain.Chain[2] = foreign.BlockChain.Chain[2]));

            Receive(ledger, "Змінено Data блоку 2", Change(valid, chain =>
                chain.Chain[2].Data = "fake"));

            Receive(ledger, "Змінено Amount у блоці 2", Change(valid, chain =>
                chain.Chain[2].Transactions[1].Amount = 50));

            Receive(ledger, "Hash перераховано без майнінгу", Change(valid, chain =>
            {
                chain.Chain[2].Data = "fake";
                chain.RecalculateHash(2);
            }));

            Receive(ledger, "Транзакцію повторено в блоці 3", Change(valid, chain =>
            {
                chain.Chain[3].Transactions.Add(chain.Chain[2].Transactions[1]);
                chain.RemineBlock(3);
            }));

            Receive(ledger, "Валідний і довший Chain", valid);
        }

        private void ShowMempoolAfterSynchronization()
        {
            ShowTitle("4. MEMPOOL ПІСЛЯ СИНХРОНІЗАЦІЇ");
            var ledger = new NodeLedger(() => _now);
            ledger.MineBlock(_alice.Address);
            ledger.MineBlock(_bob.Address);
            var other = CreateCopy(ledger);

            var confirmed = CreateTransaction(_alice, _bob, 10, 0);
            var changed = CreateTransaction(_bob, _alice, 3, 0);
            ledger.AddTransaction(confirmed);
            ledger.AddTransaction(CreateTransaction(_alice, _charlie, 45, 0));
            ledger.AddTransaction(CreateTransaction(_bob, _charlie, 5, 1));
            ledger.AddTransaction(changed);
            changed.Amount = 30;

            other.AddTransaction(confirmed);
            other.AddTransaction(CreateTransaction(_alice, _charlie, 40, 0));
            other.MineBlock(_charlie.Address);

            Console.WriteLine("До синхронізації:");
            _display.ShowMempool(ledger.BlockChain);
            Receive(ledger, "Інша нода підтвердила першу транзакцію і витратила ще 40 монет Alice", other.BlockChain.Chain);
            _display.ShowMempool(ledger.BlockChain);
        }

        private void Add(NodeLedger ledger, string title, Transaction transaction)
        {
            Console.WriteLine(title);
            _display.ShowResult(ledger.AddTransaction(transaction));
        }

        private void Receive(NodeLedger ledger, string title, List<Block> chain)
        {
            Console.WriteLine(title);
            _display.ShowResult(ledger.ReplaceChain(Copy(chain), out var removed));
            _display.ShowRejected("Видалено з Mempool:", removed);
        }

        private Transaction CreateTransaction(Wallet from, Wallet to, decimal amount, decimal fee, double minutesAgo = 0)
        {
            var transaction = new Transaction
            {
                From = from.Address,
                To = to.Address,
                Amount = amount,
                Fee = fee,
                Type = TransactionType.Transfer,
                CreatedAt = _now.AddMinutes(-minutesAgo)
            };
            _signatureService.Sign(transaction, from);
            return transaction;
        }

        private NodeLedger CreateCopy(NodeLedger ledger)
        {
            var copy = new NodeLedger(() => _now);
            copy.ReplaceChain(Copy(ledger.BlockChain.Chain), out _);
            return copy;
        }

        private List<Block> Change(List<Block> chain, Action<BlockChainService> change)
        {
            var blockChain = new BlockChainService { Chain = Copy(chain) };
            change(blockChain);
            return blockChain.Chain;
        }

        private List<Block> Copy(List<Block> chain)
        {
            return JsonSerializer.Deserialize<List<Block>>(JsonSerializer.Serialize(chain))!;
        }

        private string GetName(string address)
        {
            return new[] { _alice, _bob, _charlie }.FirstOrDefault(wallet => wallet.Address == address)?.Name ?? address;
        }

        private void ShowTitle(string title)
        {
            Console.WriteLine();
            Console.WriteLine($"=== {title} ===");
        }
    }
}
