using GroceryMart.Web.Models;
using GroceryMart.Web.Models.ViewModels;

namespace GroceryMart.Web.Services.Interfaces;

public record CreateAgentResult(bool Succeeded, string? Error = null, string? TempPassword = null);

public interface IDeliveryService
{
    // ----- admin -----
    Task<List<AgentRowViewModel>> ListAgentsAsync();
    Task<List<AgentOption>> GetActiveAgentOptionsAsync();
    Task<CreateAgentResult> CreateAgentAsync(AgentCreateViewModel model);
    Task<ServiceResult> SetActiveAsync(string agentId, bool active);

    // ----- the agent (every call is filtered by the agent's own id) -----
    Task<AgentDeliveriesPageViewModel> GetMyDeliveriesAsync(string agentId, bool delivered);
    Task<AgentDeliveryViewModel?> GetMyDeliveryAsync(string agentId, int orderId);
    Task<ServiceResult> MarkDeliveredAsync(string agentId, int orderId);
}
