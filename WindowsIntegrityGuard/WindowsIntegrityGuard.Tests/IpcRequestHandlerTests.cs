using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WindowsIntegrityGuard.Core.Enums;
using WindowsIntegrityGuard.Core.Interfaces;
using WindowsIntegrityGuard.Core.Interfaces.Ipc;
using WindowsIntegrityGuard.Core.Models;
using WindowsIntegrityGuard.Core.Models.Ipc;
using WindowsIntegrityGuard.Core.Services;

namespace WindowsIntegrityGuard.Tests
{
    public sealed class IpcRequestHandlerTests
    {
        [Fact]
        public async Task HandleAsync_ShouldReturnSuccess_WhenCommandIsPing()
        {
            var stateManager = new ServiceStateManager();
            var dashboardStateService = new FakeDashboardStateService(stateManager);
            var scanCoordinator = new FakeScanCoordinator();
            var scanHistoryService = new FakeScanHistoryService();
            var serviceSettingsService = new FakeServiceSettingsService();
            var repairCoordinator = new FakeRepairCoordinator();

            var handler = new IpcRequestHandler(stateManager, dashboardStateService, scanCoordinator, scanHistoryService, serviceSettingsService, repairCoordinator);

            var request = new IpcRequest
            {
                Command = "ping"
            };

            IpcResponse response = await handler.HandleAsync(request);

            Assert.True(response.Success);
            Assert.Equal("Windows Integrity Guard Service disponível.", response.Message);
        }

        [Fact]
        public async Task HandleAsync_ShouldReturnCurrentStatus_WhenCommandIsStatus()
        {
            var stateManager = new ServiceStateManager();
            var dashboardStateService = new FakeDashboardStateService(stateManager);
            var scanCoordinator = new FakeScanCoordinator();
            var scanHistoryService = new FakeScanHistoryService();
            var serviceSettingsService = new FakeServiceSettingsService();
            var repairCoordinator = new FakeRepairCoordinator();

            var handler = new IpcRequestHandler(stateManager, dashboardStateService, scanCoordinator, scanHistoryService, serviceSettingsService, repairCoordinator);

            var request = new IpcRequest
            {
                Command = "status"
            };

            IpcResponse response = await handler.HandleAsync(request);

            Assert.True(response.Success);
            Assert.NotNull(response.Data);
        }

        [Fact]
        public async Task HandleAsync_ShouldReturnDashboard_WhenCommandIsDashboard()
        {
            var stateManager = new ServiceStateManager();
            var dashboardStateService = new FakeDashboardStateService(stateManager);
            var scanCoordinator = new FakeScanCoordinator();
            var scanHistoryService = new FakeScanHistoryService();
            var serviceSettingsService = new FakeServiceSettingsService();
            var repairCoordinator = new FakeRepairCoordinator();

            var handler = new IpcRequestHandler(stateManager, dashboardStateService, scanCoordinator, scanHistoryService, serviceSettingsService, repairCoordinator);

            var request = new IpcRequest
            {
                Command = "dashboard"
            };

            IpcResponse response = await handler.HandleAsync(request);

            Assert.True(response.Success);
            Assert.NotNull(response.Data);
        }

        [Fact]
        public async Task HandleAsync_ShouldStartScan_WhenCommandIsStartScan()
        {
            var stateManager = new ServiceStateManager();
            var dashboardStateService = new FakeDashboardStateService(stateManager);
            var scanCoordinator = new FakeScanCoordinator();
            var scanHistoryService = new FakeScanHistoryService();
            var serviceSettingsService = new FakeServiceSettingsService();
            var repairCoordinator = new FakeRepairCoordinator();

            var handler = new IpcRequestHandler(stateManager, dashboardStateService, scanCoordinator, scanHistoryService, serviceSettingsService, repairCoordinator);

            var request = new IpcRequest
            {
                Command = "start-scan"
            };

            IpcResponse response = await handler.HandleAsync(request);

            Assert.True(response.Success);
        }

