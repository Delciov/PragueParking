using Microsoft.VisualStudio.TestTools.UnitTesting;
using ParkingGarageApp.Models; // Reference the main project
using DataAccessLayer.enums;   // Reference the data layer project
using System.Collections.Generic;
using System;


// We create an 'alias' named 'Garage' that points directly to the class
using Garage = ParkingGarageApp.Models.ParkingGarage;

namespace ParkingGarage.Tests
{
    [TestClass]
    public class ParkingGarageTests
    {
        // A private helper method to create a standard setup for tests
        private Garage CreateTestGarage(int totalSpots)
        {
            // Define sample sizes for testing
            var vehicleSizes = new Dictionary<VehicleType, int>
            {
                { VehicleType.Car, 100 },
                { VehicleType.MC, 50 }
            };

            // Define sample pricing for testing
            var pricing = new Dictionary<VehicleType, decimal>
            {
                { VehicleType.Car, 20 },
                { VehicleType.MC, 10 }
            };

            // Use the 'Garage' alias to create a new instance
            return new Garage(totalSpots, vehicleSizes, pricing);
        }

        // --- TEST 1 ---
        // Tests that the first 10 minutes are free.
        [TestMethod]
        public void RemoveVehicle_ParkedFor9Minutes_FeeIsZero()
        {
            // Arrange (Set up the test)
            var garage = CreateTestGarage(10);
            string licensePlate = "TEST-001";

            // Create a car that was parked 9 minutes ago
            var entryTime = DateTime.Now.AddMinutes(-9);
            var car = new Car(licensePlate, entryTime);
            garage.ParkVehicle(car);

            // Act (Perform the action)
            decimal fee = garage.RemoveVehicle(licensePlate);

            // Assert (Check the result)
            // Verify that the fee is exactly 0
            Assert.AreEqual(0, fee);
        }

        // --- TEST 2 ---
        // Tests that two motorcycles can fit in 1 parking spot.
        [TestMethod]
        public void ParkVehicle_TwoMotorcycles_FitInOneSpot()
        {
            // Arrange (Set up the test)
            var garage = CreateTestGarage(1); // Create a garage with ONLY 1 spot
            var mc1 = new MC("MC-001");
            var mc2 = new MC("MC-002");

            // Act (Perform the action)
            garage.ParkVehicle(mc1);
            garage.ParkVehicle(mc2);

            // Assert (Check the result)
            var spot = garage.Spots[0]; // Get the one and only spot

            // Check 1: The spot should contain 2 vehicles
            Assert.AreEqual(2, spot.OccupiedVehicles.Count);
            // Check 2: The spot's total size should be 100 (50 + 50)
            Assert.AreEqual(100, spot.CurrentSize);
            // Check 3: The spot should be considered full
            Assert.IsTrue(spot.IsOccupied && spot.CurrentSize == spot.Capacity);
        }
    }
}