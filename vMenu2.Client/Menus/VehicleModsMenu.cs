using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;
using MenuAPI;
using vMenu2.Client.Core;

namespace vMenu2.Client.Menus
{
    /// <summary>
    /// Handles vehicle tuning, visual customization, performance upgrades, lighting, and cosmetics.
    /// Pure non-generic implementation ensuring 100% Mono JIT verification compatibility in FiveM.
    /// </summary>
    public class VehicleModsMenu
    {
        #region Internal Helper Types
        private struct ColorPreset
        {
            public string Name;
            public int R;
            public int G;
            public int B;

            public ColorPreset(string name, int r, int g, int b)
            {
                Name = name;
                R = r;
                G = g;
                B = b;
            }
        }

        private struct WindowTintOption
        {
            public string Name;
            public int TintId;

            public WindowTintOption(string name, int tintId)
            {
                Name = name;
                TintId = tintId;
            }
        }

        private struct WheelTypeData
        {
            public int Id;
            public string Name;

            public WheelTypeData(int id, string name)
            {
                Id = id;
                Name = name;
            }
        }
        #endregion

        #region Properties & Fields
        private Menu _rootModsMenu;

        // Submenus
        private Menu _visualMenu;
        private Menu _wheelsMenu;
        private Menu _perfMenu;
        private Menu _plateMenu;
        private Menu _extrasMenu;
        private Menu _neonMenu, _neonCustomMenu;
        private Menu _headlightsMenu, _headlightsCustomMenu;

        private readonly List<Menu> _allModMenus = new List<Menu>();
        private int _currentVehicle = 0;
        private int _currentModKit = 0;

        // Extras Intent State
        private readonly Dictionary<int, bool> _savedExtras = new Dictionary<int, bool>();

        // Horn Audition State & Session Management
        private bool _isAuditioningHorn = false;
        private int _hornAuditionSession = 0;
        private MenuListItem _hornListItemRef;

        // Neon Controls
        private MenuItem _neonHexBtn;
        private MenuListItem _neonHueItem;
        private MenuListItem _neonSatItem;
        private MenuListItem _neonValItem;
        private MenuListItem _neonPresetItem;
        private readonly List<MenuCheckboxItem> _neonToggles = new List<MenuCheckboxItem>();

        // Headlights Controls
        private MenuCheckboxItem _xenonToggle;
        private MenuItem _xenonHexBtn;
        private MenuListItem _xenonHueItem;
        private MenuListItem _xenonSatItem;
        private MenuListItem _xenonValItem;
        private MenuListItem _xenonPresetItem;

        // Performance Calibration Constants
        private const float MAX_SPEED = 75.0f;
        private const float MAX_ACCEL = 0.6f;
        private const float MAX_BRAKES = 0.6f;
        private const float MAX_TRACTION = 5.0f;

        private static readonly List<string> HueSteps = CreateFormattedSteps(360, "°");
        private static readonly List<string> PercentSteps = CreateFormattedSteps(101, "%");

        private static readonly Dictionary<int, string> SlotGxtKeys = new Dictionary<int, string>()
        {
            { 11, "CMOD_MOD_ENG" }, { 12, "CMOD_MOD_BRA" }, { 13, "CMOD_MOD_TRN" },
            { 14, "CMOD_MOD_HRN" }, { 15, "CMOD_MOD_SUS" }, { 16, "CMOD_MOD_ARM" },
            { 18, "CMOD_MOD_TUR" }, { 21, "CMOD_MOD_HYD" }, { 23, "CMOD_MOD_WHE" },
            { 24, "CMOD_WHE_B_R" }, { 25, "CMOD_MOD_PLA" }, { 26, "CMOD_MOD_PLA2" },
            { 27, "CMOD_MOD_INT" }, { 28, "CMOD_MOD_ORN" }, { 29, "CMOD_MOD_DAR" },
            { 30, "CMOD_MOD_DIL" }, { 31, "CMOD_MOD_DOR" }, { 32, "CMOD_MOD_SEA" },
            { 33, "CMOD_MOD_STE" }, { 34, "CMOD_MOD_KNO" }, { 35, "CMOD_MOD_PLQ" },
            { 36, "CMOD_MOD_SPE" }, { 37, "CMOD_MOD_TRU" }, { 38, "CMOD_MOD_HYD" },
            { 39, "CMOD_MOD_ENG2" }, { 40, "CMOD_MOD_AIR" }, { 41, "CMOD_MOD_STR" },
            { 42, "CMOD_MOD_ARC" }, { 43, "CMOD_MOD_ANT" }, { 44, "CMOD_MOD_EXT" },
            { 45, "CMOD_MOD_TN2" }, { 46, "CMOD_MOD_WIN" }, { 47, "CMOD_MOD_DO2" },
            { 48, "CMOD_MOD_LIV" }, { 49, "CMOD_MOD_LGT" }
        };

        private static readonly Dictionary<int, string> DefaultSlotNames = new Dictionary<int, string>()
        {
            { 0, "Spoiler" }, { 1, "Front Bumper" }, { 2, "Rear Bumper" }, { 3, "Side Skirts" },
            { 4, "Exhaust" }, { 5, "Roll Cage / Frame" }, { 6, "Grille" }, { 7, "Hood" },
            { 8, "Left Fender" }, { 9, "Right Fender" }, { 10, "Roof" }, { 11, "Engine" },
            { 12, "Brakes" }, { 13, "Transmission" }, { 14, "Horn" }, { 15, "Suspension" },
            { 16, "Armor" }, { 18, "Turbo" }, { 21, "Hydraulics" }, { 23, "Rims" },
            { 24, "Rear Rim" }, { 25, "Plate Holder" }, { 26, "Vanity Plates" }, { 27, "Interior Trim" },
            { 28, "Ornaments" }, { 29, "Dashboard" }, { 30, "Dials" }, { 31, "Door Speakers" },
            { 32, "Seats" }, { 33, "Steering Wheel" }, { 34, "Shift Lever" }, { 35, "Plaques" },
            { 36, "Speakers / ICE" }, { 37, "Trunk" }, { 38, "Hydraulics" }, { 39, "Engine Block" },
            { 40, "Air Filter" }, { 41, "Strut Bar" }, { 42, "Arch Cover" }, { 43, "Aerials" },
            { 44, "Exterior Trim" }, { 45, "Fuel Tank" }, { 46, "Windows" }, { 47, "Right Door" },
            { 48, "Livery" }, { 49, "Lightbar" }
        };

        private static readonly WindowTintOption[] WindowTints = new WindowTintOption[]
        {
            new WindowTintOption("None", 0),
            new WindowTintOption("Light Smoke", 3),
            new WindowTintOption("Dark Smoke", 2),
            new WindowTintOption("Pure Black", 1),
            new WindowTintOption("Limo", 5),
            new WindowTintOption("Green", 6)
        };

        private static readonly string[] PlateTypeNames = new string[]
        {
            "Blue on White 1", "Yellow on Black", "Yellow on Blue", "Blue on White 2",
            "San Andreas Exempt", "North Yankton", "eCola", "Las Venturas",
            "Liberty City", "LS Car Meet", "Panic", "Pounders", "Sprunk"
        };

        private static readonly string[] HornGxtKeys = new string[]
        {
            "CMOD_HRN_TRK", "CMOD_HRN_COP", "CMOD_HRN_CLO", "CMOD_HRN_MU1", "CMOD_HRN_MU2",
            "CMOD_HRN_MU3", "CMOD_HRN_MU4", "CMOD_HRN_MU5", "CMOD_HRN_SAD", "HORN_CLAS1",
            "HORN_CLAS2", "HORN_CLAS3", "HORN_CLAS4", "HORN_CLAS5", "HORN_CLAS6",
            "HORN_CLAS7", "HORN_CNOT_C0", "HORN_CNOT_D0", "HORN_CNOT_E0", "HORN_CNOT_F0",
            "HORN_CNOT_G0", "HORN_CNOT_A0", "HORN_CNOT_B0", "HORN_CNOT_C1", "HORN_HJazz1",
            "HORN_HJazz2", "HORN_HJazz3", "HORN_HJazzL", "HORN_STAR1", "HORN_STAR2",
            "HORN_STAR3", "HORN_STAR4", "HORN_CLAS8_L", "HORN_CLAS9_L", "HORN_CLAS10_L",
            "HORN_CLAS8", "HORN_CLAS9", "HORN_CLAS10", "HORN_FUN_L", "HORN_FUN",
            "HORN_SPOOK_L", "HORN_SPOOK", "HORN_SANAN_L", "HORN_SANAN", "HORN_LIBC_L",
            "HORN_LIBC", "HORN_FEST1_L", "HORN_FEST1", "HORN_FEST2_L", "HORN_FEST2",
            "HORN_FEST3_L", "HORN_FEST3", "HORN_AIRH_1_L", "HORN_AIRH_1", "HORN_AIRH_2_L",
            "HORN_AIRH_2", "HORN_AIRH_3_L", "HORN_AIRH_3"
        };

