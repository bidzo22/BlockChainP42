using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using BlockChainP42.Models;

namespace BlockChainP42.Services
{
    public class Node
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);

        private readonly object _lock = new object();
        private readonly BlockChainService _blockChain = new BlockChainService();
        private readonly StateService _stateService = new StateService();
        private readonly HashSet<string> _knownTransactions = new HashSet<string>();
        private readonly CancellationTokenSource _cancellation = new CancellationTokenSource();
        private readonly TcpListener _listener;
        private readonly List<int> _peers;

        public int Port { get; }
        public string StatePath { get; }
        public event Action<string>? Log;

        public Node(int port, List<int> peers)
        {
            Port = port;
            _peers = peers;
            _listener = new TcpListener(IPAddress.Loopback, port);
            StatePath = Path.Combine(AppContext.BaseDirectory, $"node_{port}.json");
        }

        public void Start()
        {
            _listener.Start();
            _ = ListenAsync();
        }

        public void Stop()
        {
            _cancellation.Cancel();
            _listener.Stop();
        }

        public void Read(Action<BlockChainService> action)
        {
            lock (_lock)
                action(_blockChain);
        }

        public OperationResult CreateTransaction(Transaction transaction)
        {
            lock (_lock)
            {
                string? error = GetTransactionError(transaction);
                if (error != null)
                    return new OperationResult(false, error);

                decimal available = _blockChain.GetAvailableBalance(transaction.From);
                if (available < transaction.Amount + transaction.Fee)
                    return new OperationResult(false, $"{transaction.From} має доступно лише {available}");

                _knownTransactions.Add(transaction.Id);
                _blockChain.AddTransaction(transaction);
            }

            BroadcastAsync(transaction, Port).GetAwaiter().GetResult();
            return new OperationResult(true, $"транзакцію {transaction.Id} створено");
        }

        public Block MineBlock(string miner)
        {
            lock (_lock)
            {
                var balances = _blockChain.GetBalances();
                var selected = new List<Transaction>();
                var postponed = new List<Transaction>();

                foreach (var transaction in _blockChain.Mempool)
                {
                    decimal spent = transaction.Amount + transaction.Fee;
                    if (balances.GetValueOrDefault(transaction.From) < spent)
                    {
                        postponed.Add(transaction);
                        continue;
                    }

                    balances[transaction.From] -= spent;
                    balances[transaction.To] = balances.GetValueOrDefault(transaction.To) + transaction.Amount;
                    selected.Add(transaction);
                }

                _blockChain.Mempool = selected;
                var block = _blockChain.CreateBlockFromTransactions(miner);
                _blockChain.Mempool = postponed;

                return block;
            }
        }

        public OperationResult Save()
        {
            lock (_lock)
                return _stateService.Save(_blockChain, StatePath);
        }

        public OperationResult Load()
        {
            lock (_lock)
            {
                var result = _stateService.Load(_blockChain, StatePath);

                if (result.Success)
                {
                    _knownTransactions.Clear();
                    _knownTransactions.UnionWith(_blockChain.Mempool.Select(transaction => transaction.Id));
                    _knownTransactions.UnionWith(_blockChain.Chain.SelectMany(block => block.Transactions).Select(transaction => transaction.Id));
                }

                return result;
            }
        }

        private async Task ListenAsync()
        {
            while (!_cancellation.IsCancellationRequested)
            {
                try
                {
                    var client = await _listener.AcceptTcpClientAsync(_cancellation.Token);
                    _ = HandleClientAsync(client);
                }
                catch (Exception exception) when (exception is OperationCanceledException or ObjectDisposedException)
                {
                    return;
                }
                catch (SocketException exception)
                {
                    Log?.Invoke($"помилка з'єднання: {exception.Message}");
                }
            }
        }

        private async Task HandleClientAsync(TcpClient client)
        {
            try
            {
                using (client)
                using (var timeout = new CancellationTokenSource(Timeout))
                using (var reader = new StreamReader(client.GetStream()))
                {
                    string? json = await reader.ReadLineAsync(timeout.Token);
                    var message = json == null ? null : JsonSerializer.Deserialize<NetworkMessage>(json);

                    if (message?.Transaction != null)
                        await ReceiveTransactionAsync(message);
                }
            }
            catch (Exception exception) when (exception is IOException or JsonException or OperationCanceledException)
            {
                Log?.Invoke($"некоректне повідомлення: {exception.Message}");
            }
        }

        private async Task ReceiveTransactionAsync(NetworkMessage message)
        {
            var transaction = message.Transaction;

            lock (_lock)
            {
                string? error = GetTransactionError(transaction);
                if (error != null)
                {
                    Log?.Invoke($"транзакцію від ноди {message.SenderPort} відхилено: {error}");
                    return;
                }

                if (!_knownTransactions.Add(transaction.Id))
                {
                    Log?.Invoke($"дублікат {transaction.Id} від ноди {message.SenderPort} проігноровано");
                    return;
                }

                _blockChain.AddTransaction(transaction);
            }

            Log?.Invoke($"отримано транзакцію {transaction.Id} від ноди {message.SenderPort}, додано в Mempool");
            await BroadcastAsync(transaction, message.SenderPort);
        }

        private Task BroadcastAsync(Transaction transaction, int exceptPort)
        {
            return Task.WhenAll(_peers
                .Where(peer => peer != exceptPort)
                .Select(peer => SendAsync(transaction, peer)));
        }

        private async Task SendAsync(Transaction transaction, int peer)
        {
            try
            {
                using var timeout = new CancellationTokenSource(Timeout);
                using var client = new TcpClient();
                await client.ConnectAsync(IPAddress.Loopback, peer, timeout.Token);

                var message = new NetworkMessage { SenderPort = Port, Transaction = transaction };
                using var writer = new StreamWriter(client.GetStream());
                await writer.WriteLineAsync(JsonSerializer.Serialize(message));
                await writer.FlushAsync(timeout.Token);

                Log?.Invoke($"транзакцію {transaction.Id} надіслано ноді {peer}");
            }
            catch (Exception exception) when (exception is SocketException or IOException or OperationCanceledException)
            {
                Log?.Invoke($"нода {peer} недоступна");
            }
        }

        private string? GetTransactionError(Transaction transaction)
        {
            if (string.IsNullOrWhiteSpace(transaction.Id) || string.IsNullOrWhiteSpace(transaction.From) || string.IsNullOrWhiteSpace(transaction.To))
                return "не заповнено Id, From або To";

            if (transaction.From == BlockChainService.SystemName || transaction.Type == TransactionType.Coinbase)
                return "coinbase-транзакцію може створити лише майнер";

            if (transaction.Amount <= 0 || transaction.Fee < 0)
                return "неправильна сума або комісія";

            return null;
        }
    }
}