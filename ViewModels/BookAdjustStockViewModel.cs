using System.ComponentModel.DataAnnotations;

namespace SecureBookstore.Mvc.ViewModels
{
    public class BookAdjustStockViewModel
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public int CurrentStock { get; set; }

        [Required(ErrorMessage = "Stock adjustment value is required.")]
        [Display(Name = "Adjustment Amount (can be positive or negative)")]
        public int Adjustment { get; set; }

        public byte[]? RowVersion { get; set; }
    }
}
