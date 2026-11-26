using System;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;
using MenuAPI;
using vMenu2.Client.Menus;

namespace vMenu2.Client.Core
{
    /// <summary>
    /// Main entry point for the vMenu2 client-side script.
    /// Handles resource initialization, menu lifecycle, input processing, and vehicle driver monitoring.
    /// </summary>
    public class Main : BaseScript
    {
        public static Menu MainMenu { get; private set; }

        private Menu _vehicleOptionsMenu;
        private VehicleSpawnerMenu _vehicleSpawnerMenu;
        private VehicleModsMenu _vehicleModsMenu;
        private VehicleColorsMenu _vehicleColorsMenu;

        private MenuItem _vehOptionsBtn;
        private MenuItem _spawnerBtn;
        private MenuItem _modsBtn;
        private MenuItem _colorsBtn;

        // Global flag for active keyboard text entry (suppresses input in native Tick)
        public static bool IsKeyboardActive { get; set; } = false;

        // Memory of the last opened menu for the quick-hide feature
        private Menu _lastMenu = null;
        private bool _isQuickHiding = false;

        // Input state tracking
        private bool _wasPressed = false;
        private long _pressStartTime = 0;
        private bool _actionTriggered = false;

        // Exact hold duration required to trigger the menu on a gamepad (300ms)
        private const int GAMEPAD_HOLD_THRESHOLD_MS = 300;

        public Main()
        {
            try
            {
                Debug.WriteLine("[vMenu2] Client script starting...");

                // Disable default MenuAPI toggle key to prevent potential conflicts
                MenuController.MenuToggleKey = (Control)(-1);

                // Load vehicle configuration data and build UI upfront for instantaneous responsiveness
                VehicleData.Load();
                BuildMenu();

                // Register polling threads
                Tick += ProcessInput;
                Tick += MonitorDriverStatus;

                Debug.WriteLine("[vMenu2] Client script initialized successfully.");
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[vMenu2] CRITICAL ERROR during startup: {ex.Message}\n{ex.StackTrace}");
            }
        }

        /// <summary>
        /// Constructs the root menu and attaches all dynamic submenus.
        /// </summary>
        private void BuildMenu()
        {
            MainMenu = new Menu("vMenu2", "MAIN MENU");

            // ==========================================
            // Parent Submenu: Vehicle Options
            // ==========================================
            _vehicleOptionsMenu = new Menu("Vehicle Options", "VEHICLE OPTIONS");
            MenuController.AddSubmenu(MainMenu, _vehicleOptionsMenu);

            _vehOptionsBtn = new MenuItem("Vehicle Options", "Vehicle spawner, modifications, and colors.")
            {
                Label = "→→→"
            };
            MainMenu.AddMenuItem(_vehOptionsBtn);
            MenuController.BindMenuItem(MainMenu, _vehicleOptionsMenu, _vehOptionsBtn);

            // 1. Spawner Submenu (Inside Vehicle Options)
            _vehicleSpawnerMenu = new VehicleSpawnerMenu();
            Menu spawnerSubmenu = _vehicleSpawnerMenu.GetMenu();
            MenuController.AddSubmenu(_vehicleOptionsMenu, spawnerSubmenu);

            _spawnerBtn = new MenuItem("Spawner", "Spawn and manage custom vehicles.")
            {
                Label = "→→→"
            };
            _vehicleOptionsMenu.AddMenuItem(_spawnerBtn);
            MenuController.BindMenuItem(_vehicleOptionsMenu, spawnerSubmenu, _spawnerBtn);

            // 2. Modifications Submenu (Inside Vehicle Options)
            _vehicleModsMenu = new VehicleModsMenu();
            Menu modsSubmenu = _vehicleModsMenu.GetMenu();
            MenuController.AddSubmenu(_vehicleOptionsMenu, modsSubmenu);

            _modsBtn = new MenuItem("Modifications", "Visual, performance and cosmetic customization.")
            {
                Label = "→→→"
            };
            _vehicleOptionsMenu.AddMenuItem(_modsBtn);
            MenuController.BindMenuItem(_vehicleOptionsMenu, modsSubmenu, _modsBtn);

            // 3. Colors Submenu (Inside Vehicle Options)
            _vehicleColorsMenu = new VehicleColorsMenu();
            Menu colorsSubmenu = _vehicleColorsMenu.GetMenu();
            MenuController.AddSubmenu(_vehicleOptionsMenu, colorsSubmenu);

            _colorsBtn = new MenuItem("Colors", "Vehicle respray, RGB customization, and lighting.")
            {
                Label = "→→→"
            };
            _vehicleOptionsMenu.AddMenuItem(_colorsBtn);
            MenuController.BindMenuItem(_vehicleOptionsMenu, colorsSubmenu, _colorsBtn);

            // Register root menu container
            MenuController.AddMenu(MainMenu);
            MenuController.MainMenu = MainMenu;

            // Reset menu memory when the root menu is closed via ESC or Backspace
            MainMenu.OnMenuClose += (sender) =>
            {
                if (!_isQuickHiding)
                {
                    _lastMenu = null;
                }
            };
        }

