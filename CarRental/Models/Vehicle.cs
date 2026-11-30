using System.ComponentModel.DataAnnotations;

namespace CarRental.Models
{
    public class Vehicle : Auditable
    {
        #region Summary Properties

        [Display(Name = "Vehicle")]
        public string Summary => Year + " " + Make + " " + Model;

        [Display(Name = "Vehicle")]
        public string LicensePlateSummary => Summary + " (" + LicensePlate + ")";

        #endregion

        [Key]
        public int ID { get; set; }

        [Required(ErrorMessage = "You cannot leave the make blank.")]
        [StringLength(50, ErrorMessage = "Make cannot be more than 50 characters long.")]
        public string Make { get; set; } = "";

        [Required(ErrorMessage = "You cannot leave the model blank.")]
        [StringLength(50, ErrorMessage = "Model cannot be more than 50 characters long.")]
        public string Model { get; set; } = "";

        [Required(ErrorMessage = "Year is required.")]
        [Range(2021, 2027, ErrorMessage = "Year must be between 2021 and 2027.")]
        public int Year { get; set; }

        [Display(Name = "License Plate")]
        [Required(ErrorMessage = "License plate is required.")]
        [StringLength(8, ErrorMessage = "License plate cannot be more than 8 characters long.")]
        public string LicensePlate { get; set; } = "";

        [Display(Name = "Daily Rate")]
        [Required(ErrorMessage = "Daily rate is required.")]
        [Range(25.0, 500.0, ErrorMessage = "Daily rate must be between $25 and $500.")]
        [DataType(DataType.Currency)]
        public double DailyRate { get; set; }

        [Display(Name = "Locations")]
        public ICollection<VehicleLocation> VehicleLocations { get; set; } = new HashSet<VehicleLocation>();

        [Display(Name = "Rentals")]
        public ICollection<RentalVehicle> RentalVehicles { get; set; } = new HashSet<RentalVehicle>();

        // Foreign Key
        [Display(Name = "Vehicle Category")]
        public int? VehicleCategoryID { get; set; }
        
        public VehicleCategory? VehicleCategory { get; set; }
    }
}
