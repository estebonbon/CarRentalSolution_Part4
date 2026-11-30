using System.ComponentModel.DataAnnotations;

namespace CarRental.ViewModels
{
    public class CustomerRentalsReportVM
    {
        public int? ID { get; set; } //This is based on the customerID

        [Display(Name = "Customer")]
        [DisplayFormat(NullDisplayText = "No Custmer Given")] //IDK if this is neccesry
        public string? Customer { get; set; }

        [Display(Name = "Average Daily Rate")]
        [DataType(DataType.Currency)]
        public double? AVG_Daily_Rate { get; set; }

        [Display(Name = "Highest Daily Rate")]
        [DataType(DataType.Currency)]
        public double? Highest_Daily_Rate { get; set; }

        [Display(Name = "Lowest Daily Rate")]
        [DataType(DataType.Currency)]
        public double? Lowest_Daily_Rate { get; set; }

        [Display(Name = "Total Number of Rentals")]
        public int TotalRentals { get; set; } //can be nullable

        [Display(Name = "Different Vehicles")]
        public int DiffentVehicles { get; set; } //can be nullable
    }
}
