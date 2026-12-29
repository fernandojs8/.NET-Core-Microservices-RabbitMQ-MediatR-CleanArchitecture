using MicroRabbit.Presentation.MVC.Models;
using MicroRabbit.Presentation.MVC.Models.DTO;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MicroRabbit.Presentation.MVC.Services
{
    public interface ITransferService
    {
        Task<IReadOnlyList<AccountDto>> GetAccounts();
        Task<IReadOnlyList<TransferLogDto>> GetTransferLogs();
        Task Transfer(TransferDTO transferDTO);
    }
}
