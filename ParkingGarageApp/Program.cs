using Spectre.Console;
using ParkingGarageApp.Models;
using DataAccessLayer.enums;
using ParkingGarageApp.Interfaces;
using DataAccessLayer;
using System.Linq;
using System.Collections.Generic;
using System;
using System.Text; // Required for StringBuilder

namespace ParkingGarageApp
{
    class Program
    {
        static async Task Main()
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            Config config;
            ParkingGarage garage;
            try
            {
                config = await MyFiles.ReadJsonAsync<Config>("config.json");
                garage = new ParkingGarage(
                    config.TotalSpots,
                    config.VehicleSizes,
                    config.Pricing
                );
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]Fatal Error:[/] Could not read 'config.json'. Application cannot start.");
                AnsiConsole.MarkupLine($"[red]Details:[/] {ex.Message}");
                return;
            }

            async Task SaveStateAsync(ParkingGarage garageToSave)
            {
                var dataToSave = garageToSave.Spots.Select(s => new ParkingSpotData(
                    s.SpotId,
                    s.Capacity,
                    s.OccupiedVehicles.Select(v => new VehicleData(v.LicensePlate, v.Type, v.EntryTime)).ToList()
                )).ToList();
                await MyFiles.SaveJsonAsync("parkingData.json", dataToSave);
            }

            try
            {
                var savedData = await MyFiles.ReadJsonAsync<List<ParkingSpotData>>("parkingData.json");
                if (!savedData.Any())
                {
                    throw new Exception("Save file is empty.");
                }

                foreach (var data in savedData)
                {
                    var spot = garage.Spots.FirstOrDefault(s => s.SpotId == data.SpotId);
                    if (spot != null)
                    {
                        var vehicles = data.OccupiedVehicles.Select<VehicleData, IVehicle>(v =>
                            v.Type == VehicleType.Car ? new Car(v.LicensePlate, v.EntryTime) :
                            v.Type == VehicleType.MC ? new MC(v.LicensePlate, v.EntryTime) :
                            throw new NotSupportedException($"Unknown vehicle type: {v.Type}")
                        );
                        spot.OccupiedVehicles.AddRange(vehicles);
                    }
                }
                AnsiConsole.MarkupLine("[green]Successfully loaded saved parking data.[/]");
            }
            catch (FileNotFoundException)
            {
                AnsiConsole.MarkupLine("[yellow]No save file found. Seeding garage with 20 sample vehicles...[/]");
                SeedGarage(garage);
                await SaveStateAsync(garage);
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[yellow]Warning:[/] Could not load 'parkingData.json': {ex.Message}");
                AnsiConsole.MarkupLine("Press any key to continue with an empty garage...");
                Console.ReadKey();
            }

