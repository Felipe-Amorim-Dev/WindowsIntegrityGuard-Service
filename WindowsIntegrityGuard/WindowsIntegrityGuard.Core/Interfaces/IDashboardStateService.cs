using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using WindowsIntegrityGuard.Core.Models;

namespace WindowsIntegrityGuard.Core.Interfaces
{
    public interface IDashboardStateService
    {
        DashboardSnapshot GetSnapshot();
        void MarkScanStarted();
        void UpdateOperation(string operation, double? progress = null);
        void MarkScanCompleted(IntegrityScanResult result);
        void MarkScanFailed();
        void MarkRepairStarted();
        void MarkRepairCompleted(RepairResult result);
        void MarkRepairFailed(string message);
        void UpdateRepairOperation(string operation, double? progress = null);
    }
}
