using System.ComponentModel.DataAnnotations;

namespace CarRental.Models
{
    public class RentalVehicle
    {
        [Required(ErrorMessage = "You must select a rental.")]
        [Display(Name = "Rental")]
        public int RentalID { get; set; }
        public Rental? Rental { get; set; }

        [Required(ErrorMessage = "You must select a vehicle.")]
        [Display(Name = "Vehicle")]
        public int VehicleID { get; set; }
        public Vehicle? Vehicle { get; set; }
    }
}
