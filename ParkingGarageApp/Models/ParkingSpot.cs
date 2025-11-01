using DataAccessLayer.enums;
using ParkingGarageApp.Interfaces;
using System.Collections.Generic;
using System.Linq;

namespace ParkingGarageApp.Models
{
    // Represents a single parking spot
    public class ParkingSpot
    {
        public int SpotId { get; private set; }
        public int Capacity { get; private set; } // Total size of the spot (e.g., 100)
        public List<IVehicle> OccupiedVehicles { get; private set; }

        // A reference to the size map from the config file
        private readonly Dictionary<VehicleType, int> _vehicleSizes;

        // A calculated property that sums the sizes of all parked vehicles
        public int CurrentSize => OccupiedVehicles.Any()
            ? OccupiedVehicles.Sum(v => _vehicleSizes[v.Type])
            : 0;

        // A spot is occupied if its size is greater than 0
        public bool IsOccupied => CurrentSize > 0;

        public ParkingSpot(int spotId, int capacity, Dictionary<VehicleType, int> vehicleSizes)
        {
            SpotId = spotId;
            Capacity = capacity;
            _vehicleSizes = vehicleSizes; // Store the size map
            OccupiedVehicles = new List<IVehicle>();
        }

        // Checks if a new vehicle can fit in this spot
        public bool CanPark(IVehicle vehicle)
        {
            if (!_vehicleSizes.TryGetValue(vehicle.Type, out int vehicleSize))
            {
                return false; // Can't park a vehicle with an unknown size
            }
            // Check if the current size + new vehicle's size is within capacity
            return CurrentSize + vehicleSize <= Capacity;
        }

        // Adds a vehicle to the spot (assumes CanPark was already checked)
        public void ParkVehicle(IVehicle vehicle)
        {
            OccupiedVehicles.Add(vehicle);
        }

        // Removes a vehicle from the spot
        public void RemoveVehicle(IVehicle vehicle) => OccupiedVehicles.Remove(vehicle);
    }
}