            // --- Main Menu Loop ---
            while (true)
            {
                AnsiConsole.Clear();

                AnsiConsole.Write(new FigletText("Prague Parking").Centered().Color(Color.Yellow));
                AnsiConsole.WriteLine();

                // --- NEW: Call the compact map function ---
                // This will display the 10x10 grid first
                DisplayCompactMap(garage);
                // ------------------------------------------

                // The detailed map is still displayed after the compact one
                DisplayParkingMap(garage);

                var choice = AnsiConsole.Prompt(
                    new SelectionPrompt<string>()
                        .Title("[bold blue]Main Menu[/]")
                        .AddChoices(
                            "🅿️  Park Vehicle",
                            "🚗  Remove Vehicle",
                            "🚚  Move Vehicle",  // <-- NEW MENU OPTION
                            "🔄  Reload Pricing",
                            "❌  Exit"
                        ));

                switch (choice)
                {
                    case "🅿️  Park Vehicle":
                        try
                        {
                            var type = AnsiConsole.Prompt(new SelectionPrompt<VehicleType>().Title("Vehicle Type").AddChoices(Enum.GetValues<VehicleType>()));
                            var license = AnsiConsole.Ask<string>("License Plate:").ToUpperInvariant();

                            if (string.IsNullOrWhiteSpace(license) || license.Length > 10)
                            {
                                throw new Exception("Invalid license plate.");
                            }

                            IVehicle vehicle = type == VehicleType.Car ? new Car(license) : new MC(license);
                            int spotId = garage.ParkVehicle(vehicle);

                            AnsiConsole.MarkupLine($"[green]Vehicle {vehicle.LicensePlate} parked at spot {spotId}.[/]");
                            await SaveStateAsync(garage);
                        }
                        catch (Exception ex)
                        {
                            AnsiConsole.MarkupLine($"[red]Could not park vehicle:[/] {ex.Message}");
                        }
                        AnsiConsole.MarkupLine("\nPress any key to continue...");
                        Console.ReadKey();
                        break;

                    case "🚗  Remove Vehicle":
                        try
                        {
                            var removeLicense = AnsiConsole.Ask<string>("License Plate:").ToUpperInvariant();
                            var fee = garage.RemoveVehicle(removeLicense);

                            AnsiConsole.MarkupLine($"[green]Fee for {removeLicense}: {fee:F2} CZK[/]");
                            await SaveStateAsync(garage);
                        }
                        catch (Exception ex)
                        {
                            AnsiConsole.MarkupLine($"[red]Could not remove vehicle:[/] {ex.Message}");
                        }
                        AnsiConsole.MarkupLine("\nPress any key to continue...");
                        Console.ReadKey();
                        break;

                    // --- NEW CASE FOR MOVING VEHICLE ---
                    case "🚚  Move Vehicle":
                        try
                        {
                            // 1. Ask the user for the license plate and new spot
                            var license = AnsiConsole.Ask<string>("License Plate to move:").ToUpperInvariant();
                            var newSpotId = AnsiConsole.Ask<int>("New Spot ID:");

                            // 2. Call the new method in the ParkingGarage class
                            garage.MoveVehicle(license, newSpotId); // This line can throw errors

                            AnsiConsole.MarkupLine($"[green]Vehicle {license} successfully moved to spot {newSpotId}.[/]");
                            await SaveStateAsync(garage); // Save the new state
                        }
                        catch (Exception ex)
                        {
                            // Catch any errors from MoveVehicle (e.g., "Not found", "Doesn't fit")
                            AnsiConsole.MarkupLine($"[red]Could not move vehicle:[/] {ex.Message}");
                        }
                        AnsiConsole.MarkupLine("\nPress any key to continue...");
                        Console.ReadKey();
                        break;
                    // --- END OF NEW CASE ---

                    case "🔄  Reload Pricing":
                        try
                        {
                            var newPricing = await MyFiles.ReadPricingAsync("pricing.txt");
                            garage.UpdatePricing(newPricing);
                            AnsiConsole.MarkupLine("[green]Price list has been reloaded from 'pricing.txt'.[/]");
                        }
                        catch (Exception ex)
                        {
                            AnsiConsole.MarkupLine($"[red]Could not reload price list:[/] {ex.Message}");
                        }
                        AnsiConsole.MarkupLine("\nPress any key to continue...");
                        Console.ReadKey();
                        break;

                    case "❌  Exit":
                        AnsiConsole.MarkupLine("[yellow]Saving and exiting...[/]");
                        await SaveStateAsync(garage);
                        return;
                }
            }
        } // --- 'Main' method ends here ---

        // --- NEW METHOD WITH COMMENTS ---
        /// <summary>
        /// Displays a compact 10x10 grid overview of the garage.
        /// Fulfills the "summary" or "at-a-glance" view requirement.
        /// </summary>
        static void DisplayCompactMap(ParkingGarage garage)
        {
            AnsiConsole.MarkupLine("[bold blue]Compact Garage View (· = Available, M = Partial, F = Full):[/]");

            // Assume 10 spots per row for a 100-spot garage.
            // This makes a 10x10 grid.
            const int spotsPerRow = 10;

            // Use a StringBuilder for efficient string building in a loop
            var sb = new StringBuilder();

            // Loop through all 100 spots
            for (int i = 0; i < garage.Spots.Count; i++)
            {
                var spot = garage.Spots[i];

                // Check the status of the spot based on its size
                if (spot.CurrentSize == 0)
                {
                    // Available
                    sb.Append("[green]·[/]"); // '·' is a middle dot
                }
                else if (spot.CurrentSize < spot.Capacity)
                {
                    // Partially Occupied (e.g., 1 MC)
                    sb.Append("[yellow]M[/]");
                }
                else
                {
                    // Full (e.g., 1 Car or 2 MCs)
                    sb.Append("[red]F[/]");
                }

                sb.Append("  "); // Add spacing between spots for readability

                // If we've reached the end of a row (e.g., at spot 10, 20, 30...)
                if ((i + 1) % spotsPerRow == 0)
                {
                    sb.AppendLine(); // ...add a new line to start the next row.
                }
            }

            // Print the completed string to the console
            AnsiConsole.Markup(sb.ToString());
            AnsiConsole.WriteLine(); // Add extra space before the detailed table
        }
        // --- END OF NEW METHOD ---

        /// <summary>
        /// Displays the detailed table of the parking garage status.
        /// </summary>
        static void DisplayParkingMap(ParkingGarage garage)
        {
            var table = new Table().Border(TableBorder.Rounded).Expand();
            table.AddColumn("Spot [bold]ID[/]");
            table.AddColumn("[bold]Status[/]");
            table.AddColumn("[bold]Occupancy (Size)[/]");
            table.AddColumn("[bold]Parked Vehicles (License Plate)[/]");

            foreach (var spot in garage.Spots)
            {
                string status;
                int currentSize = spot.CurrentSize;
                int capacity = spot.Capacity;

                if (currentSize == 0)
                {
                    status = "[green]Available[/]";
                }
                else if (currentSize < capacity)
                {
                    status = "[yellow]Partially Occupied[/]";
                }
                else
                {
                    status = "[red]Full[/]";
                }

                var vehicles = spot.OccupiedVehicles.Any()
                    ? string.Join(", ", spot.OccupiedVehicles.Select(v => $"{v.LicensePlate} ([dim]{v.Type}[/])"))
                    : "[grey]Empty[/]";

                table.AddRow(spot.SpotId.ToString(), status, $"[bold]{currentSize}/{capacity}[/]", vehicles);
            }

            AnsiConsole.Write(table);

            int totalCapacity = garage.Spots.Sum(s => s.Capacity);
            int totalOccupiedSize = garage.Spots.Sum(s => s.CurrentSize);
            int availableCapacity = totalCapacity - totalOccupiedSize;

            AnsiConsole.MarkupLine($"\n[bold]Total Available Capacity:[/] {availableCapacity} units ({totalOccupiedSize} / {totalCapacity} occupied)");
        }

        static void SeedGarage(ParkingGarage garage)
        {
            var random = new Random();
            try
            {
                for (int i = 1; i <= 10; i++)
                {
                    var entryTime = DateTime.Now.AddHours(-random.Next(1, 24)).AddMinutes(-random.Next(0, 59));
                    garage.ParkVehicle(new Car($"CAR-{i:D3}", entryTime));
                }

                for (int i = 1; i <= 10; i++)
                {
                    var entryTime = DateTime.Now.AddHours(-random.Next(1, 24)).AddMinutes(-random.Next(0, 59));
                    garage.ParkVehicle(new MC($"MC-{i:D3}", entryTime));
                }
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLine($"[red]Error while seeding data: {ex.Message}[/]");
            }
        }
    }

    // --- Record Definitions ---
    public record Config(int TotalSpots, Dictionary<VehicleType, int> VehicleSizes, Dictionary<VehicleType, decimal> Pricing);
    public record ParkingSpotData(int SpotId, int Capacity, List<VehicleData> OccupiedVehicles);
    public record VehicleData(string LicensePlate, VehicleType Type, DateTime EntryTime);

}