using Abp.Application.Services;
using BoxFusion.SheshaPractice.Common.Services.QueueOperationsService.DTO;
using System.Threading.Tasks;

namespace BoxFusion.SheshaPractice.Common.Services.QueueOperationsService;

public interface IQueueOperationsAppService : IApplicationService
{
    Task<ClinicianQueueDashboardDto> GetClinicianQueue(GetClinicianQueueInput input);
    Task<ClinicianQueueReviewDto> GetQueueTicketForReview(GetQueueTicketForReviewInput input);
    Task<UpdateQueueTicketStatusOutput> UpdateQueueTicketStatus(UpdateQueueTicketStatusInput input);
    Task<OverrideQueueTicketUrgencyOutput> OverrideQueueTicketUrgency(OverrideQueueTicketUrgencyInput input);
}
