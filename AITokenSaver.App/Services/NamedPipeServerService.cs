using AITokenSaver.Core.Diagnostics;
using AITokenSaver.Core.Models;
using System.Text.Json;
using System.IO;
using System.IO.Pipes;
using System.Security.AccessControl;         
using System.Security.Principal;             
using System.Text;

namespace AITokenSaver.App.Services
{
    public class NamedPipeServerService : IDisposable
    {
        public const string PipeName = "AITokenSaver.TrayPipe";

        private CancellationTokenSource? _cts;
        private Task? _serverTask;

        public Func<TrayPipeResponseModel>? GetDashboardSummaryHandler { get; set; }
        public Func<TrayPipeResponseModel>? GetPendingNotificationHandler { get; set; }
        public Action? OpenDashboardHandler { get; set; }
        public Action? PauseAllWatchersHandler { get; set; }
        public Action? ResumeAllWatchersHandler { get; set; }
        public Action? QuitApplicationHandler { get; set; }
        
        public Func<TrayPipeResponseModel>? ReindexAllHandler { get; set; }

        public void Start()
        {
            if (_serverTask != null)
            {
                TrayDebugLog.Write("App.PipeServer", "Start skipped: already running");
                return;
            }

            TrayDebugLog.Write("App.PipeServer", "Start");
            _cts = new CancellationTokenSource();
            _serverTask = Task.Run(() => ListenLoopAsync(_cts.Token));
        }

        private async Task ListenLoopAsync(CancellationToken cancellationToken)
        {
            TrayDebugLog.Write("App.PipeServer", "ListenLoopAsync begin");

            while (!cancellationToken.IsCancellationRequested)
            {
                NamedPipeServerStream? server = null;

                try
                {
                    TrayDebugLog.Write("App.PipeServer", "Waiting for connection");

                    
                    var pipeSecurity = new PipeSecurity();
                    var currentUser = WindowsIdentity.GetCurrent().User!;
                    pipeSecurity.AddAccessRule(new PipeAccessRule(
                        currentUser,
                        PipeAccessRights.ReadWrite | PipeAccessRights.CreateNewInstance,
                        AccessControlType.Allow));

                    server = NamedPipeServerStreamAcl.Create(
                        PipeName,
                        PipeDirection.InOut,
                        NamedPipeServerStream.MaxAllowedServerInstances,
                        PipeTransmissionMode.Byte,
                        PipeOptions.Asynchronous,
                        inBufferSize: 0,
                        outBufferSize: 0,
                        pipeSecurity);

                    await server.WaitForConnectionAsync(cancellationToken);

                    TrayDebugLog.Write("App.PipeServer", "Client connected");

                    var connectedServer = server;
                    _ = Task.Run(() => HandleClientAsync(connectedServer), cancellationToken);
                    server = null;
                }
                catch (OperationCanceledException)
                {
                    TrayDebugLog.Write("App.PipeServer", "ListenLoopAsync canceled");
                    server?.Dispose();
                    break;
                }
                catch (Exception ex)
                {
                    TrayDebugLog.WriteException("App.PipeServer", ex);
                    server?.Dispose();
                }
            }

            TrayDebugLog.Write("App.PipeServer", "ListenLoopAsync end");
        }

        private async Task HandleClientAsync(NamedPipeServerStream? server)
        {
            if (server == null)
            {
                TrayDebugLog.Write("App.PipeServer", "HandleClientAsync aborted: server is null");
                return;
            }

            try
            {
                var requestJson = await ReadFrameAsync(server);

                TrayDebugLog.Write("App.PipeServer",
                    $"Raw request received empty={string.IsNullOrWhiteSpace(requestJson)}");

                if (string.IsNullOrWhiteSpace(requestJson))
                    return;

                var request = JsonSerializer.Deserialize<TrayPipeRequestModel>(requestJson)
                              ?? new TrayPipeRequestModel();

                TrayDebugLog.Write("App.PipeServer", $"Command received={request.Command}");

                var response = HandleRequest(request);
                var responseJson = JsonSerializer.Serialize(response);

                TrayDebugLog.Write("App.PipeServer",
                    $"Writing response success={response.Success} message={response.Message}");

                await WriteFrameAsync(server, responseJson);
            }
            catch (Exception ex)
            {
                TrayDebugLog.WriteException("App.PipeServer", ex);
            }
            finally
            {
                try
                {
                    if (server.IsConnected)
                        server.Disconnect();
                }
                catch
                {
                }

                server.Dispose();
            }
        }

