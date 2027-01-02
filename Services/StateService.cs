using System.Text.Json;
using BlockChainP42.Models;

namespace BlockChainP42.Services
{
    public class StateService
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions { WriteIndented = true };

        public OperationResult Save(BlockChainService blockChain, string path)
        {
            try
            {
                var state = new BlockChainState
                {
                    Chain = blockChain.Chain,
                    Mempool = blockChain.Mempool
                };

                string temporaryPath = path + ".tmp";
                File.WriteAllText(temporaryPath, JsonSerializer.Serialize(state, Options));
                File.Move(temporaryPath, path, true);

                return new OperationResult(true, $"збережено блоків: {state.Chain.Count}, транзакцій у Mempool: {state.Mempool.Count}");
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
            {
                return new OperationResult(false, $"не вдалося зберегти файл: {exception.Message}");
            }
        }

        public OperationResult Load(BlockChainService blockChain, string path)
        {
            if (!File.Exists(path))
                return new OperationResult(false, "збереженого стану ще немає");

            BlockChainState? state;
            try
            {
                state = JsonSerializer.Deserialize<BlockChainState>(File.ReadAllText(path));
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
            {
                return new OperationResult(false, $"не вдалося прочитати файл: {exception.Message}");
            }

            if (state?.Chain == null || state.Mempool == null || state.Chain.Count == 0)
                return new OperationResult(false, "файл не містить блокчейну");

            var restored = new BlockChainService();
            if (state.Chain[0].Hash != restored.Chain[0].Hash)
                return new OperationResult(false, "файл містить інший genesis-блок");

            restored.Chain = state.Chain;
            if (!restored.ValidateEconomy(out string message))
                return new OperationResult(false, $"збережений ланцюг пошкоджено. {message}");

            blockChain.Chain = state.Chain;
            blockChain.Mempool = state.Mempool;

            return new OperationResult(true, $"відновлено блоків: {state.Chain.Count}, транзакцій у Mempool: {state.Mempool.Count}");
        }
    }
}