        private static readonly string[] HornFallbackNames = new string[]
        {
            "Truck Horn", "Police Horn", "Clown Horn", "Musical Horn 1", "Musical Horn 2",
            "Musical Horn 3", "Musical Horn 4", "Musical Horn 5", "Sad Trombone", "Classical Horn 1",
            "Classical Horn 2", "Classical Horn 3", "Classical Horn 4", "Classical Horn 5", "Classical Horn 6",
            "Classical Horn 7", "Scale - Do", "Scale - Re", "Scale - Mi", "Scale - Fa",
            "Scale - Sol", "Scale - La", "Scale - Ti", "Scale - Do (High)", "Jazz Horn 1",
            "Jazz Horn 2", "Jazz Horn 3", "Jazz Horn Loop", "Star Spangled Banner 1", "Star Spangled Banner 2",
            "Star Spangled Banner 3", "Star Spangled Banner 4", "Classical Horn 8 Loop", "Classical Horn 9 Loop", "Classical Horn 10 Loop",
            "Classical Horn 8", "Classical Horn 9", "Classical Horn 10", "Funeral Loop", "Funeral",
            "Spooky Loop", "Spooky", "San Andreas Loop", "San Andreas", "Liberty City Loop",
            "Liberty City", "Festive 1 Loop", "Festive 1", "Festive 2 Loop", "Festive 2",
            "Festive 3 Loop", "Festive 3", "Air Horn 1 Loop", "Air Horn 1", "Air Horn 2 Loop",
            "Air Horn 2", "Air Horn 3 Loop", "Air Horn 3"
        };

        private static readonly ColorPreset[] NeonColors = new ColorPreset[]
        {
            new ColorPreset("White", 222, 222, 255), new ColorPreset("Blue", 2, 21, 255),
            new ColorPreset("Electric Blue", 3, 83, 255), new ColorPreset("Mint Green", 0, 255, 140),
            new ColorPreset("Lime Green", 15, 255, 0), new ColorPreset("Yellow", 255, 255, 0),
            new ColorPreset("Golden Shower", 255, 150, 0), new ColorPreset("Orange", 255, 62, 0),
            new ColorPreset("Red", 255, 1, 1), new ColorPreset("Pony Pink", 255, 50, 100),
            new ColorPreset("Hot Pink", 255, 5, 190), new ColorPreset("Purple", 35, 1, 255),
            new ColorPreset("Blacklight", 15, 3, 255)
        };

        private static readonly List<string> NeonPresetNames = CreateNeonNamesList();

        private static readonly ColorPreset[] TyreSmokeColors = new ColorPreset[]
        {
            new ColorPreset("White", 254, 254, 254),
            new ColorPreset("Black", 1, 1, 1),
            new ColorPreset("Blue", 0, 0, 255),
            new ColorPreset("Yellow", 255, 255, 0),
            new ColorPreset("Purple", 100, 0, 200),
            new ColorPreset("Orange", 255, 100, 0),
            new ColorPreset("Green", 0, 255, 0),
            new ColorPreset("Red", 255, 0, 0),
            new ColorPreset("Pink", 255, 50, 150)
        };

        private static readonly List<string> XenonPresetNames = new List<string>()
        {
            "Default", "White", "Blue", "Electric Blue", "Mint Green", "Lime Green",
            "Yellow", "Golden Shower", "Orange", "Red", "Pony Pink", "Hot Pink", "Purple", "Blacklight"
        };

        private static readonly WheelTypeData[] CarWheelTypes = new WheelTypeData[]
        {
            new WheelTypeData(0, "Sport"), new WheelTypeData(1, "Muscle"), new WheelTypeData(2, "Lowrider"),
            new WheelTypeData(3, "SUV"), new WheelTypeData(4, "Offroad"), new WheelTypeData(5, "Tuner"),
            new WheelTypeData(7, "High End"), new WheelTypeData(8, "Benny's Original"),
            new WheelTypeData(9, "Benny's Bespoke"), new WheelTypeData(10, "Open Wheel"),
            new WheelTypeData(11, "Street"), new WheelTypeData(12, "Track")
        };
        #endregion

        #region Constructor & Initialization
        public VehicleModsMenu()
        {
            InitializeMenus();
        }

        public Menu GetMenu() => _rootModsMenu;
        public bool IsModsMenu(Menu menu) => menu != null && _allModMenus.Contains(menu);

        private static List<string> CreateFormattedSteps(int count, string suffix)
        {
            var list = new List<string>(count);
            for (int i = 0; i < count; i++) list.Add(i.ToString() + suffix);
            return list;
        }

        private static List<string> CreateNeonNamesList()
        {
            var names = new List<string>(NeonColors.Length);
            for (int i = 0; i < NeonColors.Length; i++) names.Add(NeonColors[i].Name);
            return names;
        }

        private void InitializeMenus()
        {
            _rootModsMenu = new Menu("Modifications", "TUNING & CUSTOMIZATION");
            MenuController.AddMenu(_rootModsMenu);
            _allModMenus.Add(_rootModsMenu);

            _visualMenu = new Menu("Visual Mods", "EXTERIOR & INTERIOR");
            _wheelsMenu = new Menu("Wheels", "RIMS & TYRES");
            _perfMenu = new Menu("Performance", "ENGINE & HANDLING");
            _plateMenu = new Menu("License Plates", "PLATE STYLE & TEXT");
            _extrasMenu = new Menu("Extras", "VEHICLE EXTRAS");
            _neonMenu = new Menu("Neon", "NEON TUBES & COLORS");
            _neonCustomMenu = new Menu("Custom Color", "CUSTOM NEON HSL");
            _headlightsMenu = new Menu("Headlights", "HEADLIGHT TOGGLE & COLORS");
            _headlightsCustomMenu = new Menu("Custom Color", "CUSTOM HEADLIGHT HSL");

            var submenus = new[]
            {
                _visualMenu, _wheelsMenu, _perfMenu, _plateMenu,
                _extrasMenu, _neonMenu, _neonCustomMenu, _headlightsMenu, _headlightsCustomMenu
            };

            foreach (var menu in submenus)
            {
                MenuController.AddSubmenu(_rootModsMenu, menu);
                _allModMenus.Add(menu);
                HookMenuEvents(menu);
            }

            MenuController.AddSubmenu(_neonMenu, _neonCustomMenu);
            MenuController.AddSubmenu(_headlightsMenu, _headlightsCustomMenu);

            HookMenuEvents(_rootModsMenu);

            _rootModsMenu.OnIndexChange += (sender, oldItem, newItem, oldIndex, newIndex) =>
            {
                if (newItem != _hornListItemRef)
                {
                    _isAuditioningHorn = false;
                    _hornAuditionSession++;
                }
            };

            _rootModsMenu.OnMenuClose += (sender) =>
            {
                _isAuditioningHorn = false;
                _hornAuditionSession++;
            };

            _rootModsMenu.OnMenuOpen += (sender) =>
            {
                int ped = PlayerPedId();
                int veh = GetVehiclePedIsIn(ped, false);

                if (veh != 0 && GetPedInVehicleSeat(veh, -1) == ped)
                {
                    if (_currentVehicle != veh)
                    {
                        _currentVehicle = veh;
                        _currentModKit = 0;
                        SetVehicleModKit(veh, 0);
                        InitializeExtrasState(veh);
                        RebuildAllMenus(veh);
                    }
                    else
                    {
                        SetVehicleModKit(veh, _currentModKit);
                        SyncVehicleState(veh);
                    }
                }
            };

            _visualMenu.OnMenuOpen += (sender) =>
            {
                int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                if (activeVeh != 0)
                {
                    InitializeExtrasState(activeVeh);
                    SyncExtrasCheckboxes(activeVeh);
                }
            };

            _extrasMenu.OnMenuOpen += (sender) =>
            {
                int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                if (activeVeh != 0)
                {
                    SyncExtrasCheckboxes(activeVeh);
                }
            };

            _perfMenu.OnMenuOpen += (sender) =>
            {
                UpdatePerfStats(_currentVehicle);
            };
        }

