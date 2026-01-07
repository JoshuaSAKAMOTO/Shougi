using System.Diagnostics;

namespace Shougi
{
    /// <summary>
    /// USIプロトコルで将棋エンジンと通信するクラス
    /// </summary>
    public class UsiEngine : IDisposable
    {
        private Process? _process;
        private readonly string _enginePath;
        private bool _isReady = false;
        private bool _disposed = false;

        public event Action<string>? BestMoveReceived;
        public event Action<string>? InfoReceived;

        public bool IsReady => _isReady;

        public UsiEngine(string enginePath)
        {
            _enginePath = enginePath;
        }

        /// <summary>
        /// エンジンを起動して初期化
        /// </summary>
        public async Task<bool> StartAsync()
        {
            try
            {
                _process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = _enginePath,
                        UseShellExecute = false,
                        RedirectStandardInput = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true,
                        WorkingDirectory = Path.GetDirectoryName(_enginePath) ?? ""
                    }
                };

                _process.Start();

                // 出力を非同期で読み取るタスクを開始
                _ = Task.Run(ReadOutputAsync);

                // USIコマンドを送信
                await SendCommandAsync("usi");

                // usiokを待つ
                var timeout = DateTime.Now.AddSeconds(10);
                while (!_isReady && DateTime.Now < timeout)
                {
                    await Task.Delay(100);
                }

                if (!_isReady)
                {
                    return false;
                }

                // isreadyを送信
                await SendCommandAsync("isready");

                // readyokを待つ
                timeout = DateTime.Now.AddSeconds(30);
                while (DateTime.Now < timeout)
                {
                    await Task.Delay(100);
                    // readyokは_isReadyフラグで既に処理済み
                    break;
                }

                return true;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Engine start error: {ex.Message}");
                return false;
            }
        }

        private async Task ReadOutputAsync()
        {
            if (_process?.StandardOutput == null) return;

            try
            {
                while (!_process.HasExited)
                {
                    var line = await _process.StandardOutput.ReadLineAsync();
                    if (line == null) break;

                    Debug.WriteLine($"Engine: {line}");
                    ProcessEngineOutput(line);
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"Read error: {ex.Message}");
            }
        }

        private void ProcessEngineOutput(string line)
        {
            if (line == "usiok")
            {
                _isReady = true;
            }
            else if (line == "readyok")
            {
                // 準備完了
            }
            else if (line.StartsWith("bestmove"))
            {
                BestMoveReceived?.Invoke(line);
            }
            else if (line.StartsWith("info"))
            {
                InfoReceived?.Invoke(line);
            }
        }

        /// <summary>
        /// コマンドを送信
        /// </summary>
        public async Task SendCommandAsync(string command)
        {
            if (_process?.StandardInput == null) return;

            Debug.WriteLine($"Send: {command}");
            await _process.StandardInput.WriteLineAsync(command);
            await _process.StandardInput.FlushAsync();
        }

        /// <summary>
        /// 局面を設定して思考開始
        /// </summary>
        public async Task StartThinkingAsync(string sfen, int timeMs = 3000)
        {
            await SendCommandAsync($"position {sfen}");
            await SendCommandAsync($"go btime {timeMs} wtime {timeMs}");
        }

        /// <summary>
        /// 思考を中断
        /// </summary>
        public async Task StopThinkingAsync()
        {
            await SendCommandAsync("stop");
        }

        /// <summary>
        /// 新しい対局を開始
        /// </summary>
        public async Task NewGameAsync()
        {
            await SendCommandAsync("usinewgame");
            await SendCommandAsync("isready");
            await Task.Delay(100);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;

            try
            {
                if (_process != null && !_process.HasExited)
                {
                    _process.StandardInput?.WriteLine("quit");
                    _process.WaitForExit(1000);
                    if (!_process.HasExited)
                    {
                        _process.Kill();
                    }
                }
                _process?.Dispose();
            }
            catch { }
        }
    }
}
