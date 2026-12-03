using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WindowsIntegrityGuard.Core.Enums;
using WindowsIntegrityGuard.Core.Interfaces;
using WindowsIntegrityGuard.Core.Models;

namespace WindowsIntegrityGuard.Core.Services
{
    public sealed class DashboardStateService : IDashboardStateService
    {
        private readonly object _lock = new();
        private readonly ServiceStateManager _stateManager;

        private IntegrityStatus _integrityStatus = IntegrityStatus.NotStarted;
        private string _currentOperation = "Em espera";
        private DateTimeOffset? _lastScanAt;
        private double? _scanProgress;
        private int? _filesVerified;
        private int? _problemsFound;
        private int? _problemsRepaired;
        private TimeSpan? _lastScanDuration;
        private string _lastScanMessage = string.Empty;

        public DashboardStateService(ServiceStateManager stateManager)
        {
            _stateManager = stateManager;
        }

        public DashboardSnapshot GetSnapshot()
        {
            lock (_lock)
            {
                return new DashboardSnapshot
                {
                    ServiceStatus = _stateManager.Status,
                    IntegrityStatus = _integrityStatus,
                    CurrentOperation = _currentOperation,
                    LastScanAt = _lastScanAt,
                    ScanProgress = _scanProgress,
                    FilesVerified = _filesVerified,
                    ProblemsFound = _problemsFound,
                    ProblemsRepaired = _problemsRepaired,
                    LastScanDuration = _lastScanDuration,
                    LastScanMessage = _lastScanMessage
                };
            }
        }

        public void MarkScanStarted()
        {
            lock (_lock)
            {
                _integrityStatus = IntegrityStatus.Scanning;
                _currentOperation = "Preparando verificação...";
                _scanProgress = 5;
                _filesVerified = null;
                _problemsFound = null;
                _problemsRepaired = null;
                _lastScanMessage = string.Empty;
            }
        }

        public void UpdateOperation(string operation, double? progress = null)
        {
            lock (_lock)
            {
                if (_stateManager.Status == ServiceStatus.Repairing)
                {
                    return;
                }

                SetOperation(operation, progress);
            }
        }

        public void UpdateRepairOperation(string operation, double? progress = null)
        {
            lock (_lock)
            {
                if (_stateManager.Status != ServiceStatus.Repairing)
                {
                    return;
                }

                SetOperation(operation, progress);
            }
        }

        public void MarkScanCompleted(IntegrityScanResult result)
        {
            ArgumentNullException.ThrowIfNull(result);

            lock (_lock)
            {
                _integrityStatus = result.Status;
                _currentOperation = GetCompletedOperation(result.Status);
                _lastScanAt = result.FinishedAt;
                _lastScanDuration = result.FinishedAt - result.StartedAt;
                _scanProgress = 100;
                _filesVerified = null;
                _problemsFound = result.ProblemsFound;
                _problemsRepaired = null;
                _lastScanMessage = result.Message;
            }
        }

        public void MarkScanFailed()
        {
            lock (_lock)
            {
                _integrityStatus = IntegrityStatus.Failed;
                _currentOperation = "Falha durante a verificação";
                _scanProgress = null;
            }
        }

        public void MarkRepairStarted()
        {
            lock (_lock)
            {
                _currentOperation = "Preparando reparação...";
                _scanProgress = 5;
                _problemsRepaired = null;
            }
        }

        public void MarkRepairCompleted(RepairResult result)
        {
            ArgumentNullException.ThrowIfNull(result);

            lock (_lock)
            {
                int repairedProblems = _problemsFound ?? 0;

                _integrityStatus = IntegrityStatus.Healthy;
                _currentOperation = "Reparação concluída";
                _scanProgress = 100;
                _problemsFound = 0;
                _problemsRepaired = repairedProblems;
                _lastScanMessage = result.Message;
            }
        }

        public void MarkRepairFailed(string message)
        {
            lock (_lock)
            {
                _currentOperation = "Falha durante a reparação";
                _scanProgress = null;
                _lastScanMessage = message;
            }
        }

        #region Metodos Privados

        private static string GetCompletedOperation(IntegrityStatus status)
        {
            return status switch
            {
                IntegrityStatus.Healthy => "Verificação concluída",
                IntegrityStatus.Corrupted => "Corrupção identificada",
                IntegrityStatus.Inconclusive => "Verificação inconclusiva",
                IntegrityStatus.Failed => "Falha durante a verificação",
                _ => "Operação concluída"
            };
        }

        private void SetOperation(string operation, double? progress)
        {
            _currentOperation = operation;

            if (progress.HasValue)
            {
                _scanProgress = Math.Clamp(progress.Value, 0, 100);
            }
        }

        #endregion
    }
}
