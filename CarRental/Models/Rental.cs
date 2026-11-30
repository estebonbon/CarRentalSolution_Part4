using System.ComponentModel.DataAnnotations;

namespace CarRental.Models
{
    public class Rental
    {
        [Key]
        public int ID { get; set; }

        [Display(Name = "Rental #")]
        [Required(ErrorMessage = "Rental number is required.")]
        [StringLength(20, ErrorMessage = "Rental number cannot be more than 20 characters long.")]
        public string RentalNumber { get; set; } = "";

        [Display(Name = "Pickup Date")]
        [Required(ErrorMessage = "Pickup date is required.")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime PickupDate { get; set; }

        [Display(Name = "Return Date")]
        [DataType(DataType.Date)]
        [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
        public DateTime? ReturnDate { get; set; }

        [Required(ErrorMessage = "You must select a customer.")]
        [Display(Name = "Customer")]
        public int CustomerID { get; set; }

        public Customer? Customer { get; set; }

        [Display(Name = "Employee")]
        public int? EmployeeID { get; set; }

        public Employee? Employee { get; set; }

        [Display(Name = "Vehicles")]
        public ICollection<RentalVehicle> RentalVehicles { get; set; } = new HashSet<RentalVehicle>();
    }
}
