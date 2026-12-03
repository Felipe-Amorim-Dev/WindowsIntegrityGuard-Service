using Serilog;
using Serilog.Events;
using System.Text;
using WindowsIntegrityGuard.Core.Interfaces;
using WindowsIntegrityGuard.Core.Services;
using WindowsIntegrityGuard.Service;
using WindowsIntegrityGuard.Service.Communication;
using WindowsIntegrityGuard.Service.Scanners;
using WindowsIntegrityGuard.Service.Services;

Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

const string mutexName = @"Global\WindowsIntegrityGuard.Service";
using var singleInstanceMutex = new Mutex(true, mutexName, out bool isFirstInstance);

if (!isFirstInstance)
{
    Console.WriteLine("Windows Integrity Guard Service já está em execução.");
    return;
}

HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

string logDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "WindowsIntegrityGuard", "Logs");
string logFilePath = Path.Combine(logDirectory, "service-.log");

Directory.CreateDirectory(logDirectory);

builder.Services.AddWindowsService(options =>
{
    options.ServiceName = "Windows Integrity Guard";
});

builder.Services.AddSerilog((services, configuration) => configuration
    .MinimumLevel.Information()
    .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
    .Enrich.FromLogContext()
    .WriteTo.Console()
    .WriteTo.File(logFilePath, rollingInterval: RollingInterval.Day, retainedFileCountLimit: 14, shared: true));

builder.Services.AddSingleton<ServiceStateManager>();
builder.Services.AddSingleton<IServiceSettingsService, ServiceSettingsService>();
builder.Services.AddSingleton<IDashboardStateService, DashboardStateService>();
builder.Services.AddSingleton<IScanHistoryService, ScanHistoryService>();
builder.Services.AddSingleton<IIpcRequestHandler, IpcRequestHandler>();

builder.Services.AddSingleton<SfcCbsLogReader>();
builder.Services.AddSingleton<SfcIntegrityScanner>();
builder.Services.AddSingleton<IComponentStoreHealthService, DismComponentStoreHealthService>();
builder.Services.AddSingleton<ISystemIntegrityClassifier, SystemIntegrityClassifier>();
builder.Services.AddSingleton<IIntegrityScanner, HybridIntegrityScanner>();

builder.Services.AddSingleton<IFileHashService, FileHashService>();
builder.Services.AddSingleton<IDigitalSignatureService, DigitalSignatureService>();
builder.Services.AddSingleton<IIntegrityResultClassifier, IntegrityResultClassifier>();
builder.Services.AddSingleton<IScanCoordinator, ScanCoordinator>();
builder.Services.AddSingleton<IRepairCoordinator, RepairCoordinator>();
builder.Services.AddSingleton<ISfcRepairService, SfcRepairService>();
builder.Services.AddSingleton<IDismRepairService, DismRepairService>();
builder.Services.AddSingleton<IRepairValidationService, RepairValidationService>();
builder.Services.AddSingleton<IRepairHistoryService, RepairHistoryService>();
builder.Services.AddSingleton<IRepairEngine, RepairEngine>();

builder.Services.AddHostedService<Worker>();
builder.Services.AddHostedService<NamedPipeServer>();

var host = builder.Build();

Log.Information("Instância do Windows Integrity Guard Service iniciada. PID: {ProcessId}", Environment.ProcessId);

await host.RunAsync();