        [Fact]
        public async Task HandleAsync_ShouldRejectScan_WhenScanCannotStart()
        {
            var stateManager = new ServiceStateManager();
            var dashboardStateService = new FakeDashboardStateService(stateManager);
            var scanCoordinator = new FakeScanCoordinator(false);
            var scanHistoryService = new FakeScanHistoryService();
            var serviceSettingsService = new FakeServiceSettingsService();
            var repairCoordinator = new FakeRepairCoordinator();

            var handler = new IpcRequestHandler(stateManager, dashboardStateService, scanCoordinator, scanHistoryService, serviceSettingsService, repairCoordinator);

            var request = new IpcRequest
            {
                Command = "start-scan"
            };

            IpcResponse response = await handler.HandleAsync(request);

            Assert.False(response.Success);
        }

        [Fact]
        public async Task HandleAsync_ShouldReturnError_WhenCommandIsUnknown()
        {
            var stateManager = new ServiceStateManager();
            var dashboardStateService = new FakeDashboardStateService(stateManager);
            var scanCoordinator = new FakeScanCoordinator();
            var scanHistoryService = new FakeScanHistoryService();
            var serviceSettingsService = new FakeServiceSettingsService();
            var repairCoordinator = new FakeRepairCoordinator();

            var handler = new IpcRequestHandler(stateManager, dashboardStateService, scanCoordinator, scanHistoryService, serviceSettingsService, repairCoordinator);

            var request = new IpcRequest
            {
                Command = "invalid-command"
            };

            IpcResponse response = await handler.HandleAsync(request);

            Assert.False(response.Success);
        }

        [Fact]
        public async Task HandleAsync_ShouldReturnError_WhenCommandIsEmpty()
        {
            var stateManager = new ServiceStateManager();
            var dashboardStateService = new FakeDashboardStateService(stateManager);
            var scanCoordinator = new FakeScanCoordinator();
            var scanHistoryService = new FakeScanHistoryService();
            var serviceSettingsService = new FakeServiceSettingsService();
            var repairCoordinator = new FakeRepairCoordinator();

            var handler = new IpcRequestHandler(stateManager, dashboardStateService, scanCoordinator, scanHistoryService, serviceSettingsService, repairCoordinator);

            var request = new IpcRequest
            {
                Command = string.Empty
            };

            IpcResponse response = await handler.HandleAsync(request);

            Assert.False(response.Success);
        }

        [Fact]
        public async Task HandleAsync_ShouldReturnScanOnStartup_WhenCommandIsGetScanOnStartup()
        {
            var stateManager = new ServiceStateManager();
            var dashboardStateService = new FakeDashboardStateService(stateManager);
            var scanCoordinator = new FakeScanCoordinator();
            var scanHistoryService = new FakeScanHistoryService();
            var serviceSettingsService = new FakeServiceSettingsService();
            var repairCoordinator = new FakeRepairCoordinator();
            await serviceSettingsService.SetScanOnStartupAsync(true);

            var handler = new IpcRequestHandler(stateManager, dashboardStateService, scanCoordinator, scanHistoryService, serviceSettingsService, repairCoordinator);

            IpcResponse response = await handler.HandleAsync(new IpcRequest { Command = "get-scan-on-startup" });

            Assert.True(response.Success);
            Assert.Equal(true, response.Data);
        }

        [Fact]
        public async Task HandleAsync_ShouldEnableScanOnStartup()
        {
            var stateManager = new ServiceStateManager();
            var dashboardStateService = new FakeDashboardStateService(stateManager);
            var scanCoordinator = new FakeScanCoordinator();
            var scanHistoryService = new FakeScanHistoryService();
            var serviceSettingsService = new FakeServiceSettingsService();
            var repairCoordinator = new FakeRepairCoordinator();

            var handler = new IpcRequestHandler(stateManager, dashboardStateService, scanCoordinator, scanHistoryService, serviceSettingsService, repairCoordinator);

            IpcResponse response = await handler.HandleAsync(new IpcRequest { Command = "set-scan-on-startup:true" });
            ServiceSettings settings = await serviceSettingsService.LoadAsync();

            Assert.True(response.Success);
            Assert.True(settings.ScanOnStartup);
        }