        private void HookMenuEvents(Menu menu)
        {
            menu.OnListIndexChange += (sender, listItem, oldIndex, newIndex, itemIndex) =>
            {
                if (listItem?.ItemData is Action<int> onIndexChanged)
                    onIndexChanged(newIndex);
            };

            menu.OnCheckboxChange += (sender, checkboxItem, itemIndex, isChecked) =>
            {
                if (checkboxItem?.ItemData is Action<bool> onCheckboxChanged)
                    onCheckboxChanged(isChecked);
            };

            menu.OnItemSelect += (sender, item, index) =>
            {
                if (item?.ItemData is Action onItemSelected)
                    onItemSelected();
            };
        }
        #endregion

        #region Dynamic GXT & Extras Management
        private static string GetSlotName(int veh, int modType)
        {
            string slotLabel = GetModSlotName(veh, modType);
            if (!string.IsNullOrEmpty(slotLabel))
            {
                string localized = GetLabelText(slotLabel);
                if (!string.IsNullOrEmpty(localized) && localized != "NULL") return localized;
            }

            if (SlotGxtKeys.TryGetValue(modType, out string gxtKey))
            {
                string localized = GetLabelText(gxtKey);
                if (!string.IsNullOrEmpty(localized) && localized != "NULL") return localized;
            }

            if (DefaultSlotNames.TryGetValue(modType, out string defaultName))
            {
                return defaultName;
            }

            return $"Mod #{modType}";
        }

        private static string GetModName(int veh, int modType, int modIndex)
        {
            if (modIndex < 0)
            {
                if (modType == 36 || modType == 38 || modType == 48)
                {
                    return "None";
                }

                string stockLabel = GetLabelText("CMOD_WATER_0");
                return (!string.IsNullOrEmpty(stockLabel) && stockLabel != "NULL") ? stockLabel : "Stock";
            }

            if (modType == 11)
            {
                string labelFromVeh = GetModTextLabel(veh, 11, modIndex);
                if (!string.IsNullOrEmpty(labelFromVeh))
                {
                    string localizedVeh = GetLabelText(labelFromVeh);
                    if (!string.IsNullOrEmpty(localizedVeh) && localizedVeh != "NULL") return localizedVeh;
                }

                string engGxt = $"CMOD_ENG_{modIndex + 2}";
                string engLabel = GetLabelText(engGxt);
                if (!string.IsNullOrEmpty(engLabel) && engLabel != "NULL") return engLabel;

                string[] engFallbacks = new[] { "EMS Upgrade, Level 1", "EMS Upgrade, Level 2", "EMS Upgrade, Level 3", "EMS Upgrade, Level 4" };
                if (modIndex >= 0 && modIndex < engFallbacks.Length) return engFallbacks[modIndex];

                return $"EMS Upgrade, Level {modIndex + 1}";
            }

            if (modType == 12)
            {
                string labelFromVeh = GetModTextLabel(veh, 12, modIndex);
                if (!string.IsNullOrEmpty(labelFromVeh))
                {
                    string localizedVeh = GetLabelText(labelFromVeh);
                    if (!string.IsNullOrEmpty(localizedVeh) && localizedVeh != "NULL") return localizedVeh;
                }

                string braGxt = $"CMOD_BRA_{modIndex + 1}";
                string braLabel = GetLabelText(braGxt);
                if (!string.IsNullOrEmpty(braLabel) && braLabel != "NULL") return braLabel;

                string[] braFallbacks = new[] { "Street Brakes", "Sport Brakes", "Race Brakes" };
                if (modIndex >= 0 && modIndex < braFallbacks.Length) return braFallbacks[modIndex];

                return $"Brakes #{modIndex + 1}";
            }

            if (modType == 13)
            {
                string labelFromVeh = GetModTextLabel(veh, 13, modIndex);
                if (!string.IsNullOrEmpty(labelFromVeh))
                {
                    string localizedVeh = GetLabelText(labelFromVeh);
                    if (!string.IsNullOrEmpty(localizedVeh) && localizedVeh != "NULL") return localizedVeh;
                }

                string gbxGxt = $"CMOD_GBX_{modIndex + 1}";
                string gbxLabel = GetLabelText(gbxGxt);
                if (!string.IsNullOrEmpty(gbxLabel) && gbxLabel != "NULL") return gbxLabel;

                string[] trnFallbacks = new[] { "Street Transmission", "Sports Transmission", "Race Transmission" };
                if (modIndex >= 0 && modIndex < trnFallbacks.Length) return trnFallbacks[modIndex];

                return $"Transmission #{modIndex + 1}";
            }

            if (modType == 14)
            {
                string labelFromVeh = GetModTextLabel(veh, 14, modIndex);
                if (!string.IsNullOrEmpty(labelFromVeh))
                {
                    string localizedVeh = GetLabelText(labelFromVeh);
                    if (!string.IsNullOrEmpty(localizedVeh) && localizedVeh != "NULL") return localizedVeh;
                }

                if (modIndex >= 0 && modIndex < HornGxtKeys.Length)
                {
                    string hornLabel = GetLabelText(HornGxtKeys[modIndex]);
                    if (!string.IsNullOrEmpty(hornLabel) && hornLabel != "NULL") return hornLabel;
                    if (modIndex < HornFallbackNames.Length) return HornFallbackNames[modIndex];
                }
                return $"Horn #{modIndex + 1}";
            }

            if (modType == 15)
            {
                string labelFromVeh = GetModTextLabel(veh, 15, modIndex);
                if (!string.IsNullOrEmpty(labelFromVeh))
                {
                    string localizedVeh = GetLabelText(labelFromVeh);
                    if (!string.IsNullOrEmpty(localizedVeh) && localizedVeh != "NULL") return localizedVeh;
                }

                string susGxt = $"CMOD_SUS_{modIndex}";
                string susLabel = GetLabelText(susGxt);
                if (!string.IsNullOrEmpty(susLabel) && susLabel != "NULL") return susLabel;

                string[] susFallbacks = new[] { "Lowered Suspension", "Street Suspension", "Sport Suspension", "Competition Suspension", "Race Suspension" };
                if (modIndex >= 0 && modIndex < susFallbacks.Length) return susFallbacks[modIndex];

                return $"Suspension #{modIndex + 1}";
            }

            if (modType == 16)
            {
                string labelFromVeh = GetModTextLabel(veh, 16, modIndex);
                if (!string.IsNullOrEmpty(labelFromVeh))
                {
                    string localizedVeh = GetLabelText(labelFromVeh);
                    if (!string.IsNullOrEmpty(localizedVeh) && localizedVeh != "NULL") return localizedVeh;
                }

                string armGxt = $"CMOD_ARM_{modIndex + 1}";
                string armLabel = GetLabelText(armGxt);
                if (!string.IsNullOrEmpty(armLabel) && armLabel != "NULL") return armLabel;

                return $"Armor Upgrade {((modIndex + 1) * 20)}%";
            }

            string label = GetModTextLabel(veh, modType, modIndex);
            if (!string.IsNullOrEmpty(label))
            {
                string localized = GetLabelText(label);
                if (!string.IsNullOrEmpty(localized) && localized != "NULL") return localized;
            }

            return $"{GetSlotName(veh, modType)} #{modIndex + 1}";
        }

        private void InitializeExtrasState(int veh)
        {
            _savedExtras.Clear();
            for (int i = 1; i <= 14; i++)
            {
                if (DoesExtraExist(veh, i))
                {
                    _savedExtras[i] = IsVehicleExtraTurnedOn(veh, i);
                }
            }
        }

        private void RestoreVisualExtras(int veh)
        {
            foreach (var kvp in _savedExtras)
            {
                if (DoesExtraExist(veh, kvp.Key))
                {
                    SetVehicleExtra(veh, kvp.Key, !kvp.Value);
                }
            }
        }

        private void SyncExtrasCheckboxes(int veh)
        {
            var extraItems = _extrasMenu.GetMenuItems();
            for (int i = 0; i < extraItems.Count; i++)
            {
                if (extraItems[i] is MenuCheckboxItem cb)
                {
                    string label = cb.Text.Replace("Extra #", "").Trim();
                    if (int.TryParse(label, out int extraId) && DoesExtraExist(veh, extraId))
                    {
                        bool isTurnedOn = IsVehicleExtraTurnedOn(veh, extraId);
                        cb.Checked = isTurnedOn;
                        _savedExtras[extraId] = isTurnedOn;
                    }
                }
            }
        }

