using BlockChainP42.Models;

namespace BlockChainP42.Services
{
    public class NodeDisplay
    {
        private readonly DisplayService _display = new DisplayService();
        private readonly Func<string, string> _getName;

        public NodeDisplay(Func<string, string> getName)
        {
            _getName = getName;
        }

        public void ShowTransaction(Transaction transaction)
        {
            Console.WriteLine($"  {transaction.Id} | {_getName(transaction.From)} -> {_getName(transaction.To)} | Amount: {transaction.Amount} | Fee: {transaction.Fee} | {transaction.Type} | {transaction.CreatedAt?.ToLocalTime():HH:mm:ss}");
        }

        public void ShowMempool(BlockChainService blockChain)
        {
            Console.WriteLine($"Mempool ({blockChain.Mempool.Count}/{NodeLedger.MaxMempoolTransactions}):");
            foreach (var transaction in blockChain.Mempool)
                ShowTransaction(transaction);
        }

        public void ShowChain(BlockChainService blockChain)
        {
            _display.ShowChain(blockChain.Chain);
            _display.ShowStatus(blockChain);
            ShowBalances(blockChain);
            _display.ShowEconomyAudit(blockChain);
        }

        public void ShowBalances(BlockChainService blockChain)
        {
            Console.WriteLine("Баланси:");
            foreach (var wallet in blockChain.GetBalances())
                Console.WriteLine($"  {_getName(wallet.Key)}: {wallet.Value}");
        }

        public void ShowResult(OperationResult result)
        {
            _display.ShowOperationResult(result);
        }

        public void ShowRejected(string title, List<TransactionRejection> rejected)
        {
            if (rejected.Count == 0)
                return;

            Console.WriteLine(title);
            foreach (var item in rejected)
                Console.WriteLine($"  {item.TransactionId}: {item.Reason}");
        }

        public void ShowMiningReport(MiningReport report)
        {
            Console.WriteLine($"Створено блок {report.Block.Index}, Hash {report.Block.Hash}");
            foreach (var transaction in report.Accepted)
                ShowTransaction(transaction);
            ShowRejected("Відхилені:", report.Rejected);
            Console.WriteLine($"Accepted: {report.Accepted.Count}");
            Console.WriteLine($"Rejected: {report.Rejected.Count}");
            Console.WriteLine($"Total Fees: {report.TotalFees}");
            Console.WriteLine($"Mining Reward: {report.MiningReward}");
            Console.WriteLine($"Miner Received: {report.MinerReceived}");
            Console.WriteLine($"Mempool: {report.MempoolCount}");
        }

        public void ShowStatistics(NodeStatistics statistics)
        {
            Console.WriteLine($"Blocks: {statistics.Blocks}");
            Console.WriteLine($"Transactions in Blockchain: {statistics.Transactions}");
            Console.WriteLine($"Mempool Count: {statistics.MempoolCount}");
            Console.WriteLine($"Pending Fees: {statistics.PendingFees}");
            Console.WriteLine($"Average Mining Time: {(statistics.AverageMiningTime == null ? "ще не майнили" : $"{statistics.AverageMiningTime.Value.TotalMilliseconds:F0} мс")}");
            Console.WriteLine($"Current Mining Reward: {statistics.CurrentMiningReward}");
            Console.WriteLine($"Next Halving Block: {statistics.NextHalvingBlock?.ToString() ?? "більше не буде"}");
            Console.WriteLine($"Peers Count: {statistics.PeersCount}");
        }
    }
}
