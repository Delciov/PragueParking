using DataAccessLayer.enums;
using ParkingGarageApp.Interfaces;
using System.Collections.Generic;
using System;
using System.Linq;

namespace ParkingGarageApp.Models
{
    // This class represents the entire garage and holds the main logic
    public class ParkingGarage
    {
        // A constant for the size of one standard spot (1 car)
        private const int StandardSpotSize = 100;

        public List<ParkingSpot> Spots { get; private set; }
        public int TotalSpots { get; private set; }

        // These hold the settings loaded from the config file
        private Dictionary<VehicleType, decimal> _pricing;
        private readonly Dictionary<VehicleType, int> _vehicleSizes;

        public ParkingGarage(
            int totalSpots,
            Dictionary<VehicleType, int> vehicleSizes,
            Dictionary<VehicleType, decimal> pricing)
        {
            TotalSpots = totalSpots;
            _vehicleSizes = vehicleSizes; // Store the loaded settings
            _pricing = pricing;

            // Create all the parking spots
            Spots = new List<ParkingSpot>();
            for (int i = 1; i <= totalSpots; i++)
            {
                // Give each spot its ID, the standard size, and the vehicle size map
                Spots.Add(new ParkingSpot(i, StandardSpotSize, _vehicleSizes));
            }
        }

        // Finds the first available spot that can fit the vehicle
        public ParkingSpot? FindAvailableSpot(IVehicle vehicle)
        {
            return Spots.FirstOrDefault(spot => spot.CanPark(vehicle));
        }

        // Parks a vehicle
        public int ParkVehicle(IVehicle vehicle)
        {
            // First, check if this vehicle is already parked
            bool alreadyParked = Spots.Any(s => s.OccupiedVehicles.Any(v => v.LicensePlate == vehicle.LicensePlate));
            if (alreadyParked)
            {
                // Throw an error to be caught by Program.cs
                throw new InvalidOperationException($"A vehicle with license plate '{vehicle.LicensePlate}' is already parked.");
            }

            var spot = FindAvailableSpot(vehicle);
            if (spot != null)
            {
                spot.ParkVehicle(vehicle);
                return spot.SpotId; // Return the spot number
            }

            // If no spot is found, throw an error
            throw new InvalidOperationException("The garage is full for this vehicle type.");
        }

        // Removes a vehicle and calculates the fee
        public decimal RemoveVehicle(string licensePlate)
        {
            // Find the spot containing this vehicle
            foreach (var spot in Spots)
            {
                var vehicle = spot.OccupiedVehicles.FirstOrDefault(v =>
                    v.LicensePlate.Equals(licensePlate, StringComparison.OrdinalIgnoreCase)); // Case-insensitive search

                if (vehicle != null)
                {
                    // Calculate duration and fee *before* removing
                    TimeSpan duration = DateTime.Now - vehicle.EntryTime;
                    decimal fee = CalculateParkingFee(vehicle.Type, duration);

                    spot.RemoveVehicle(vehicle);
                    return fee;
                }
            }

            // If vehicle not found, throw an error
            throw new KeyNotFoundException($"Vehicle with license plate '{licensePlate}' was not found.");
        }

        // Called by Program.cs to update prices from 'pricing.txt'
        public void UpdatePricing(Dictionary<VehicleType, decimal> newPricing)
        {
            _pricing = newPricing;
        }

        // The central logic for calculating all fees
        private decimal CalculateParkingFee(VehicleType type, TimeSpan duration)
        {
            // First 10 minutes are free
            if (duration.TotalMinutes <= 10)
            {
                return 0;
            }

            // Find the hourly rate from our loaded price list
            if (!_pricing.TryGetValue(type, out decimal hourlyRate))
            {
                throw new Exception($"Price is missing for vehicle type {type} in the price list.");
            }

            // 'Ceiling' rounds up to the next full hour
            int hours = (int)Math.Ceiling(duration.TotalHours);
            return hours * hourlyRate;
        }
    }
}