        private async void TriggerHornAudition(int veh)
        {
            int session = ++_hornAuditionSession;
            _isAuditioningHorn = false;

            // Release the horn button input for a brief moment to allow GTA audio engine to finish the old sample
            await BaseScript.Delay(50);

            if (session != _hornAuditionSession) return;
            _isAuditioningHorn = true;

            while (_isAuditioningHorn && session == _hornAuditionSession)
            {
                int ped = PlayerPedId();
                int curVeh = GetVehiclePedIsIn(ped, false);
                if (curVeh == 0 || curVeh != veh || !_rootModsMenu.Visible)
                {
                    _isAuditioningHorn = false;
                    break;
                }

                // Emulate physical horn key press (INPUT_VEH_HORN = 86)
                EnableControlAction(0, 86, true);
                SetControlNormal(0, 86, 1.0f);
                SetControlNormal(2, 86, 1.0f);

                await BaseScript.Delay(0);
            }
        }

        private void UpdatePerfStats(int veh)
        {
            if (veh == 0 || !DoesEntityExist(veh))
            {
                _perfMenu.ShowVehicleStatsPanel = false;
                return;
            }

            uint hash = (uint)GetEntityModel(veh);

            float baseSpeed = Map(GetVehicleModelEstimatedMaxSpeed(hash), 0f, MAX_SPEED, 0f, 1f);
            float baseAccel = Map(GetVehicleModelAcceleration(hash), 0f, MAX_ACCEL, 0f, 1f);
            float baseBrakes = Map(GetVehicleModelMaxBraking(hash), 0f, MAX_BRAKES, 0f, 1f);
            float baseTraction = Map(GetVehicleModelMaxTraction(hash), 0f, MAX_TRACTION, 0f, 1f);

            int engineMod = GetVehicleMod(veh, 11);
            int brakesMod = GetVehicleMod(veh, 12);
            int transMod = GetVehicleMod(veh, 13);
            int suspMod = GetVehicleMod(veh, 15);
            bool hasTurbo = IsToggleModOn(veh, 18);

            float upSpeed = 0f;
            float upAccel = 0f;
            float upBrakes = 0f;
            float upTraction = 0f;

            if (engineMod >= 0)
            {
                upSpeed += (engineMod + 1) * 0.015f;
                upAccel += (engineMod + 1) * 0.035f;
            }

            if (hasTurbo)
            {
                upSpeed += 0.025f;
                upAccel += 0.08f;
            }

            if (transMod >= 0)
            {
                upAccel += (transMod + 1) * 0.025f;
            }

            if (brakesMod >= 0)
            {
                upBrakes += (brakesMod + 1) * 0.05f;
            }

            if (suspMod >= 0)
            {
                upTraction += (suspMod + 1) * 0.03f;
            }

            if (baseSpeed + upSpeed > 1.0f) upSpeed = Math.Max(0f, 1.0f - baseSpeed);
            if (baseAccel + upAccel > 1.0f) upAccel = Math.Max(0f, 1.0f - baseAccel);
            if (baseBrakes + upBrakes > 1.0f) upBrakes = Math.Max(0f, 1.0f - baseBrakes);
            if (baseTraction + upTraction > 1.0f) upTraction = Math.Max(0f, 1.0f - baseTraction);

            _perfMenu.ShowVehicleStatsPanel = true;
            _perfMenu.SetVehicleStats(baseSpeed, baseAccel, baseBrakes, baseTraction);
            _perfMenu.SetVehicleUpgradeStats(upSpeed, upAccel, upBrakes, upTraction);
        }

        private static float Map(float value, float inMin, float inMax, float outMin, float outMax)
        {
            if (inMax == inMin) return outMin;
            float result = (value - inMin) / (inMax - inMin) * (outMax - outMin) + outMin;
            if (result < outMin) return outMin;
            if (result > outMax) return outMax;
            return result;
        }

        private static void ResetVehicleToStock(int veh)
        {
            for (int i = 0; i <= 49; i++)
            {
                RemoveVehicleMod(veh, i);
                SetVehicleMod(veh, i, -1, false);
            }

            ToggleVehicleMod(veh, 18, false);
            ToggleVehicleMod(veh, 20, false);
            ToggleVehicleMod(veh, 22, false);

            SetVehicleLivery(veh, -1);
            SetVehicleWindowTint(veh, 0);

            for (int side = 0; side < 4; side++)
            {
                SetVehicleNeonLightEnabled(veh, side, false);
            }
        }
        #endregion

        #region Menu Building & Synchronization
        public void RebuildAllMenus(int veh)
        {
            _rootModsMenu.ClearMenuItems();
            bool isBike = IsThisModelABike((uint)GetEntityModel(veh));

            // 0. Mod Kit Selector
            int numKits = GetNumModKits(veh);
            if (numKits > 1)
            {
                var kitOptions = new List<string>();
                for (int k = 0; k < numKits; k++) kitOptions.Add($"Mod Kit {k + 1}");

                if (_currentModKit >= numKits) _currentModKit = 0;

                var modKitItem = new MenuListItem($"Mod Kit [{_currentModKit + 1}/{numKits}]", kitOptions, _currentModKit, "Select vehicle mod kit.")
                {
                    Label = $"[{_currentModKit + 1}/{numKits}]"
                };

                modKitItem.ItemData = new Action<int>((newKitIdx) =>
                {
                    _currentModKit = newKitIdx;
                    ResetVehicleToStock(veh);
                    SetVehicleModKit(veh, _currentModKit);
                    InitializeExtrasState(veh);
                    RebuildAllMenus(veh);
                });

                _rootModsMenu.AddMenuItem(modKitItem);
            }
            else
            {
                _currentModKit = 0;
                SetVehicleModKit(veh, 0);
            }

            // 1. Visual Submenu
            RebuildVisualMenu(veh);
            if (_visualMenu.Size > 0)
            {
                var visualItem = new MenuItem("Visual", "Body parts, aerodynamic and interior modifications.") { Label = "→→→" };
                _rootModsMenu.AddMenuItem(visualItem);
                MenuController.BindMenuItem(_rootModsMenu, _visualMenu, visualItem);
            }

            // 2. Wheels Submenu
            RebuildWheelsMenu(veh, isBike);
            var wheelsItem = new MenuItem("Wheels", "Custom rims, tyre smoke, and wheel upgrades.") { Label = "→→→" };
            _rootModsMenu.AddMenuItem(wheelsItem);
            MenuController.BindMenuItem(_rootModsMenu, _wheelsMenu, wheelsItem);

            // 3. Performance Submenu
            RebuildPerformanceMenu(veh);
            var perfItem = new MenuItem("Performance", "Engine, transmission, brakes, suspension, and turbo.") { Label = "→→→" };
            _rootModsMenu.AddMenuItem(perfItem);
            MenuController.BindMenuItem(_rootModsMenu, _perfMenu, perfItem);

            // 4. License Plates Submenu
            RebuildPlateMenu(veh);
            var plateSubItem = new MenuItem("License Plates", "Configure plate background style and custom text.") { Label = "→→→" };
            _rootModsMenu.AddMenuItem(plateSubItem);
            MenuController.BindMenuItem(_rootModsMenu, _plateMenu, plateSubItem);

            // 5. Liveries
            BuildLiveryItem(veh);

            // 6. Extras Submenu
            RebuildExtrasMenu(veh);
            if (_extrasMenu.Size > 0)
            {
                var extrasItem = new MenuItem("Extras", "Toggle secondary vehicle components.") { Label = "→→→" };
                _rootModsMenu.AddMenuItem(extrasItem);
                MenuController.BindMenuItem(_rootModsMenu, _extrasMenu, extrasItem);
            }

            // 7. Window Tint
            int currentTint = GetVehicleWindowTint(veh);
            int currentTintIdx = 0;
            for (int i = 0; i < WindowTints.Length; i++)
            {
                if (WindowTints[i].TintId == currentTint)
                {
                    currentTintIdx = i;
                    break;
                }
            }

            var tintOptions = WindowTints.Select(t => t.Name).ToList();
            var tintItem = new MenuListItem($"Window Tint [{currentTintIdx + 1}/{WindowTints.Length}]", tintOptions, currentTintIdx, "Choose window tint shading.")
            {
                Label = $"[{currentTintIdx + 1}/{WindowTints.Length}]"
            };
            tintItem.ItemData = new Action<int>((newIdx) =>
            {
                tintItem.Text = $"Window Tint [{newIdx + 1}/{WindowTints.Length}]";
                tintItem.Label = $"[{newIdx + 1}/{WindowTints.Length}]";
                SetVehicleWindowTint(veh, WindowTints[newIdx].TintId);
            });
            _rootModsMenu.AddMenuItem(tintItem);

            // 8. Neon Submenu
            BuildNeonSubmenu(veh);
            var neonBtn = new MenuItem("Neon", "Neon underglow tubes and colors.") { Label = "→→→" };
            _rootModsMenu.AddMenuItem(neonBtn);
            MenuController.BindMenuItem(_rootModsMenu, _neonMenu, neonBtn);

            // 9. Headlights Submenu
            BuildHeadlightsSubmenu(veh);
            var headlightsBtn = new MenuItem("Headlights", "Headlight toggle, presets, and custom colors.") { Label = "→→→" };
            _rootModsMenu.AddMenuItem(headlightsBtn);
            MenuController.BindMenuItem(_rootModsMenu, _headlightsMenu, headlightsBtn);

            // 10. Horns
            int hornCount = GetNumVehicleMods(veh, 14);
            if (hornCount > 0)
            {
                var hornOptions = new List<string>();
                for (int i = -1; i < hornCount; i++) hornOptions.Add(GetModName(veh, 14, i));

                int curHorn = GetVehicleMod(veh, 14);
                int curHornIdx = curHorn + 1;
                string hornSlotName = GetSlotName(veh, 14);

                _hornListItemRef = new MenuListItem($"{hornSlotName} [{curHornIdx + 1}/{hornOptions.Count}]", hornOptions, curHornIdx, "Select and preview vehicle horn sound.")
                {
                    Label = $"[{curHornIdx + 1}/{hornOptions.Count}]"
                };
                _hornListItemRef.ItemData = new Action<int>((newIdx) =>
                {
                    _hornListItemRef.Text = $"{hornSlotName} [{newIdx + 1}/{hornOptions.Count}]";
                    _hornListItemRef.Label = $"[{newIdx + 1}/{hornOptions.Count}]";

                    int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                    if (activeVeh != 0)
                    {
                        SetVehicleMod(activeVeh, 14, newIdx - 1, false);
                        TriggerHornAudition(activeVeh);
                    }
                });
                _rootModsMenu.AddMenuItem(_hornListItemRef);
            }
        }

