using Faruq.Core.Models;
using Faruq.Core.Protocol;

namespace Babel.Hub.Services;

public interface ITransferOrchestrator
{
    Task<TransferReady> InitiateTransfer(TransferInitRequest request, string requesterConnectionId);
    Task<TransferReady> ResumeTransfer(TransferResumeRequest request);
    Task CancelTransfer(Guid transferId);
    Task PauseTransfer(Guid transferId);
    IEnumerable<TransferInfo> GetActiveTransfers();
    TransferInfo? GetTransfer(Guid transferId);
}