using AITokenSaver.Core.Diagnostics;
using AITokenSaver.Core.Models;
using System.Text.Json;
using System.IO;
using System.IO.Pipes;
using System.Text;

namespace AITokenSaver.Tray.Services
{
    public class NamedPipeClientService
    {
        public async Task<TrayPipeResponseModel> SendAsync(string command)
        {
            TrayDebugLog.Write("Tray.PipeClient", $"SendAsync begin command={command}");

            try
            {
                using var client = new NamedPipeClientStream(
                    ".",
                    "AITokenSaver.TrayPipe",
                    PipeDirection.InOut,
                    PipeOptions.Asynchronous);

                using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(4000));

                TrayDebugLog.Write("Tray.PipeClient", $"Connecting command={command}");
                await client.ConnectAsync(cts.Token);
                TrayDebugLog.Write("Tray.PipeClient", $"Connected command={command}");

                var request = new TrayPipeRequestModel
                {
                    Command = command
                };

                var requestJson = JsonSerializer.Serialize(request);

                TrayDebugLog.Write("Tray.PipeClient", $"Writing request command={command}");
                await WriteFrameAsync(client, requestJson);

                TrayDebugLog.Write("Tray.PipeClient", $"Reading response command={command}");
                var responseJson = await ReadFrameAsync(client);

                if (string.IsNullOrWhiteSpace(responseJson))
                {
                    TrayDebugLog.Write("Tray.PipeClient", $"Empty response command={command}");

                    return new TrayPipeResponseModel
                    {
                        Success = false,
                        Message = "Empty response from app."
                    };
                }

                var response = JsonSerializer.Deserialize<TrayPipeResponseModel>(responseJson)
                               ?? new TrayPipeResponseModel
                               {
                                   Success = false,
                                   Message = "Invalid response payload."
                               };

                TrayDebugLog.Write("Tray.PipeClient",
                    $"SendAsync end command={command} success={response.Success} message={response.Message}");

                return response;
            }
            catch (Exception ex)
            {
                TrayDebugLog.WriteException("Tray.PipeClient", ex);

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

        private static async Task<byte[]> ReadExactAsync(Stream stream, int length)
        {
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
    }
}