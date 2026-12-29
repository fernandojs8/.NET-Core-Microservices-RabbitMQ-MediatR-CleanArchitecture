using System.ComponentModel.DataAnnotations;

namespace MicroRabbit.Presentation.MVC.Models
{
    public class TransferViewModel
    {
        [Display(Name = "From account")]
        [Range(1, int.MaxValue, ErrorMessage = "Choose a source account.")]
        public int FromAccount { get; set; }

        [Display(Name = "To account")]
        [Range(1, int.MaxValue, ErrorMessage = "Choose a destination account.")]
        public int ToAccount { get; set; }

        [Display(Name = "Amount")]
        [Required(ErrorMessage = "Enter an amount.")]
        [Range(typeof(decimal), "0.01", "9999999999999999.99", ErrorMessage = "Amount must be greater than zero.")]
        public decimal? TransferAmount { get; set; }
    }
}