        [Fact]
        public async Task HandleAsync_ShouldRejectInvalidScanOnStartupValue()
        {
            var stateManager = new ServiceStateManager();
            var dashboardStateService = new FakeDashboardStateService(stateManager);
            var scanCoordinator = new FakeScanCoordinator();
            var scanHistoryService = new FakeScanHistoryService();
            var serviceSettingsService = new FakeServiceSettingsService();
            var repairCoordinator = new FakeRepairCoordinator();

            var handler = new IpcRequestHandler(stateManager, dashboardStateService, scanCoordinator, scanHistoryService, serviceSettingsService, repairCoordinator);

            IpcResponse response = await handler.HandleAsync(new IpcRequest { Command = "set-scan-on-startup:invalid" });

            Assert.False(response.Success);
        }

        private sealed class FakeDashboardStateService : IDashboardStateService
        {
            private readonly ServiceStateManager _stateManager;

            public FakeDashboardStateService(ServiceStateManager stateManager)
            {
                _stateManager = stateManager;
            }

            public DashboardSnapshot GetSnapshot()
            {
                return new DashboardSnapshot
                {
                    ServiceStatus = _stateManager.Status,
                    IntegrityStatus = IntegrityStatus.NotStarted,
                    CurrentOperation = "Em espera"
                };
            }

            public void MarkScanStarted()
            {
            }

            public void UpdateOperation(string operation, double? progress = null)
            {
            }

            public void MarkScanCompleted(IntegrityScanResult result)
            {
            }

            public void MarkScanFailed()
            {
            }

            public void MarkRepairStarted()
            {
            }

            public void MarkRepairCompleted(RepairResult result)
            {
            }

            public void MarkRepairFailed(string message)
            {
            }

            public void UpdateRepairOperation(string operation, double? progress = null)
            {
            }
        }

        private sealed class FakeScanCoordinator : IScanCoordinator
        {
            private readonly bool _startResult;

            public FakeScanCoordinator(bool startResult = true)
            {
                _startResult = startResult;
            }

            public bool TryStartScan()
            {
                return _startResult;
            }
        }

        private sealed class FakeScanHistoryService : IScanHistoryService
        {
            public Task AddAsync(ScanHistoryEntry entry, CancellationToken cancellationToken = default)
            {
                return Task.CompletedTask;
            }

            public Task<IReadOnlyList<ScanHistoryEntry>> GetAllAsync(CancellationToken cancellationToken = default)
            {
                IReadOnlyList<ScanHistoryEntry> history = [];
                return Task.FromResult(history);
            }
        }

        private sealed class FakeServiceSettingsService : IServiceSettingsService
        {
            private ServiceSettings _settings = new();

            public Task<ServiceSettings> LoadAsync(CancellationToken cancellationToken = default)
            {
                return Task.FromResult(_settings);
            }

            public Task SaveAsync(ServiceSettings settings, CancellationToken cancellationToken = default)
            {
                _settings = settings;
                return Task.CompletedTask;
            }

            public Task SetScanOnStartupAsync(bool enabled, CancellationToken cancellationToken = default)
            {
                _settings.ScanOnStartup = enabled;
                return Task.CompletedTask;
            }
        }

        private sealed class FakeRepairCoordinator : IRepairCoordinator
        {
            private readonly bool _startResult;

            public FakeRepairCoordinator(bool startResult = true)
            {
                _startResult = startResult;
            }

            public bool TryStartRepair()
            {
                return _startResult;
            }
        }
    }
}