        private static string FormatPlateText8(string text)
        {
            if (string.IsNullOrEmpty(text)) return "        ";
            if (text.Length >= 8) return text.Substring(0, 8);
            return text.PadRight(8, ' ');
        }

        private void SyncVehicleState(int veh)
        {
            if (_plateMenu.Size >= 2)
            {
                if (_plateMenu.GetMenuItems()[0] is MenuListItem styleItem)
                {
                    int currentPlate = GetVehicleNumberPlateTextIndex(veh);
                    if (currentPlate >= 0 && currentPlate < PlateTypeNames.Length)
                    {
                        styleItem.ListIndex = currentPlate;
                        styleItem.Text = $"Plate Style [{currentPlate + 1}/{PlateTypeNames.Length}]";
                        styleItem.Label = $"[{currentPlate + 1}/{PlateTypeNames.Length}]";
                    }
                }

                if (_plateMenu.GetMenuItems()[1] is MenuItem textItem)
                {
                    string plateText = GetVehicleNumberPlateText(veh);
                    textItem.Label = $"[{FormatPlateText8(plateText)}]";
                }
            }
        }
        #endregion

        #region Visual Category Logic
        private void RebuildVisualMenu(int veh)
        {
            _visualMenu.ClearMenuItems();

            for (int modType = 0; modType <= 49; modType++)
            {
                if ((modType >= 11 && modType <= 16) || modType == 18 || modType == 23 || modType == 24 || modType == 48)
                {
                    continue;
                }

                int count = GetNumVehicleMods(veh, modType);
                if (count <= 0) continue;

                int currentSlot = modType;
                string modName = GetSlotName(veh, currentSlot);

                var options = new List<string>();
                for (int i = -1; i < count; i++)
                {
                    options.Add(GetModName(veh, currentSlot, i));
                }

                int currentMod = GetVehicleMod(veh, currentSlot);
                int currentIndex = currentMod + 1;

                var listItem = new MenuListItem($"{modName} [{currentIndex + 1}/{options.Count}]", options, currentIndex, $"Select {modName.ToLower()}.")
                {
                    Label = $"[{currentIndex + 1}/{options.Count}]"
                };

                listItem.ItemData = new Action<int>((newIdx) =>
                {
                    listItem.Text = $"{modName} [{newIdx + 1}/{options.Count}]";
                    listItem.Label = $"[{newIdx + 1}/{options.Count}]";

                    int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                    if (activeVeh == 0) return;

                    int targetMod = newIdx - 1;
                    SetVehicleMod(activeVeh, currentSlot, targetMod, false);

                    if (targetMod == -1)
                    {
                        RestoreVisualExtras(activeVeh);
                    }
                    else
                    {
                        InitializeExtrasState(activeVeh);
                    }

                    SyncExtrasCheckboxes(activeVeh);
                });

                _visualMenu.AddMenuItem(listItem);
            }
        }
        #endregion

