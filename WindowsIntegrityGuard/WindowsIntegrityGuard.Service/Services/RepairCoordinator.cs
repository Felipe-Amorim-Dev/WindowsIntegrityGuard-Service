using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WindowsIntegrityGuard.Core.Enums;
using WindowsIntegrityGuard.Core.Interfaces;
using WindowsIntegrityGuard.Core.Models;
using WindowsIntegrityGuard.Core.Services;

namespace WindowsIntegrityGuard.Service.Services
{
    public sealed class RepairCoordinator : IRepairCoordinator
    {
        private readonly object _lock = new();
        private readonly ILogger<RepairCoordinator> _logger;
        private readonly IRepairEngine _repairEngine;
        private readonly ServiceStateManager _stateManager;
        private readonly IDashboardStateService _dashboardStateService;
        private readonly IHostApplicationLifetime _applicationLifetime;
        private Task? _activeRepair;

        public RepairCoordinator(ILogger<RepairCoordinator> logger, IRepairEngine repairEngine, ServiceStateManager stateManager, IDashboardStateService dashboardStateService, IHostApplicationLifetime applicationLifetime)
        {
            _logger = logger;
            _repairEngine = repairEngine;
            _stateManager = stateManager;
            _dashboardStateService = dashboardStateService;
            _applicationLifetime = applicationLifetime;
        }

        public bool TryStartRepair()
        {
            lock (_lock)
            {
                if (_activeRepair is { IsCompleted: false })
                {
                    _logger.LogWarning("Tentativa de iniciar nova reparação enquanto outra ainda está em execução.");
                    return false;
                }

                DashboardSnapshot snapshot = _dashboardStateService.GetSnapshot();

                if (snapshot.IntegrityStatus != IntegrityStatus.Corrupted)
                {
                    _logger.LogWarning("Tentativa de iniciar reparação sem corrupção confirmada. Integridade atual: {Status}.", snapshot.IntegrityStatus);
                    return false;
                }

                if (_stateManager.Status != ServiceStatus.Completed)
                {
                    _logger.LogWarning("Tentativa de iniciar reparação com o Service no estado {Status}.", _stateManager.Status);
                    return false;
                }

                if (!_stateManager.TryTransition(ServiceStatus.Repairing))
                {
                    return false;
                }

                _dashboardStateService.MarkRepairStarted();
                _activeRepair = ExecuteRepairAsync(snapshot, _applicationLifetime.ApplicationStopping);

                return true;
            }
        }

        #region Metodos Privados

        private async Task ExecuteRepairAsync(DashboardSnapshot snapshot, CancellationToken cancellationToken)
        {
            _logger.LogInformation("Iniciando reparação autorizada pelo usuário.");

            RepairRequest request = new()
            {
                Assessment = new IntegrityAssessment
                {
                    Status = snapshot.IntegrityStatus,
                    Message = snapshot.LastScanMessage,
                    AssessedAt = snapshot.LastScanAt ?? DateTimeOffset.UtcNow
                },
                AllowRepair = true
            };

            try
            {
                RepairResult result = await _repairEngine.RepairAsync(request, cancellationToken);

                if (result.Status == RepairStatus.Completed)
                {
                    _stateManager.TryTransition(ServiceStatus.Completed);
                    _dashboardStateService.MarkRepairCompleted(result);

                    _logger.LogInformation("Reparação concluída com sucesso. {Message}", result.Message);
                    return;
                }

                _stateManager.TryTransition(ServiceStatus.Failed);
                _dashboardStateService.MarkRepairFailed(result.Message);

                _logger.LogError("A reparação não foi concluída. Status: {Status}. {Message}", result.Status, result.Message);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                _dashboardStateService.MarkRepairFailed("A reparação foi cancelada devido ao encerramento do Service.");
                _stateManager.TryTransition(ServiceStatus.Failed);

                _logger.LogInformation("A reparação foi cancelada devido ao encerramento do Service.");
            }
            catch (Exception ex)
            {
                _dashboardStateService.MarkRepairFailed("Falha inesperada durante a reparação.");
                _stateManager.TryTransition(ServiceStatus.Failed);

                _logger.LogError(ex, "Falha inesperada durante a reparação.");
            }
        }

        #endregion
    }
}
