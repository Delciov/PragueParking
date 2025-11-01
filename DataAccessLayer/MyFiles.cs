using DataAccessLayer.enums;
using System.Text.Json;
using System.Globalization;
using System.IO; // <-- Import System.IO to see FileNotFoundException
using System;

namespace DataAccessLayer
{
    // A static class to handle all file reading and writing
    public class MyFiles
    {
        // A generic method to read any JSON file and convert it to an object
        public static async Task<T> ReadJsonAsync<T>(string filePath)
        {
            try
            {
                string json = await File.ReadAllTextAsync(filePath);
                return JsonSerializer.Deserialize<T>(json) ??
                       throw new InvalidOperationException("Deserializing JSON returned null.");
            }
            // --- THIS IS THE FIX ---
            // We must catch FileNotFoundException separately and re-throw it.
            // This allows Program.cs to catch this specific error and run the seeding logic.
            catch (FileNotFoundException)
            {
                // Re-throw the original exception
                throw;
            }
            // --- END OF FIX ---
            catch (Exception ex)
            {
                // Catch all *other* errors (like a corrupt JSON file)
                throw new InvalidOperationException($"Error reading {filePath}: {ex.Message}", ex);
            }
        }

        // A generic method to save any object to a JSON file
        public static async Task SaveJsonAsync<T>(string filePath, T data)
        {
            try
            {
                // Serialize with 'WriteIndented = true' to make the JSON human-readable
                string json = JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true });
                await File.WriteAllTextAsync(filePath, json);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Error saving to {filePath}: {ex.Message}", ex);
            }
        }

        // A specific method to read the 'pricing.txt' file
        public static async Task<Dictionary<VehicleType, decimal>> ReadPricingAsync(string filePath)
        {
            var pricing = new Dictionary<VehicleType, decimal>();
            var lines = await File.ReadAllLinesAsync(filePath);

            foreach (var line in lines)
            {
                // Skip empty lines or lines that are comments
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#")) continue;

                var parts = line.Split(',', StringSplitOptions.TrimEntries);

                // Use InvariantCulture to ensure '20.5' (with a dot) is read correctly
                if (parts.Length >= 2 &&
                    Enum.TryParse<VehicleType>(parts[0], true, out var vehicleType) &&
                    decimal.TryParse(parts[1], NumberStyles.Any, CultureInfo.InvariantCulture, out var rate))
                {
                    pricing[vehicleType] = rate;
                }
            }
            return pricing;
        }
    }
}