        #region Wheels Category Logic
        private void RebuildWheelsMenu(int veh, bool isBike)
        {
            _wheelsMenu.ClearMenuItems();

            MenuCheckboxItem customTiresCb = null;

            if (isBike)
            {
                SetVehicleWheelType(veh, 6);

                int frontCount = GetNumVehicleMods(veh, 23);
                var frontOptions = new List<string>();
                for (int i = -1; i < frontCount; i++) frontOptions.Add(GetModName(veh, 23, i));

                int currentFront = GetVehicleMod(veh, 23);
                int frontIndex = currentFront + 1;
                string frontSlotName = GetSlotName(veh, 23);

                var frontItem = new MenuListItem($"{frontSlotName} [{frontIndex + 1}/{frontOptions.Count}]", frontOptions, frontIndex, "Select front motorcycle rim.")
                {
                    Label = $"[{frontIndex + 1}/{frontOptions.Count}]"
                };
                frontItem.ItemData = new Action<int>((newIdx) =>
                {
                    frontItem.Text = $"{frontSlotName} [{newIdx + 1}/{frontOptions.Count}]";
                    frontItem.Label = $"[{newIdx + 1}/{frontOptions.Count}]";
                    bool isCustom = customTiresCb != null && customTiresCb.Checked;
                    SetVehicleMod(veh, 23, newIdx - 1, isCustom);
                });
                _wheelsMenu.AddMenuItem(frontItem);

                int rearCount = GetNumVehicleMods(veh, 24);
                var rearOptions = new List<string>();
                for (int i = -1; i < rearCount; i++) rearOptions.Add(GetModName(veh, 24, i));

                int currentRear = GetVehicleMod(veh, 24);
                int rearIndex = currentRear + 1;
                string rearSlotName = GetSlotName(veh, 24);

                var rearItem = new MenuListItem($"{rearSlotName} [{rearIndex + 1}/{rearOptions.Count}]", rearOptions, rearIndex, "Select rear motorcycle rim.")
                {
                    Label = $"[{rearIndex + 1}/{rearOptions.Count}]"
                };
                rearItem.ItemData = new Action<int>((newIdx) =>
                {
                    rearItem.Text = $"{rearSlotName} [{newIdx + 1}/{rearOptions.Count}]";
                    rearItem.Label = $"[{newIdx + 1}/{rearOptions.Count}]";
                    bool isCustom = customTiresCb != null && customTiresCb.Checked;
                    SetVehicleMod(veh, 24, newIdx - 1, isCustom);
                });
                _wheelsMenu.AddMenuItem(rearItem);
            }
            else
            {
                var categoryNames = CarWheelTypes.Select(w => w.Name).ToList();

                int rawWheelType = GetVehicleWheelType(veh);
                int selectedCategoryIdx = 0;
                for (int i = 0; i < CarWheelTypes.Length; i++)
                {
                    if (CarWheelTypes[i].Id == rawWheelType)
                    {
                        selectedCategoryIdx = i;
                        break;
                    }
                }

                int rimCount = GetNumVehicleMods(veh, 23);
                var rimOptions = new List<string>();
                for (int i = -1; i < rimCount; i++) rimOptions.Add(GetModName(veh, 23, i));

                int currentRim = GetVehicleMod(veh, 23);
                int currentRimIdx = currentRim + 1;

                var rimItem = new MenuListItem($"Rims [{currentRimIdx + 1}/{rimOptions.Count}]", rimOptions, currentRimIdx, "Select wheel model.")
                {
                    Label = $"[{currentRimIdx + 1}/{rimOptions.Count}]"
                };
                rimItem.ItemData = new Action<int>((newIdx) =>
                {
                    rimItem.Text = $"Rims [{newIdx + 1}/{rimItem.ListItems.Count}]";
                    rimItem.Label = $"[{newIdx + 1}/{rimItem.ListItems.Count}]";
                    bool isCustom = customTiresCb != null && customTiresCb.Checked;
                    SetVehicleMod(veh, 23, newIdx - 1, isCustom);
                });

                var typeItem = new MenuListItem($"Wheel Type [{selectedCategoryIdx + 1}/{CarWheelTypes.Length}]", categoryNames, selectedCategoryIdx, "Select rim category.")
                {
                    Label = $"[{selectedCategoryIdx + 1}/{CarWheelTypes.Length}]"
                };

                typeItem.ItemData = new Action<int>((newIdx) =>
                {
                    typeItem.Text = $"Wheel Type [{newIdx + 1}/{CarWheelTypes.Length}]";
                    typeItem.Label = $"[{newIdx + 1}/{CarWheelTypes.Length}]";

                    int mappedType = CarWheelTypes[newIdx].Id;
                    SetVehicleWheelType(veh, mappedType);

                    bool isCustom = customTiresCb != null && customTiresCb.Checked;
                    SetVehicleMod(veh, 23, -1, isCustom);

                    int newCount = GetNumVehicleMods(veh, 23);
                    var newRimOptions = new List<string>();
                    for (int i = -1; i < newCount; i++) newRimOptions.Add(GetModName(veh, 23, i));

                    rimItem.ListItems = newRimOptions;
                    rimItem.ListIndex = 0;
                    rimItem.Text = $"Rims [1/{newRimOptions.Count}]";
                    rimItem.Label = $"[1/{newRimOptions.Count}]";
                });

                _wheelsMenu.AddMenuItem(typeItem);
                _wheelsMenu.AddMenuItem(rimItem);
            }

            bool hasCustomTires = GetVehicleModVariation(veh, 23);
            customTiresCb = new MenuCheckboxItem("Custom Tires", "Apply custom tire lettering / design.", hasCustomTires)
            {
                ItemData = new Action<bool>((isChecked) =>
                {
                    int currentRim = GetVehicleMod(veh, 23);
                    SetVehicleMod(veh, 23, currentRim, isChecked);
                    if (isBike)
                    {
                        int currentRear = GetVehicleMod(veh, 24);
                        SetVehicleMod(veh, 24, currentRear, isChecked);
                    }
                })
            };
            _wheelsMenu.AddMenuItem(customTiresCb);

            bool isBulletproof = !GetVehicleTyresCanBurst(veh);
            var bpTiresCb = new MenuCheckboxItem("Bulletproof Tires", "Prevent tires from puncturing or bursting.", isBulletproof)
            {
                ItemData = new Action<bool>((isChecked) =>
                {
                    SetVehicleTyresCanBurst(veh, !isChecked);
                })
            };
            _wheelsMenu.AddMenuItem(bpTiresCb);

            ToggleVehicleMod(veh, 20, true);
            int curSmokeR = 0, curSmokeG = 0, curSmokeB = 0;
            GetVehicleTyreSmokeColor(veh, ref curSmokeR, ref curSmokeG, ref curSmokeB);

            int smokePresetIndex = 0;
            for (int i = 0; i < TyreSmokeColors.Length; i++)
            {
                if (TyreSmokeColors[i].R == curSmokeR && TyreSmokeColors[i].G == curSmokeG && TyreSmokeColors[i].B == curSmokeB)
                {
                    smokePresetIndex = i;
                    break;
                }
            }

            var smokeOptions = TyreSmokeColors.Select(c => c.Name).ToList();
            var smokeItem = new MenuListItem($"Tyre Smoke [{smokePresetIndex + 1}/{smokeOptions.Count}]", smokeOptions, smokePresetIndex, "Select burnout tyre smoke color.")
            {
                Label = $"[{smokePresetIndex + 1}/{smokeOptions.Count}]"
            };
            smokeItem.ItemData = new Action<int>((newIdx) =>
            {
                smokeItem.Text = $"Tyre Smoke [{newIdx + 1}/{smokeOptions.Count}]";
                smokeItem.Label = $"[{newIdx + 1}/{smokeOptions.Count}]";
                ColorPreset selected = TyreSmokeColors[newIdx];
                SetVehicleTyreSmokeColor(veh, selected.R, selected.G, selected.B);
            });
            _wheelsMenu.AddMenuItem(smokeItem);
        }
        #endregion

        #region Performance Category Logic
        private void RebuildPerformanceMenu(int veh)
        {
            _perfMenu.ClearMenuItems();

            AddPerformanceModItem(veh, 11); // Engine
            AddPerformanceModItem(veh, 12); // Brakes
            AddPerformanceModItem(veh, 13); // Transmission
            AddPerformanceModItem(veh, 15); // Suspension
            AddPerformanceModItem(veh, 16); // Armor

            bool hasTurbo = IsToggleModOn(veh, 18);
            string turboName = GetSlotName(veh, 18);
            var turboCb = new MenuCheckboxItem(turboName, "Install turbocharger for increased acceleration.", hasTurbo)
            {
                ItemData = new Action<bool>((isChecked) =>
                {
                    ToggleVehicleMod(veh, 18, isChecked);
                    UpdatePerfStats(veh);
                })
            };
            _perfMenu.AddMenuItem(turboCb);

            UpdatePerfStats(veh);
        }

        private void AddPerformanceModItem(int veh, int modType)
        {
            int count = GetNumVehicleMods(veh, modType);
            if (count <= 0) return;

            int currentSlot = modType;
            string slotName = GetSlotName(veh, currentSlot);

            var options = new List<string>();
            for (int i = -1; i < count; i++)
            {
                options.Add(GetModName(veh, currentSlot, i));
            }

            int currentMod = GetVehicleMod(veh, currentSlot);
            int currentIdx = currentMod + 1;

            var item = new MenuListItem($"{slotName} [{currentIdx + 1}/{options.Count}]", options, currentIdx, $"Select {slotName.ToLower()} upgrade level.")
            {
                Label = $"[{currentIdx + 1}/{options.Count}]"
            };

            item.ItemData = new Action<int>((newIdx) =>
            {
                item.Text = $"{slotName} [{newIdx + 1}/{options.Count}]";
                item.Label = $"[{newIdx + 1}/{options.Count}]";
                SetVehicleMod(veh, currentSlot, newIdx - 1, false);
                UpdatePerfStats(veh);
            });

            _perfMenu.AddMenuItem(item);
        }
        #endregion

        #region Neon & Headlights Lighting
        private void BuildNeonSubmenu(int veh)
        {
            _neonMenu.ClearMenuItems();
            _neonToggles.Clear();

            string[] sides = { "Left", "Right", "Front", "Back" };
            for (int i = 0; i < 4; i++)
            {
                int currentSide = i;
                var cb = new MenuCheckboxItem($"{sides[currentSide]} Neon", $"Toggle {sides[currentSide].ToLower()} underglow tube.", IsVehicleNeonLightEnabled(veh, currentSide))
                {
                    ItemData = new Action<bool>((isChecked) =>
                    {
                        int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                        if (activeVeh != 0) SetVehicleNeonLightEnabled(activeVeh, currentSide, isChecked);
                    })
                };
                _neonToggles.Add(cb);
                _neonMenu.AddMenuItem(cb);
            }

            BuildNeonCustomSubmenu(veh);
            var customNeonBtn = new MenuItem("Custom Color", "Custom HSV sliders and HEX code for neon.") { Label = "→→→" };
            _neonMenu.AddMenuItem(customNeonBtn);
            MenuController.BindMenuItem(_neonMenu, _neonCustomMenu, customNeonBtn);

            int curR = 0, curG = 0, curB = 0;
            GetVehicleNeonLightsColour(veh, ref curR, ref curG, ref curB);
            int presetIdx = FindNeonPresetIndex(curR, curG, curB);

            _neonPresetItem = new MenuListItem($"Neon Color [{presetIdx + 1}/{NeonColors.Length}]", NeonPresetNames, presetIdx, "Select underglow neon preset.") { Label = $"[{presetIdx + 1}/{NeonColors.Length}]" };
            _neonPresetItem.ItemData = new Action<int>((newIdx) =>
            {
                _neonPresetItem.Text = $"Neon Color [{newIdx + 1}/{NeonColors.Length}]"; _neonPresetItem.Label = $"[{newIdx + 1}/{NeonColors.Length}]";
                int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                if (activeVeh != 0)
                {
                    ColorPreset col = NeonColors[newIdx];
                    SetVehicleNeonLightsColour(activeVeh, col.R, col.G, col.B);
                }
            });
            _neonMenu.AddMenuItem(_neonPresetItem);
        }

