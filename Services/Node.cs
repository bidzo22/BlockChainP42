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
        private readonly NodeLedger _ledger = new NodeLedger();
        private readonly StateService _stateService = new StateService();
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
                action(_ledger.BlockChain);
        }

        public NodeStatistics GetStatistics()
        {
            lock (_lock)
                return _ledger.GetStatistics(_peers.Count);
        }

        public OperationResult CreateTransaction(Transaction transaction)
        {
            OperationResult result;
            lock (_lock)
                result = _ledger.AddTransaction(transaction);

            if (result.Success)
                BroadcastAsync(CreateMessage(transaction), Port).GetAwaiter().GetResult();

            return result;
        }

        public MiningReport MineBlock(string minerAddress)
        {
            MiningReport report;
            lock (_lock)
                report = _ledger.MineBlock(minerAddress);

            BroadcastAsync(CreateChainMessage(), Port).GetAwaiter().GetResult();
            return report;
        }

        public void Synchronize()
        {
            var message = new NetworkMessage { Type = NetworkMessageType.GetChain, SenderPort = Port };
            BroadcastAsync(message, Port).GetAwaiter().GetResult();
        }

        public OperationResult Save()
        {
            lock (_lock)
                return _stateService.Save(_ledger.BlockChain, StatePath);
        }

        public OperationResult Load(out List<TransactionRejection> removed)
        {
            removed = new List<TransactionRejection>();

            lock (_lock)
            {
                var result = _stateService.Load(_ledger.BlockChain, StatePath);
                if (!result.Success)
                    return result;

                removed = _ledger.RevalidateMempool();
            }

            BroadcastAsync(CreateChainMessage(), Port).GetAwaiter().GetResult();
            Synchronize();
            return new OperationResult(true, "стан відновлено");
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
                NetworkMessage? message;
                using (client)
                using (var timeout = new CancellationTokenSource(Timeout))
                using (var reader = new StreamReader(client.GetStream()))
                {
                    string? json = await reader.ReadLineAsync(timeout.Token);
                    message = json == null ? null : JsonSerializer.Deserialize<NetworkMessage>(json);
                }

                if (message?.Type == NetworkMessageType.Transaction && message.Transaction != null)
                    await ReceiveTransactionAsync(message.Transaction, message.SenderPort);
                else if (message?.Type == NetworkMessageType.Chain && message.Chain != null)
                    await ReceiveChainAsync(message.Chain, message.SenderPort);
                else if (message?.Type == NetworkMessageType.GetChain)
                    await SendAsync(CreateChainMessage(), message.SenderPort);
            }
            catch (Exception exception)
            {
                Log?.Invoke($"некоректне повідомлення: {exception.Message}");
            }
        }

        private async Task ReceiveTransactionAsync(Transaction transaction, int senderPort)
        {
            OperationResult result;
            lock (_lock)
                result = _ledger.AddTransaction(transaction);

            if (!result.Success)
            {
                Log?.Invoke($"транзакцію {transaction.Id} від ноди {senderPort} відхилено: {result.Message}");
                return;
            }

            Log?.Invoke($"отримано транзакцію {transaction.Id} від ноди {senderPort}, додано в Mempool");
            await BroadcastAsync(CreateMessage(transaction), senderPort);
        }

        private async Task ReceiveChainAsync(List<Block> chain, int senderPort)
        {
            OperationResult result;
            List<TransactionRejection> removed;
            int mempoolCount;
            lock (_lock)
            {
                result = _ledger.ReplaceChain(chain, out removed);
                mempoolCount = _ledger.BlockChain.Mempool.Count;
            }

            if (!result.Success)
            {
                Log?.Invoke($"Chain від ноди {senderPort} відхилено: {result.Message}");
                return;
            }

            Log?.Invoke($"Chain від ноди {senderPort} прийнято: {result.Message}");
            foreach (var item in removed)
                Log?.Invoke($"з Mempool видалено {item.TransactionId}: {item.Reason}");
            Log?.Invoke($"у Mempool залишилося: {mempoolCount}");

            await BroadcastAsync(CreateChainMessage(), senderPort);
        }

        private NetworkMessage CreateMessage(Transaction transaction)
        {
            return new NetworkMessage { Type = NetworkMessageType.Transaction, SenderPort = Port, Transaction = transaction };
        }

        private NetworkMessage CreateChainMessage()
        {
            lock (_lock)
                return new NetworkMessage { Type = NetworkMessageType.Chain, SenderPort = Port, Chain = _ledger.BlockChain.Chain.ToList() };
        }

        private Task BroadcastAsync(NetworkMessage message, int exceptPort)
        {
            return Task.WhenAll(_peers
                .Where(peer => peer != exceptPort)
                .Select(peer => SendAsync(message, peer)));
        }

        private async Task SendAsync(NetworkMessage message, int peer)
        {
            try
            {
                using var timeout = new CancellationTokenSource(Timeout);
                using var client = new TcpClient();
                await client.ConnectAsync(IPAddress.Loopback, peer, timeout.Token);

                using var writer = new StreamWriter(client.GetStream());
                await writer.WriteLineAsync(JsonSerializer.Serialize(message).AsMemory(), timeout.Token);
                await writer.FlushAsync(timeout.Token);

                Log?.Invoke($"{message.Type} надіслано ноді {peer}");
            }
            catch (Exception exception) when (exception is SocketException or IOException or OperationCanceledException)
            {
                Log?.Invoke($"нода {peer} недоступна");
            }
        }
    }
}
