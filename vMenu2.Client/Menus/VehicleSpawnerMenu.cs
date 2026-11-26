using System;
using System.Collections.Generic;
using System.Linq;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;
using MenuAPI;
using vMenu2.Client.Core;

namespace vMenu2.Client.Menus
{
    /// <summary>
    /// Constructs and manages the Vehicle Spawner UI using MenuAPI.
    /// Handles dynamic generation of Brand and Class submenus with independent alphabetical sorting,
    /// dynamic runtime label resolution on menu open, and native bottom vehicle stats panels.
    /// </summary>
    public class VehicleSpawnerMenu
    {
        // UI states for the spawn settings
        private bool _spawnInside = true;
        private bool _replacePrevious = true;

        // Baseline performance calibration thresholds
        private const float MAX_SPEED = 75.0f;
        private const float MAX_ACCEL = 0.6f;
        private const float MAX_BRAKES = 0.6f;
        private const float MAX_TRACTION = 5.0f;

        /// <summary>
        /// Builds the main Vehicle Spawner menu and attaches all dynamic submenus.
        /// </summary>
        /// <returns>The constructed root Spawner Menu.</returns>
        public Menu GetMenu()
        {
            Menu spawnerMenu = new Menu("Vehicle Spawner", "SPAWN CUSTOM VEHICLES");

            // 1. Settings Checkboxes
            MenuCheckboxItem spawnInsideCheckbox = new MenuCheckboxItem("Spawn Inside", "Teleports you into the vehicle upon spawning.", _spawnInside);
            MenuCheckboxItem replacePreviousCheckbox = new MenuCheckboxItem("Replace Previous", "Deletes your current vehicle when spawning a new one.", _replacePrevious);

            spawnerMenu.AddMenuItem(spawnInsideCheckbox);
            spawnerMenu.AddMenuItem(replacePreviousCheckbox);

            // Handle Checkbox State Changes
            spawnerMenu.OnCheckboxChange += (Menu menu, MenuCheckboxItem menuItem, int itemIndex, bool newCheckedState) =>
            {
                if (menuItem == spawnInsideCheckbox)
                {
                    _spawnInside = newCheckedState;
                }
                else if (menuItem == replacePreviousCheckbox)
                {
                    _replacePrevious = newCheckedState;
                }
            };

            // 2. Visual Separator (Divider Line)
            spawnerMenu.AddMenuItem(new MenuSeparatorItem(true));

            // 3. Main Categories: Brands & Classes
            Menu brandsMenu = new Menu("Brands", "VEHICLES BY BRAND");
            MenuController.AddSubmenu(spawnerMenu, brandsMenu);
            MenuItem brandsBtn = new MenuItem("Vehicles By Brand", "Browse vehicles sorted by manufacturer.");
            spawnerMenu.AddMenuItem(brandsBtn);
            MenuController.BindMenuItem(spawnerMenu, brandsMenu, brandsBtn);

            Menu classesMenu = new Menu("Classes", "VEHICLES BY CLASS");
            MenuController.AddSubmenu(spawnerMenu, classesMenu);
            MenuItem classesBtn = new MenuItem("Vehicles By Class", "Browse vehicles sorted by their class type.");
            spawnerMenu.AddMenuItem(classesBtn);
            MenuController.BindMenuItem(spawnerMenu, classesMenu, classesBtn);

            // 4. Populate Submenus Dynamically
            PopulateBrandsMenu(spawnerMenu, brandsMenu);
            PopulateClassesMenu(spawnerMenu, classesMenu);

            return spawnerMenu;
        }

        /// <summary>
        /// Dynamically generates submenus for each vehicle brand, sorted alphabetically, and assigns official brand logos.
        /// </summary>
        private void PopulateBrandsMenu(Menu rootMenu, Menu brandsMenu)
        {
            foreach (var kvp in VehicleData.VehiclesByBrand.OrderBy(b => b.Key, StringComparer.OrdinalIgnoreCase))
            {
                string brandName = kvp.Key;
                List<VehicleData.VehicleEntry> vehicles = kvp.Value;

                Menu specificBrandMenu = new Menu(brandName, $"VEHICLES - {brandName.ToUpper()}");
                MenuController.AddSubmenu(brandsMenu, specificBrandMenu);

                MenuItem specificBrandBtn = new MenuItem(brandName, $"Browse {vehicles.Count} vehicles from {brandName}.");

                // --- BRAND ICON LOGIC ---
                string enumName = "BRAND_" + brandName
                    .Replace(" ", "")
                    .Replace("-", "")
                    .Replace("Ö", "O")
                    .Replace("ö", "o")
                    .ToUpper();

                if (enumName == "BRAND_GALLIVAN") enumName = "BRAND_GALIVANTER";

                if (Enum.TryParse(enumName, true, out MenuItem.Icon brandIcon))
                {
                    specificBrandBtn.LeftIcon = brandIcon;
                }
                else
                {
                    specificBrandBtn.LeftIcon = MenuItem.Icon.ROCKSTAR;
                }
                // ------------------------

                brandsMenu.AddMenuItem(specificBrandBtn);
                MenuController.BindMenuItem(brandsMenu, specificBrandMenu, specificBrandBtn);

                // Add vehicles and bind dynamic event listeners
                AddVehiclesToMenu(specificBrandMenu, vehicles);
                AttachVehicleStats(specificBrandMenu);
            }
        }

