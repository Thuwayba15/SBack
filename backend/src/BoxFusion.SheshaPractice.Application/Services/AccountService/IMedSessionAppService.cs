using Abp.Application.Services;
using BoxFusion.SheshaPractice.Common.Services.AccountService.DTO;
using System.Threading.Tasks;

namespace BoxFusion.SheshaPractice.Common.Services.AccountService;

public interface IMedSessionAppService : IApplicationService
{
    Task<CurrentLoginInformationsOutput> GetCurrentLoginInformations();
}
