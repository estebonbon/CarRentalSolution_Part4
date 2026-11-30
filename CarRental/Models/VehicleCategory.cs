using System.ComponentModel.DataAnnotations;

namespace CarRental.Models
{
    public class VehicleCategory
    {
        public int ID { get; set; }

        [Display(Name = "Vehicle Category")]
        [StringLength(50, ErrorMessage = "Category name cannot exceed 50 characters.")]
        public string Name { get; set; }

        //Navigation Property
        public ICollection<Vehicle> Vehicles { get; set; } = new HashSet<Vehicle>();
    }
}
