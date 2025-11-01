using DataAccessLayer.enums; // Use the enum from our other project

namespace ParkingGarageApp.Interfaces
{
    // An interface defines a "contract"
    // Any class that implements IVehicle MUST have these properties
    public interface IVehicle
    {
        string LicensePlate { get; }
        VehicleType Type { get; }
        DateTime EntryTime { get; }
    }
}