        private void BuildNeonCustomSubmenu(int veh)
        {
            _neonCustomMenu.ClearMenuItems();

            int r = 255, g = 255, b = 255;
            GetVehicleNeonLightsColour(veh, ref r, ref g, ref b);
            RgbToHsv(r, g, b, out int h, out int s, out int v);

            string hexStr = $"#{r:X2}{g:X2}{b:X2}";
            _neonHexBtn = new MenuItem("Enter HEX Code", "Input hex color string for neon.") { Label = $"[{hexStr}]" };

            _neonHueItem = new MenuListItem("Hue", HueSteps, h, "Adjust color hue.") { ShowColorPanel = true, ColorPanelColorType = MenuListItem.ColorPanelType.Hue };
            _neonSatItem = new MenuListItem("Saturation", PercentSteps, s, "Adjust color saturation.") { ShowColorPanel = true, ColorPanelColorType = MenuListItem.ColorPanelType.Saturation };
            _neonValItem = new MenuListItem("Brightness", PercentSteps, v, "Adjust color brightness.") { ShowColorPanel = true, ColorPanelColorType = MenuListItem.ColorPanelType.Lightness };

            _neonHexBtn.ItemData = new Action(async () =>
            {
                string result = await PromptKeyboardInput(hexStr, 7);
                if (!string.IsNullOrEmpty(result))
                {
                    result = result.Replace("#", "").Trim();
                    if (result.Length == 6 && int.TryParse(result, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int hexVal))
                    {
                        int newR = (hexVal >> 16) & 0xFF, newG = (hexVal >> 8) & 0xFF, newB = hexVal & 0xFF;
                        int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                        if (activeVeh != 0) SetVehicleNeonLightsColour(activeVeh, newR, newG, newB);

                        RgbToHsv(newR, newG, newB, out int nH, out int nS, out int nV);
                        _neonHexBtn.Label = $"[#{newR:X2}{newG:X2}{newB:X2}]";
                        _neonHueItem.ListIndex = nH;
                        _neonSatItem.ListIndex = nS;
                        _neonValItem.ListIndex = nV;
                    }
                }
            });

            Action updateHsv = () =>
            {
                int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                if (activeVeh == 0) return;

                int cH = _neonHueItem.ListIndex, cS = _neonSatItem.ListIndex, cV = _neonValItem.ListIndex;
                HsvToRgb(cH, cS, cV, out int cR, out int cG, out int cB);
                SetVehicleNeonLightsColour(activeVeh, cR, cG, cB);
                _neonHexBtn.Label = $"[#{cR:X2}{cG:X2}{cB:X2}]";
            };

            _neonHueItem.ItemData = new Action<int>((newH) => { updateHsv(); });
            _neonSatItem.ItemData = new Action<int>((newS) => { updateHsv(); });
            _neonValItem.ItemData = new Action<int>((newV) => { updateHsv(); });

            _neonCustomMenu.AddMenuItem(_neonHexBtn);
            _neonCustomMenu.AddMenuItem(_neonHueItem);
            _neonCustomMenu.AddMenuItem(_neonSatItem);
            _neonCustomMenu.AddMenuItem(_neonValItem);
        }

        private void BuildHeadlightsSubmenu(int veh)
        {
            _headlightsMenu.ClearMenuItems();

            bool isXenonOn = IsToggleModOn(veh, 22);
            _xenonToggle = new MenuCheckboxItem("Headlights Toggle", "Toggle xenon headlights system.", isXenonOn)
            {
                ItemData = new Action<bool>((isChecked) =>
                {
                    int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                    if (activeVeh != 0) ToggleVehicleMod(activeVeh, 22, isChecked);
                })
            };
            _headlightsMenu.AddMenuItem(_xenonToggle);

            BuildHeadlightsCustomSubmenu(veh);
            var customHeadlightsBtn = new MenuItem("Custom Color", "Custom HSV sliders and HEX code for headlights.") { Label = "→→→" };
            _headlightsMenu.AddMenuItem(customHeadlightsBtn);
            MenuController.BindMenuItem(_headlightsMenu, _headlightsCustomMenu, customHeadlightsBtn);

            int curXenonCol = GetVehicleXenonLightsColour(veh);
            int selectedIdx = 0;
            if (curXenonCol >= 0 && curXenonCol < 13) selectedIdx = curXenonCol + 1;
            else if (curXenonCol == 255) selectedIdx = 0;

            _xenonPresetItem = new MenuListItem($"Headlight Color [{selectedIdx + 1}/{XenonPresetNames.Count}]", XenonPresetNames, selectedIdx, "Select headlight color preset.")
            {
                Label = $"[{selectedIdx + 1}/{XenonPresetNames.Count}]"
            };
            _xenonPresetItem.ItemData = new Action<int>((newIdx) =>
            {
                _xenonPresetItem.Text = $"Headlight Color [{newIdx + 1}/{XenonPresetNames.Count}]";
                _xenonPresetItem.Label = $"[{newIdx + 1}/{XenonPresetNames.Count}]";

                int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                if (activeVeh != 0)
                {
                    ToggleVehicleMod(activeVeh, 22, true);
                    if (_xenonToggle != null) _xenonToggle.Checked = true;

                    ClearVehicleXenonLightsCustomColor(activeVeh);

                    if (newIdx == 0) SetVehicleXenonLightsColour(activeVeh, 255);
                    else SetVehicleXenonLightsColour(activeVeh, newIdx - 1);
                }
            });
            _headlightsMenu.AddMenuItem(_xenonPresetItem);
        }

        private void BuildHeadlightsCustomSubmenu(int veh)
        {
            _headlightsCustomMenu.ClearMenuItems();

            int r = 255, g = 255, b = 255;
            GetVehicleXenonLightsCustomColor(veh, ref r, ref g, ref b);
            RgbToHsv(r, g, b, out int h, out int s, out int v);

            string hexStr = $"#{r:X2}{g:X2}{b:X2}";
            _xenonHexBtn = new MenuItem("Enter HEX Code", "Input hex color string for headlights.") { Label = $"[{hexStr}]" };

            _xenonHueItem = new MenuListItem("Hue", HueSteps, h, "Adjust color hue.") { ShowColorPanel = true, ColorPanelColorType = MenuListItem.ColorPanelType.Hue };
            _xenonSatItem = new MenuListItem("Saturation", PercentSteps, s, "Adjust color saturation.") { ShowColorPanel = true, ColorPanelColorType = MenuListItem.ColorPanelType.Saturation };
            _xenonValItem = new MenuListItem("Brightness", PercentSteps, v, "Adjust color brightness.") { ShowColorPanel = true, ColorPanelColorType = MenuListItem.ColorPanelType.Lightness };

            _xenonHexBtn.ItemData = new Action(async () =>
            {
                string result = await PromptKeyboardInput(hexStr, 7);
                if (!string.IsNullOrEmpty(result))
                {
                    result = result.Replace("#", "").Trim();
                    if (result.Length == 6 && int.TryParse(result, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int hexVal))
                    {
                        int newR = (hexVal >> 16) & 0xFF, newG = (hexVal >> 8) & 0xFF, newB = hexVal & 0xFF;
                        int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                        if (activeVeh != 0)
                        {
                            ToggleVehicleMod(activeVeh, 22, true);
                            if (_xenonToggle != null) _xenonToggle.Checked = true;
                            SetVehicleXenonLightsCustomColor(activeVeh, newR, newG, newB);
                        }

                        RgbToHsv(newR, newG, newB, out int nH, out int nS, out int nV);
                        _xenonHexBtn.Label = $"[#{newR:X2}{newG:X2}{newB:X2}]";
                        _xenonHueItem.ListIndex = nH;
                        _xenonSatItem.ListIndex = nS;
                        _xenonValItem.ListIndex = nV;
                    }
                }
            });

            Action updateHsv = () =>
            {
                int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                if (activeVeh == 0) return;

                int cH = _xenonHueItem.ListIndex, cS = _xenonSatItem.ListIndex, cV = _xenonValItem.ListIndex;
                HsvToRgb(cH, cS, cV, out int cR, out int cG, out int cB);
                ToggleVehicleMod(activeVeh, 22, true);
                if (_xenonToggle != null) _xenonToggle.Checked = true;
                SetVehicleXenonLightsCustomColor(activeVeh, cR, cG, cB);
                _xenonHexBtn.Label = $"[#{cR:X2}{cG:X2}{cB:X2}]";
            };

            _xenonHueItem.ItemData = new Action<int>((newH) => { updateHsv(); });
            _xenonSatItem.ItemData = new Action<int>((newS) => { updateHsv(); });
            _xenonValItem.ItemData = new Action<int>((newV) => { updateHsv(); });

            _headlightsCustomMenu.AddMenuItem(_xenonHexBtn);
            _headlightsCustomMenu.AddMenuItem(_xenonHueItem);
            _headlightsCustomMenu.AddMenuItem(_xenonSatItem);
            _headlightsCustomMenu.AddMenuItem(_xenonValItem);
        }
        #endregion

