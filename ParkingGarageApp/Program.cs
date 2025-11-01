using Spectre.Console;
using ParkingGarageApp.Models;
using DataAccessLayer.enums;
using ParkingGarageApp.Interfaces;
using DataAccessLayer;
using System.Linq;
using System.Collections.Generic; // Added for Dictionary
using System; // Added for Exception, DateTime, etc.

// This file structure prevents the 'static Main' error.
namespace ParkingGarageApp
{
    // The Program class contains the main application logic
    class Program
    {
        // This is the 'Main' method the compiler looks for
        static async Task Main()
        {
            // FIX FOR EMOJI (??) PROBLEM: Force console to use UTF-8
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            // --- 1. Load configuration and create the garage ---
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
                return; // Exit the application
            }

            // --- Local helper function for saving (to avoid repeating code) ---
            async Task SaveStateAsync(ParkingGarage garageToSave)
            {
                var dataToSave = garageToSave.Spots.Select(s => new ParkingSpotData(
                    s.SpotId,
                    s.Capacity,
                    s.OccupiedVehicles.Select(v => new VehicleData(v.LicensePlate, v.Type, v.EntryTime)).ToList()
                )).ToList();
                await MyFiles.SaveJsonAsync("parkingData.json", dataToSave);
            }
            // -----------------------------------------------------------------

            // --- 2. Load existing parking data (if it exists) ---
            try
            {
                var savedData = await MyFiles.ReadJsonAsync<List<ParkingSpotData>>("parkingData.json");
                if (!savedData.Any())
                {
                    // Handle case where file exists but is empty (e.g., "[]")
                    throw new Exception("Save file is empty.");
                }

                // Re-populate the garage with saved data
                foreach (var data in savedData)
                {
                    var spot = garage.Spots.FirstOrDefault(s => s.SpotId == data.SpotId);
                    if (spot != null)
                    {
                        // Re-create the vehicle objects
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
                // This is the first time the program is run
                AnsiConsole.MarkupLine("[yellow]No save file found. Seeding garage with 20 sample vehicles...[/]");
                SeedGarage(garage);
                await SaveStateAsync(garage); // Save the new seeded data
            }
            catch (Exception ex)
            {
                // Other errors (e.g., file is empty)
                AnsiConsole.MarkupLine($"[yellow]Warning:[/] Could not load 'parkingData.json': {ex.Message}");
                AnsiConsole.MarkupLine("Press any key to continue with an empty garage...");
                Console.ReadKey();
            }

            // --- 3. Main Menu Loop ---
            while (true)
            {
                AnsiConsole.Clear();

                // Show the title
                AnsiConsole.Write(new FigletText("Prague Parking").Centered().Color(Color.Yellow));
                AnsiConsole.WriteLine();

                // Show the map
                DisplayParkingMap(garage);

                // Show the menu
                var choice = AnsiConsole.Prompt(
                    new SelectionPrompt<string>()
                        .Title("[bold blue]Main Menu[/]")
                        .AddChoices(
                            "🅿️  Park Vehicle",
                            "🚗  Remove Vehicle",
                            "🔄  Reload Pricing",
                            "❌  Exit"
                        ));

                // Handle the user's choice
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
                            int spotId = garage.ParkVehicle(vehicle); // This line can throw an error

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
                            var fee = garage.RemoveVehicle(removeLicense); // This line can throw an error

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
                        return; // Exit the 'while (true)' loop and end the program
                }
            }
        } // --- 'Main' method ends here ---

        /// <summary>
        /// Displays the parking map table using Spectre.Console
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
                    status = "[yellow]Partially Occupied[/]"; // e.g., one MC
                }
                else
                {
                    status = "[red]Full[/]"; // e.g., one Car or two MCs
                }

                // Get a list of license plates, or "Empty"
                var vehicles = spot.OccupiedVehicles.Any()
                    ? string.Join(", ", spot.OccupiedVehicles.Select(v => $"{v.LicensePlate} ([dim]{v.Type}[/])"))
                    : "[grey]Empty[/]";

                table.AddRow(spot.SpotId.ToString(), status, $"[bold]{currentSize}/{capacity}[/]", vehicles);
            }

            AnsiConsole.Write(table);

            // Calculate and display the total capacity summary
            int totalCapacity = garage.Spots.Sum(s => s.Capacity);
            int totalOccupiedSize = garage.Spots.Sum(s => s.CurrentSize);
            int availableCapacity = totalCapacity - totalOccupiedSize;

            AnsiConsole.MarkupLine($"\n[bold]Total Available Capacity:[/] {availableCapacity} units ({totalOccupiedSize} / {totalCapacity} occupied)");
        }

        /// <summary>
        /// Fills the garage with 20 sample vehicles (10 Car, 10 MC)
        /// Only runs if 'parkingData.json' is not found.
        /// </summary>
        static void SeedGarage(ParkingGarage garage)
        {
            var random = new Random();
            try
            {
                // Add 10 Cars
                for (int i = 1; i <= 10; i++)
                {
                    // Create a random past entry time (1-24 hours ago)
                    var entryTime = DateTime.Now.AddHours(-random.Next(1, 24)).AddMinutes(-random.Next(0, 59));
                    garage.ParkVehicle(new Car($"CAR-{i:D3}", entryTime));
                }

                // Add 10 MCs
                for (int i = 1; i <= 10; i++)
                {
                    var entryTime = DateTime.Now.AddHours(-random.Next(1, 24)).AddMinutes(-random.Next(0, 59));
                    garage.ParkVehicle(new MC($"MC-{i:D3}", entryTime));
                }
            }
            catch (Exception ex)
            {
                // This catch is just a safety net
                AnsiConsole.MarkupLine($"[red]Error while seeding data: {ex.Message}[/]");
            }
        }
    } // --- 'Program' CLASS ENDS HERE ---

    // --- Record Definitions ---
    // These MUST be OUTSIDE the 'Program' class
    // 'records' are a simple way to define data-holding classes
    public record Config(int TotalSpots, Dictionary<VehicleType, int> VehicleSizes, Dictionary<VehicleType, decimal> Pricing);
    public record ParkingSpotData(int SpotId, int Capacity, List<VehicleData> OccupiedVehicles);
    public record VehicleData(string LicensePlate, VehicleType Type, DateTime EntryTime);

} // --- 'ParkingGarageApp' NAMESPACE ENDS HERE ---