using System;

namespace MicroRabbit.Presentation.MVC.Models
{
    public class TransferLogDto
    {
        public int Id { get; set; }
        public Guid EventId { get; set; }
        public int FromAccount { get; set; }
        public int ToAccount { get; set; }
        public decimal Amount { get; set; }
    }
}
