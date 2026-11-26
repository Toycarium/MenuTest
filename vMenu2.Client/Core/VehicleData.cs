using System;
using System.Collections.Generic;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;
using Newtonsoft.Json;

namespace vMenu2.Client.Core
{
    /// <summary>
    /// Handles parsing and structured caching of vehicle data from the JSON configuration.
    /// Automatically queries GTA V natives to determine vehicle make, class, and display names in English.
    /// </summary>
    public static class VehicleData
    {
        /// <summary>
        /// Internal wrapper representing the root structure of vehicles.json.
        /// </summary>
        private class VehicleConfigRoot
        {
            [JsonProperty("vehicles")]
            public List<string> Vehicles { get; set; } = new List<string>();
        }

        public class VehicleEntry
        {
            public string Name { get; set; }
            public string Brand { get; set; }
            public int ClassId { get; set; }

            /// <summary>
            /// Dynamically resolves the vehicle display name using native GTA V GXT label lookup.
            /// </summary>
            [JsonIgnore]
            public string DisplayName
            {
                get
                {
                    uint hash = (uint)GetHashKey(Name);

                    // Step 1: Retrieve the GXT label string defined in vehicles.meta (<gameName>)
                    string gxtLabel = GetDisplayNameFromVehicleModel(hash);
                    if (!string.IsNullOrEmpty(gxtLabel) && gxtLabel != "NULL" && gxtLabel != "CARNOTFOUND")
                    {
                        string labelText = GetLabelText(gxtLabel);
                        if (!string.IsNullOrEmpty(labelText) && labelText != "NULL")
                        {
                            return labelText;
                        }

                        // Fallback to the raw GXT label if text entry is not found
                        return gxtLabel;
                    }

                    // Final fallback to the model spawn name
                    return Name;
                }
            }

            /// <summary>
            /// Indicates whether the vehicle model is present in the game CD image / streaming pool.
            /// </summary>
            [JsonIgnore]
            public bool IsStreamed => IsModelInCdimage((uint)GetHashKey(Name));
        }

        public static List<VehicleEntry> Vehicles { get; private set; } = new List<VehicleEntry>();
        public static Dictionary<string, List<VehicleEntry>> VehiclesByBrand { get; private set; } = new Dictionary<string, List<VehicleEntry>>(StringComparer.OrdinalIgnoreCase);
        public static Dictionary<int, List<VehicleEntry>> VehiclesByClass { get; private set; } = new Dictionary<int, List<VehicleEntry>>();

        /// <summary>
        /// Reads vehicles.json, parses spawn names, and categorizes them via GTA V natives.
        /// </summary>
        public static void Load()
        {
            Vehicles.Clear();
            VehiclesByBrand.Clear();
            VehiclesByClass.Clear();

            string jsonPath = "config/vehicles.json";
            string jsonContent = LoadResourceFile(GetCurrentResourceName(), jsonPath);

            if (string.IsNullOrEmpty(jsonContent))
            {
                Debug.WriteLine($"[vMenu2] ERROR: Could not read {jsonPath}!");
                return;
            }

            try
            {
                List<string> modelNames = new List<string>();

                VehicleConfigRoot root = JsonConvert.DeserializeObject<VehicleConfigRoot>(jsonContent);
                if (root?.Vehicles != null && root.Vehicles.Count > 0)
                {
                    modelNames = root.Vehicles;
                }
                else
                {
                    modelNames = JsonConvert.DeserializeObject<List<string>>(jsonContent) ?? new List<string>();
                }

                foreach (string modelName in modelNames)
                {
                    if (string.IsNullOrWhiteSpace(modelName)) continue;

                    uint hash = (uint)GetHashKey(modelName);

                    // 1. Resolve Brand Name via native manufacturer label
                    string makeLabel = GetMakeNameFromVehicleModel(hash);
                    string brandText = GetLabelText(makeLabel);
                    string brand = "Custom";

                    if (!string.IsNullOrEmpty(brandText) && brandText != "NULL")
                    {
                        brand = brandText;
                    }
                    else if (!string.IsNullOrEmpty(makeLabel) && makeLabel != "NULL")
                    {
                        brand = makeLabel;
                    }

                    // 2. Resolve Vehicle Class ID (0 to 22)
                    int classId = GetVehicleClassFromName(hash);

                    VehicleEntry entry = new VehicleEntry
                    {
                        Name = modelName,
                        Brand = brand,
                        ClassId = classId
                    };

                    Vehicles.Add(entry);

                    // Group by Brand
                    if (!VehiclesByBrand.ContainsKey(entry.Brand))
                    {
                        VehiclesByBrand[entry.Brand] = new List<VehicleEntry>();
                    }
                    VehiclesByBrand[entry.Brand].Add(entry);

                    // Group by Class ID
                    if (!VehiclesByClass.ContainsKey(entry.ClassId))
                    {
                        VehiclesByClass[entry.ClassId] = new List<VehicleEntry>();
                    }
                    VehiclesByClass[entry.ClassId].Add(entry);
                }

                Debug.WriteLine($"[vMenu2] Successfully indexed {Vehicles.Count} vehicles across {VehiclesByBrand.Count} brands.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[vMenu2] JSON Parsing Exception: {ex.Message}");
            }
        }
    }
}