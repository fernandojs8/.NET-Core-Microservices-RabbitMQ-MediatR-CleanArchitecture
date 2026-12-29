using System.Collections.Generic;

namespace MicroRabbit.Presentation.MVC.Models
{
    public class DashboardViewModel
    {
        public TransferViewModel Transfer { get; set; } = new TransferViewModel();
        public IReadOnlyList<AccountDto> Accounts { get; set; } = new List<AccountDto>();
        public IReadOnlyList<TransferLogDto> TransferLogs { get; set; } = new List<TransferLogDto>();
        public string StatusMessage { get; set; }
        public string ErrorMessage { get; set; }
        public bool BankingAvailable { get; set; }
        public bool TransferApiAvailable { get; set; }
    }
}