        private TrayPipeResponseModel HandleRequest(TrayPipeRequestModel request)
        {
            try
            {
                var command = request.Command?.Trim().ToLowerInvariant();
                TrayDebugLog.Write("App.PipeServer", $"HandleRequest command={command}");

                switch (command)
                {
                    case "get-dashboard-summary":
                        return GetDashboardSummaryHandler?.Invoke()
                               ?? new TrayPipeResponseModel
                               {
                                   Success = false,
                                   Message = "Summary handler not configured."
                               };

                    case "get-pending-notification":
                        return GetPendingNotificationHandler?.Invoke()
                               ?? new TrayPipeResponseModel
                               {
                                   Success = false,
                                   Message = "Notification handler not configured."
                               };

                    case "open-dashboard":
                        OpenDashboardHandler?.Invoke();
                        return new TrayPipeResponseModel
                        {
                            Success = true,
                            Message = "Dashboard opened."
                        };

                    case "pause-all-watchers":
                        PauseAllWatchersHandler?.Invoke();
                        return new TrayPipeResponseModel
                        {
                            Success = true,
                            Message = "All watchers paused.",
                            WatchersPaused = true
                        };

                    case "resume-all-watchers":
                        ResumeAllWatchersHandler?.Invoke();
                        return new TrayPipeResponseModel
                        {
                            Success = true,
                            Message = "All watchers resumed.",
                            WatchersPaused = false
                        };

                    case "quit-app":
                        QuitApplicationHandler?.Invoke();
                        return new TrayPipeResponseModel
                        {
                            Success = true,
                            Message = "Application shutdown requested."
                        };

                    
                    case "reindex-all":
                        return ReindexAllHandler?.Invoke()
                               ?? new TrayPipeResponseModel
                               {
                                   Success = false,
                                   Message = "Reindex handler not configured."
                               };

                    default:
                        return new TrayPipeResponseModel
                        {
                            Success = false,
                            Message = $"Unknown command: {request.Command}"
                        };
                }
            }
            catch (Exception ex)
            {
                TrayDebugLog.WriteException("App.PipeServer", ex);

                return new TrayPipeResponseModel
                {
                    Success = false,
                    Message = ex.Message
                };
            }
        }

        private const int MaxPayloadBytes = 65_536; 

        private static async Task<string> ReadFrameAsync(Stream stream)
        {
            var lengthBuffer = await ReadExactAsync(stream, 4);
            var length = BitConverter.ToInt32(lengthBuffer, 0);

            if (length <= 0)
                return string.Empty;

            if (length > MaxPayloadBytes)
                throw new InvalidDataException(
                    $"Pipe payload too large: {length} bytes (max {MaxPayloadBytes}).");

            var payloadBuffer = await ReadExactAsync(stream, length);
            return Encoding.UTF8.GetString(payloadBuffer);
        }

        private static async Task WriteFrameAsync(Stream stream, string payload)
        {
            var payloadBuffer = Encoding.UTF8.GetBytes(payload);
            var lengthBuffer = BitConverter.GetBytes(payloadBuffer.Length);

            await stream.WriteAsync(lengthBuffer, 0, lengthBuffer.Length);
            await stream.WriteAsync(payloadBuffer, 0, payloadBuffer.Length);
            await stream.FlushAsync();
        }

        private static async Task<byte[]> ReadExactAsync(Stream? stream, int length)
        {
            if (stream == null)
                throw new InvalidOperationException("ReadExactAsync received a null stream.");

            var buffer = new byte[length];
            var offset = 0;

            while (offset < length)
            {
                var read = await stream.ReadAsync(buffer, offset, length - offset);
                if (read == 0)
                    throw new IOException("Pipe closed while reading frame.");

                offset += read;
            }

            return buffer;
        }

        public void Dispose()
        {
            try
            {
                _cts?.Cancel();
            }
            catch
            {
            }

            _cts?.Dispose();
            _cts = null;
            _serverTask = null;
        }
    }
}