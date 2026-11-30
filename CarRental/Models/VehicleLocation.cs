namespace CarRental.Models
{
    public class VehicleLocation
    {
        public int VehicleID { get; set; }
        public Vehicle? Vehicle { get; set; }

        public int LocationID { get; set; }
        public Location? Location { get; set; }
    }
}
