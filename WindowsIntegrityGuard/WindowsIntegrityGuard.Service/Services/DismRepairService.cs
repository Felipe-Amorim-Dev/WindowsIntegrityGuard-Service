using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WindowsIntegrityGuard.Core.Enums;
using WindowsIntegrityGuard.Core.Interfaces;
using WindowsIntegrityGuard.Core.Models;

namespace WindowsIntegrityGuard.Service.Services
{
    public sealed class DismRepairService : IDismRepairService
    {
        private readonly TimeSpan _timeout;
        private readonly ILogger<DismRepairService> _logger;

        public DismRepairService(IConfiguration configuration, ILogger<DismRepairService> logger)
        {
            int minutes = configuration.GetValue<int>("WindowsIntegrityGuard:RepairTimeoutMinutes", 60);
            _timeout = TimeSpan.FromMinutes(minutes > 0 ? minutes : 60);
            _logger = logger;
        }

        public async Task<RepairCommandResult> RepairAsync(CancellationToken cancellationToken = default)
        {
            DateTimeOffset startedAt = DateTimeOffset.UtcNow;

            string windowsDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string executable = Path.Combine(windowsDirectory, "System32", "dism.exe");

            using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeoutSource.CancelAfter(_timeout);

            try
            {
                var processInfo = new ProcessStartInfo
                {
                    FileName = executable,
                    Arguments = "/Online /Cleanup-Image /RestoreHealth",
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                };

                using var process = new Process { StartInfo = processInfo };

                if (!process.Start())
                {
                    return CreateFailedResult("Não foi possível iniciar o DISM.", startedAt);
                }

                Task<string> outputTask = process.StandardOutput.ReadToEndAsync();
                Task<string> errorTask = process.StandardError.ReadToEndAsync();

                try
                {
                    await process.WaitForExitAsync(timeoutSource.Token);
                }
                catch (OperationCanceledException)
                {
                    if (!process.HasExited)
                    {
                        process.Kill(entireProcessTree: true);
                    }

                    await process.WaitForExitAsync();

                    if (cancellationToken.IsCancellationRequested)
                    {
                        throw;
                    }

                    return new RepairCommandResult
                    {
                        Status = RepairCommandStatus.TimedOut,
                        Message = "A execução do DISM excedeu o tempo limite.",
                        StartedAt = startedAt,
                        FinishedAt = DateTimeOffset.UtcNow
                    };
                }

                string output = await outputTask;
                string error = await errorTask;

                if (process.ExitCode != 0)
                {
                    _logger.LogError("DISM falhou. ExitCode: {ExitCode}. StdOut: {Output}. StdErr: {Error}", process.ExitCode, output.Trim(), error.Trim());
                }

                return new RepairCommandResult
                {
                    Status = process.ExitCode == 0 ? RepairCommandStatus.Success : RepairCommandStatus.Failed,
                    ExitCode = process.ExitCode,
                    Output = output,
                    ErrorOutput = error,
                    Message = process.ExitCode == 0 ? "DISM executado com sucesso." : CreateFailureMessage(process.ExitCode, output, error),
                    StartedAt = startedAt,
                    FinishedAt = DateTimeOffset.UtcNow
                };
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                return CreateFailedResult(ex.Message, startedAt);
            }
        }

        private static RepairCommandResult CreateFailedResult(string message, DateTimeOffset startedAt)
        {
            return new RepairCommandResult
            {
                Status = RepairCommandStatus.Failed,
                Message = message,
                StartedAt = startedAt,
                FinishedAt = DateTimeOffset.UtcNow
            };
        }

        private static string CreateFailureMessage(int exitCode, string output, string error)
        {
            string details = !string.IsNullOrWhiteSpace(error) ? error.Trim() : output.Trim();

            if (string.IsNullOrWhiteSpace(details))
            {
                return $"O DISM falhou com o código {exitCode}.";
            }

            string[] lines = details.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            string summary = string.Join(" ", lines.TakeLast(Math.Min(4, lines.Length)));

            return $"O DISM falhou com o código {exitCode}. {summary}";
        }
    }
}
