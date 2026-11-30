using System.ComponentModel.DataAnnotations;

namespace CarRental.Models
{
    public class CustomerDocument : UploadedFile
    {
        [StringLength(500, ErrorMessage = "The description cannot be more than 500 characters.")]
        [DataType(DataType.MultilineText)]
        public string? Description { get; set; }

        [Display(Name = "Customer")]
        public int CustomerID { get; set; }

        public Customer? Customer { get; set; }
    }
}