        /// <summary>
        /// Dynamically generates submenus for each vehicle class, sorted alphabetically by class display name.
        /// </summary>
        private void PopulateClassesMenu(Menu rootMenu, Menu classesMenu)
        {
            foreach (var kvp in VehicleData.VehiclesByClass.OrderBy(c => GetClassName(c.Key), StringComparer.OrdinalIgnoreCase))
            {
                int classId = kvp.Key;
                string className = GetClassName(classId);
                List<VehicleData.VehicleEntry> vehicles = kvp.Value;

                Menu specificClassMenu = new Menu(className, $"VEHICLES - {className.ToUpper()}");
                MenuController.AddSubmenu(classesMenu, specificClassMenu);

                MenuItem specificClassBtn = new MenuItem(className, $"Browse {vehicles.Count} vehicles in the {className} class.");
                classesMenu.AddMenuItem(specificClassBtn);
                MenuController.BindMenuItem(classesMenu, specificClassMenu, specificClassBtn);

                // Add vehicles and bind dynamic event listeners
                AddVehiclesToMenu(specificClassMenu, vehicles);
                AttachVehicleStats(specificClassMenu);
            }
        }

        /// <summary>
        /// Helper method to create MenuItems for a list of vehicles (sorted alphabetically) and bind spawn events.
        /// </summary>
        private void AddVehiclesToMenu(Menu menu, List<VehicleData.VehicleEntry> vehicles)
        {
            foreach (var veh in vehicles.OrderBy(v => v.DisplayName, StringComparer.OrdinalIgnoreCase))
            {
                string desc = $"Spawn the {veh.DisplayName}.";
                MenuItem vehItem = new MenuItem(veh.DisplayName, desc)
                {
                    ItemData = veh
                };

                if (!veh.IsStreamed)
                {
                    vehItem.LeftIcon = MenuItem.Icon.LOCK;
                    vehItem.Enabled = false;
                    vehItem.Description = "This vehicle is currently unavailable (Model is not streamed or invalid).";
                }

                menu.AddMenuItem(vehItem);
            }

            menu.OnItemSelect += async (Menu sender, MenuItem menuItem, int itemIndex) =>
            {
                if (menuItem.ItemData is VehicleData.VehicleEntry entry)
                {
                    if (!entry.IsStreamed) return;

                    await VehicleSpawner.SpawnVehicle(entry.Name, _spawnInside, _replacePrevious);
                }
            };
        }

        /// <summary>
        /// Attaches event listeners to dynamically refresh item labels and update the bottom stats panel.
        /// </summary>
        private void AttachVehicleStats(Menu menu)
        {
            menu.OnMenuOpen += (m) =>
            {
                RefreshMenuItemsText(m);
                UpdateStatsPanel(m, m.GetCurrentMenuItem());
            };

            menu.OnIndexChange += (m, oldItem, newItem, oldIndex, newIndex) =>
            {
                UpdateStatsPanel(m, newItem);
            };
        }

        /// <summary>
        /// Iterates through all vehicle items in a menu and updates their Text/Description if display names have resolved.
        /// </summary>
        private void RefreshMenuItemsText(Menu menu)
        {
            foreach (var item in menu.GetMenuItems())
            {
                if (item.ItemData is VehicleData.VehicleEntry veh)
                {
                    string resolvedDisplayName = veh.DisplayName;
                    if (item.Text != resolvedDisplayName)
                    {
                        item.Text = resolvedDisplayName;
                        item.Description = $"Spawn the {resolvedDisplayName}.";
                    }
                }
            }
        }

        /// <summary>
        /// Calculates normalized vehicle performance metrics and updates the MenuAPI bottom stats panel.
        /// </summary>
        private void UpdateStatsPanel(Menu menu, MenuItem item)
        {
            if (item?.ItemData is VehicleData.VehicleEntry vehEntry)
            {
                uint hash = (uint)GetHashKey(vehEntry.Name);

                float topSpeed = Map(GetVehicleModelEstimatedMaxSpeed(hash), 0f, MAX_SPEED, 0f, 1f);
                float accel = Map(GetVehicleModelAcceleration(hash), 0f, MAX_ACCEL, 0f, 1f);
                float brakes = Map(GetVehicleModelMaxBraking(hash), 0f, MAX_BRAKES, 0f, 1f);
                float traction = Map(GetVehicleModelMaxTraction(hash), 0f, MAX_TRACTION, 0f, 1f);

                menu.ShowVehicleStatsPanel = true;
                menu.SetVehicleStats(topSpeed, accel, brakes, traction);
                menu.SetVehicleUpgradeStats(0f, 0f, 0f, 0f);
            }
            else
            {
                menu.ShowVehicleStatsPanel = false;
            }
        }

        /// <summary>
        /// Maps a numeric value from an input range to a normalized output range with clamping.
        /// </summary>
        private static float Map(float value, float inMin, float inMax, float outMin, float outMax)
        {
            if (inMax == inMin) return outMin;
            float result = (value - inMin) / (inMax - inMin) * (outMax - outMin) + outMin;
            if (result < outMin) return outMin;
            if (result > outMax) return outMax;
            return result;
        }

        /// <summary>
        /// Maps standard GTA V vehicle class IDs to readable string names in English.
        /// </summary>
        private string GetClassName(int classId)
        {
            switch (classId)
            {
                case 0: return "Compacts";
                case 1: return "Sedans";
                case 2: return "SUVs";
                case 3: return "Coupes";
                case 4: return "Muscle";
                case 5: return "Sports Classics";
                case 6: return "Sports";
                case 7: return "Super";
                case 8: return "Motorcycles";
                case 9: return "Off-Road";
                case 10: return "Industrial";
                case 11: return "Utility";
                case 12: return "Vans";
                case 13: return "Cycles";
                case 14: return "Boats";
                case 15: return "Helicopters";
                case 16: return "Planes";
                case 17: return "Service";
                case 18: return "Emergency";
                case 19: return "Military";
                case 20: return "Commercial";
                case 21: return "Trains";
                case 22: return "Open Wheel";
                default: return "Unknown Class";
            }
        }
    }
}