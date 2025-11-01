using DataAccessLayer.enums;

namespace ParkingGarageApp.Models
{
    // MC inherits from Vehicle
    public class MC : Vehicle
    {
        // The MC constructor just calls the base (Vehicle) constructor
        // and tells it that the type is 'MC'
        public MC(string licensePlate, DateTime? entryTime = null)
            : base(licensePlate, VehicleType.MC, entryTime) { }
    }
}