        /// <summary>
        /// Smart toggle logic for the menu.
        /// Saves the currently active submenu when hiding, and restores it when reopening.
        /// </summary>
        private void ToggleMenu()
        {
            if (MainMenu == null) return;

            if (MenuController.IsAnyMenuOpen())
            {
                _lastMenu = MenuController.GetCurrentMenu();
                _isQuickHiding = true;
                MenuController.CloseAllMenus();
                _isQuickHiding = false;
            }
            else
            {
                if (_lastMenu != null)
                {
                    _lastMenu.OpenMenu();
                }
                else
                {
                    MainMenu.OpenMenu();
                }
            }
        }

        /// <summary>
        /// Non-blocking frame handler for Control.InteractionMenu (244) and keyboard input blocking.
        /// </summary>
        private async Task ProcessInput()
        {
            // When onscreen keyboard is active, suppress all game inputs synchronously in the Tick loop
            if (IsKeyboardActive)
            {
                DisableAllControlActions(0);
                DisableAllControlActions(1);
                DisableAllControlActions(2);
                DisableControlAction(0, 75, true); // INPUT_VEH_EXIT (F / Y)
                DisableControlAction(2, 75, true);
                DisableControlAction(0, 23, true); // INPUT_ENTER (Enter vehicle / Exit)
                DisableControlAction(2, 23, true);

                // Safeguard: Cancel vehicle exit task if it was queued
                int ped = PlayerPedId();
                if (GetIsTaskActive(ped, 2)) // 2 = CTaskExitVehicle
                {
                    ClearPedTasks(ped);
                    int veh = GetVehiclePedIsIn(ped, true);
                    if (veh != 0)
                    {
                        SetPedIntoVehicle(ped, veh, -1);
                    }
                }

                await Task.FromResult(0);
                return;
            }

            // Block native interaction menu action to prevent overlapping overlays
            DisableControlAction(0, 244, true);

            bool isPressed = IsDisabledControlPressed(0, 244);
            bool isKeyboard = IsInputDisabled(2);

            if (isPressed)
            {
                if (!_wasPressed)
                {
                    _wasPressed = true;
                    _pressStartTime = GetGameTimer();
                    _actionTriggered = false;

                    if (isKeyboard)
                    {
                        ToggleMenu();
                        _actionTriggered = true;
                    }
                }
                else if (!isKeyboard && !_actionTriggered)
                {
                    if (GetGameTimer() - _pressStartTime >= GAMEPAD_HOLD_THRESHOLD_MS)
                    {
                        ToggleMenu();
                        _actionTriggered = true;
                    }
                }
            }
            else
            {
                _wasPressed = false;
                _actionTriggered = false;
            }

            await Task.FromResult(0);
        }

        /// <summary>
        /// Periodically monitors the player's driver status to manage vehicle options accessibility.
        /// </summary>
        private async Task MonitorDriverStatus()
        {
            if (IsKeyboardActive)
            {
                await Delay(250);
                return;
            }

            int ped = PlayerPedId();
            int veh = GetVehiclePedIsIn(ped, false);
            bool isDriver = (veh != 0) && (GetPedInVehicleSeat(veh, -1) == ped);

            if (_modsBtn != null)
            {
                if (_modsBtn.Enabled != isDriver)
                {
                    _modsBtn.Enabled = isDriver;
                    _modsBtn.Description = isDriver
                        ? "Visual, performance and cosmetic customization."
                        : "Only available for the driver of a vehicle.";
                }
            }

            if (_colorsBtn != null)
            {
                if (_colorsBtn.Enabled != isDriver)
                {
                    _colorsBtn.Enabled = isDriver;
                    _colorsBtn.Description = isDriver
                        ? "Vehicle respray, RGB customization, and lighting."
                        : "Only available for the driver of a vehicle.";
                }
            }

            if (!isDriver && MenuController.IsAnyMenuOpen())
            {
                Menu currentMenu = MenuController.GetCurrentMenu();
                bool isInDriverMenu = (_vehicleModsMenu != null && _vehicleModsMenu.IsModsMenu(currentMenu)) ||
                                      (_vehicleColorsMenu != null && _vehicleColorsMenu.IsColorsMenu(currentMenu));

                if (isInDriverMenu)
                {
                    _lastMenu = null;
                    MenuController.CloseAllMenus();
                    _vehicleOptionsMenu.OpenMenu();
                }
            }

            await Delay(250);
        }
    }
}