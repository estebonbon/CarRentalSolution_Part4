using System.ComponentModel.DataAnnotations;

namespace CarRental.Models
{
    public class Location
    {
        #region Summary Properties

        [Display(Name = "Phone")]
        public string PhoneFormatted
        {
            get
            {
                if (!string.IsNullOrEmpty(Phone) && Phone.Length == 10 && Phone.All(char.IsDigit))
                {
                    return "(" + Phone.Substring(0, 3) + ") "
                        + Phone.Substring(3, 3) + "-" + Phone[6..];
                }

                return Phone;
            }
        }

        #endregion

        [Key]
        public int ID { get; set; }

        [Display(Name = "Location")]
        [Required(ErrorMessage = "You cannot leave the location name blank.")]
        [StringLength(50, ErrorMessage = "Location name cannot be more than 50 characters long.")]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "You cannot leave the address blank.")]
        [StringLength(100, ErrorMessage = "Address cannot be more than 100 characters long.")]
        public string Address { get; set; } = "";

        [Required(ErrorMessage = "You cannot leave the city blank.")]
        [StringLength(50, ErrorMessage = "City cannot be more than 50 characters long.")]
        public string City { get; set; } = "";

        [Display(Name = "Postal Code")]
        [Required(ErrorMessage = "Postal code is required.")]
        [RegularExpression(@"^[A-Za-z]\d[A-Za-z] ?\d[A-Za-z]\d$", ErrorMessage = "Enter a valid Canadian postal code, e.g. L2G 3L7.")]
        [StringLength(7, ErrorMessage = "Postal code cannot be more than 7 characters long.")]
        public string PostalCode { get; set; } = "";

        [Required(ErrorMessage = "Phone number is required.")]
        [RegularExpression(@"^\d{10}$", ErrorMessage = "Enter a valid 10-digit phone number.")]
        [DataType(DataType.PhoneNumber)]
        [StringLength(10)]
        public string Phone { get; set; } = "";

        public ICollection<Reservation> Reservations { get; set; } = new HashSet<Reservation>();

        [Display(Name = "Vehicles")]
        public ICollection<VehicleLocation> VehicleLocations { get; set; } = new HashSet<VehicleLocation>();
    }
}
