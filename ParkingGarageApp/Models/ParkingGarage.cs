using DataAccessLayer.enums;
using ParkingGarageApp.Interfaces;
using System.Collections.Generic;
using System;
using System.Linq;

namespace ParkingGarageApp.Models
{
    public class ParkingGarage
    {
        private const int StandardSpotSize = 100;

        public List<ParkingSpot> Spots { get; private set; }
        public int TotalSpots { get; private set; }

        private Dictionary<VehicleType, decimal> _pricing;
        private readonly Dictionary<VehicleType, int> _vehicleSizes;

        public ParkingGarage(
            int totalSpots,
            Dictionary<VehicleType, int> vehicleSizes,
            Dictionary<VehicleType, decimal> pricing)
        {
            TotalSpots = totalSpots;
            _vehicleSizes = vehicleSizes;
            _pricing = pricing;

            Spots = new List<ParkingSpot>();
            for (int i = 1; i <= totalSpots; i++)
            {
                Spots.Add(new ParkingSpot(i, StandardSpotSize, _vehicleSizes));
            }
        }

        public ParkingSpot? FindAvailableSpot(IVehicle vehicle)
        {
            return Spots.FirstOrDefault(spot => spot.CanPark(vehicle));
        }

        public int ParkVehicle(IVehicle vehicle)
        {
            bool alreadyParked = Spots.Any(s => s.OccupiedVehicles.Any(v => v.LicensePlate == vehicle.LicensePlate));
            if (alreadyParked)
            {
                throw new InvalidOperationException($"A vehicle with license plate '{vehicle.LicensePlate}' is already parked.");
            }

            var spot = FindAvailableSpot(vehicle);
            if (spot != null)
            {
                spot.ParkVehicle(vehicle);
                return spot.SpotId;
            }

            throw new InvalidOperationException("The garage is full for this vehicle type.");
        }

        public decimal RemoveVehicle(string licensePlate)
        {
            foreach (var spot in Spots)
            {
                var vehicle = spot.OccupiedVehicles.FirstOrDefault(v =>
                    v.LicensePlate.Equals(licensePlate, StringComparison.OrdinalIgnoreCase));

                if (vehicle != null)
                {
                    TimeSpan duration = DateTime.Now - vehicle.EntryTime;
                    decimal fee = CalculateParkingFee(vehicle.Type, duration);

                    spot.RemoveVehicle(vehicle);
                    return fee;
                }
            }

            throw new KeyNotFoundException($"Vehicle with license plate '{licensePlate}' was not found.");
        }

        public void UpdatePricing(Dictionary<VehicleType, decimal> newPricing)
        {
            _pricing = newPricing;
        }

        private decimal CalculateParkingFee(VehicleType type, TimeSpan duration)
        {
            if (duration.TotalMinutes <= 10)
            {
                return 0;
            }

            if (!_pricing.TryGetValue(type, out decimal hourlyRate))
            {
                throw new Exception($"Price is missing for vehicle type {type} in the price list.");
            }

            int hours = (int)Math.Ceiling(duration.TotalHours);
            return hours * hourlyRate;
        }

        // --- NEW METHOD WITH COMMENTS ---
        /// <summary>
        /// Moves a vehicle from its current spot to a new spot.
        /// Throws exceptions if the move is invalid.
        /// </summary>
        /// <param name="licensePlate">The license plate of the vehicle to move.</param>
        /// <param name="newSpotId">The ID of the destination spot.</param>
        public void MoveVehicle(string licensePlate, int newSpotId)
        {
            // 1. Find the vehicle and its current spot
            IVehicle? vehicleToMove = null;
            ParkingSpot? currentSpot = null;

            // Loop through all spots to find the vehicle
            foreach (var spot in Spots)
            {
                vehicleToMove = spot.OccupiedVehicles.FirstOrDefault(v =>
                    v.LicensePlate.Equals(licensePlate, StringComparison.OrdinalIgnoreCase));

                // If we found the vehicle...
                if (vehicleToMove != null)
                {
                    currentSpot = spot; // ...save its current spot...
                    break; // ...and stop looping.
                }
            }

            // 2. Check if vehicle was found
            if (vehicleToMove == null || currentSpot == null)
            {
                throw new KeyNotFoundException($"Vehicle with license plate '{licensePlate}' was not found.");
            }

            // 3. Find the new spot
            var newSpot = Spots.FirstOrDefault(s => s.SpotId == newSpotId);
            if (newSpot == null)
            {
                throw new ArgumentException($"Parking spot {newSpotId} does not exist.");
            }

            // 4. Check if it's the same spot
            if (currentSpot.SpotId == newSpot.SpotId)
            {
                throw new InvalidOperationException("Vehicle is already in that spot.");
            }

            // 5. Check if the vehicle can fit in the new spot
            // We re-use the CanPark logic from the ParkingSpot class
            if (!newSpot.CanPark(vehicleToMove))
            {
                throw new InvalidOperationException($"Vehicle does not fit in spot {newSpotId}. Spot is full.");
            }

            // 6. Perform the move: Remove from old spot, add to new spot.
            currentSpot.RemoveVehicle(vehicleToMove);
            newSpot.ParkVehicle(vehicleToMove);
        }
        // --- END OF NEW METHOD ---
    }
}