        #region License Plates Submenu Logic
        private void RebuildPlateMenu(int veh)
        {
            _plateMenu.ClearMenuItems();

            int currentPlate = GetVehicleNumberPlateTextIndex(veh);
            if (currentPlate < 0 || currentPlate >= PlateTypeNames.Length) currentPlate = 0;

            var styleItem = new MenuListItem($"Plate Style [{currentPlate + 1}/{PlateTypeNames.Length}]", PlateTypeNames.ToList(), currentPlate, "Choose license plate background design.")
            {
                Label = $"[{currentPlate + 1}/{PlateTypeNames.Length}]"
            };
            styleItem.ItemData = new Action<int>((newIdx) =>
            {
                styleItem.Text = $"Plate Style [{newIdx + 1}/{PlateTypeNames.Length}]";
                styleItem.Label = $"[{newIdx + 1}/{PlateTypeNames.Length}]";
                SetVehicleNumberPlateTextIndex(veh, newIdx);
            });
            _plateMenu.AddMenuItem(styleItem);

            string currentPlateText = GetVehicleNumberPlateText(veh) ?? "";
            var textItem = new MenuItem("Plate Text", "Set custom text on license plate (max 8 chars, A-Z, 0-9).")
            {
                Label = $"[{FormatPlateText8(currentPlateText)}]"
            };

            textItem.ItemData = new Action(async () =>
            {
                int currentVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                if (currentVeh == 0) return;

                string initialText = GetVehicleNumberPlateText(currentVeh) ?? "";
                string result = await PromptKeyboardInput(initialText, 8);

                if (result != null)
                {
                    string sanitized = new string(result.ToUpper()
                        .Where(c => (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == ' ')
                        .ToArray());

                    string finalPlate = FormatPlateText8(sanitized);

                    if (!NetworkHasControlOfEntity(currentVeh))
                    {
                        NetworkRequestControlOfEntity(currentVeh);
                    }

                    SetVehicleNumberPlateText(currentVeh, finalPlate);
                    textItem.Label = $"[{finalPlate}]";
                }
            });

            _plateMenu.AddMenuItem(textItem);
        }

        private static async Task<string> PromptKeyboardInput(string defaultText, int maxLength)
        {
            AddTextEntry("VMENU2_ENTER_PLATE", "Enter Input Text (Max " + maxLength + " Characters):");
            DisplayOnscreenKeyboard(1, "VMENU2_ENTER_PLATE", "", defaultText ?? "", "", "", "", maxLength);

            Main.IsKeyboardActive = true;
            int status = 0;
            while ((status = UpdateOnscreenKeyboard()) == 0) await BaseScript.Delay(0);
            while (IsDisabledControlPressed(0, 201) || IsControlPressed(0, 201) || IsDisabledControlPressed(2, 201) || IsControlPressed(2, 201)) await BaseScript.Delay(0);
            await BaseScript.Delay(100);
            Main.IsKeyboardActive = false;

            return (status == 1) ? GetOnscreenKeyboardResult() : null;
        }
        #endregion

        #region Liveries & Extras Logic
        private void BuildLiveryItem(int veh)
        {
            int modCount = GetNumVehicleMods(veh, 48);
            if (modCount > 0)
            {
                var options = new List<string>();
                for (int i = -1; i < modCount; i++) options.Add(GetModName(veh, 48, i));

                int cur = GetVehicleMod(veh, 48);
                int curIdx = cur + 1;
                string liverySlotName = GetSlotName(veh, 48);

                var item = new MenuListItem($"{liverySlotName} [{curIdx + 1}/{options.Count}]", options, curIdx, "Select livery paint decal.")
                {
                    Label = $"[{curIdx + 1}/{options.Count}]"
                };
                item.ItemData = new Action<int>((newIdx) =>
                {
                    item.Text = $"{liverySlotName} [{newIdx + 1}/{options.Count}]";
                    item.Label = $"[{newIdx + 1}/{options.Count}]";
                    SetVehicleMod(veh, 48, newIdx - 1, false);
                });
                _rootModsMenu.AddMenuItem(item);
                return;
            }

            int nativeCount = GetVehicleLiveryCount(veh);
            if (nativeCount > 0)
            {
                var options = new List<string> { "None" };
                for (int i = 0; i < nativeCount; i++)
                {
                    string label = GetLiveryName(veh, i);
                    string localized = GetLabelText(label);
                    options.Add((!string.IsNullOrEmpty(localized) && localized != "NULL") ? localized : $"Livery #{i + 1}");
                }

                int cur = GetVehicleLivery(veh);
                int curIdx = cur <= 0 ? 0 : cur;

                var item = new MenuListItem($"Livery [{curIdx + 1}/{options.Count}]", options, curIdx, "Select vehicle body wrap.")
                {
                    Label = $"[{curIdx + 1}/{options.Count}]"
                };
                item.ItemData = new Action<int>((newIdx) =>
                {
                    item.Text = $"Livery [{newIdx + 1}/{options.Count}]";
                    item.Label = $"[{newIdx + 1}/{options.Count}]";
                    SetVehicleLivery(veh, newIdx == 0 ? -1 : newIdx);
                });
                _rootModsMenu.AddMenuItem(item);
            }
        }

        private void RebuildExtrasMenu(int veh)
        {
            _extrasMenu.ClearMenuItems();

            for (int i = 1; i <= 14; i++)
            {
                int currentExtra = i;
                if (!DoesExtraExist(veh, currentExtra)) continue;

                bool isTurnedOn = IsVehicleExtraTurnedOn(veh, currentExtra);
                var cb = new MenuCheckboxItem($"Extra #{currentExtra}", $"Toggle extra component #{currentExtra}.", isTurnedOn)
                {
                    ItemData = new Action<bool>((isChecked) =>
                    {
                        int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                        if (activeVeh != 0)
                        {
                            _savedExtras[currentExtra] = isChecked;
                            SetVehicleExtra(activeVeh, currentExtra, !isChecked);
                        }
                    })
                };
                _extrasMenu.AddMenuItem(cb);
            }
        }
        #endregion

        #region Helpers & Conversions
        private static int FindNeonPresetIndex(int r, int g, int b)
        {
            for (int i = 0; i < NeonColors.Length; i++)
            {
                if (NeonColors[i].R == r && NeonColors[i].G == g && NeonColors[i].B == b) return i;
            }
            return 0;
        }

        private static void RgbToHsv(int r, int g, int b, out int h, out int s, out int v)
        {
            float rF = r / 255f, gF = g / 255f, bF = b / 255f;
            float max = Math.Max(rF, Math.Max(gF, bF)), min = Math.Min(rF, Math.Min(gF, bF));
            float delta = max - min;
            float hF = 0;

            if (delta > 0)
            {
                if (max == rF) hF = 60f * (((gF - bF) / delta) % 6f);
                else if (max == gF) hF = 60f * (((bF - rF) / delta) + 2f);
                else hF = 60f * (((rF - gF) / delta) + 4f);
            }
            if (hF < 0) hF += 360f;

            h = (int)Math.Round(hF) % 360;
            s = (int)Math.Round((max == 0 ? 0 : (delta / max)) * 100f);
            v = (int)Math.Round(max * 100f);
        }

        private static void HsvToRgb(int h, int s, int v, out int r, out int g, out int b)
        {
            float sF = s / 100f, vF = v / 100f;
            float c = vF * sF;
            float x = c * (1 - Math.Abs(((h / 60f) % 2) - 1));
            float m = vF - c;

            float rF = 0, gF = 0, bF = 0;
            if (h >= 0 && h < 60) { rF = c; gF = x; }
            else if (h >= 60 && h < 120) { rF = x; gF = c; }
            else if (h >= 120 && h < 180) { gF = c; bF = x; }
            else if (h >= 180 && h < 240) { gF = x; bF = c; }
            else if (h >= 240 && h < 300) { rF = x; bF = c; }
            else if (h >= 300 && h < 360) { rF = c; bF = x; }

            r = (int)Math.Round((rF + m) * 255f);
            g = (int)Math.Round((gF + m) * 255f);
            b = (int)Math.Round((bF + m) * 255f);
        }
        #endregion
    }
}