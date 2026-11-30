using System.ComponentModel.DataAnnotations;

namespace CarRental.ViewModels
{
    public class CsutomerRentalsReportVM
    {
        public int? ID { get; set; } //This is based on the customerID

        [Display(Name = "Customer")]
        [DisplayFormat(NullDisplayText = "No Custmer Given")] //IDK if this is neccesry
        public string? Customer { get; set; }

        [Display(Name = "Average Daily Rate")]
        public int? AVG_Daily_Rate { get; set; }

        [Display(Name = "Total Extra Fees")]
        [DataType(DataType.Currency)]
        public double? Total_Extra_Fees { get; set; }

        [Display(Name = "Maximum Fee Charged")]
        [DataType(DataType.Currency)]
        public double? Maximum_Fee_Charged { get; set; }
    }
}
