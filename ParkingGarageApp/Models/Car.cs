using DataAccessLayer.enums;

namespace ParkingGarageApp.Models
{
    // Car inherits from Vehicle
    public class Car : Vehicle
    {
        // The Car constructor just calls the base (Vehicle) constructor
        // and tells it that the type is 'Car'
        public Car(string licensePlate, DateTime? entryTime = null)
            : base(licensePlate, VehicleType.Car, entryTime) { }
    }
}