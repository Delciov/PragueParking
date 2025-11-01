using DataAccessLayer.enums;
using ParkingGarageApp.Interfaces;

namespace ParkingGarageApp.Models
{
    // An abstract base class for all vehicles
    // It implements IVehicle
    public abstract class Vehicle : IVehicle
    {
        // Public properties from the interface
        public string LicensePlate { get; private set; }
        public VehicleType Type { get; private set; }
        public DateTime EntryTime { get; protected set; }

        // The constructor is "protected", meaning only child classes (like Car, MC) can call it
        protected Vehicle(string licensePlate, VehicleType type, DateTime? entryTime = null)
        {
            LicensePlate = licensePlate.ToUpperInvariant(); // Store all plates as uppercase
            Type = type;
            // If entryTime isn't provided (like for a new vehicle), set it to 'now'
            EntryTime = entryTime ?? DateTime.Now;
        }
    }
}