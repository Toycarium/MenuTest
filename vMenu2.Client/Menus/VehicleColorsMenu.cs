using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CitizenFX.Core;
using static CitizenFX.Core.Native.API;
using MenuAPI;

namespace vMenu2.Client.Menus
{
    /// <summary>
    /// Handles full vehicle respray, factory presets, custom user-saved color palettes with KVP persistence,
    /// inline single and dual-color swatches, and vehicle finish shaders.
    /// Pure non-generic implementation ensuring 100% Mono JIT verification compatibility in FiveM.
    /// </summary>
    public class VehicleColorsMenu
    {
        #region Internal Data Structures
        public struct ColorData
        {
            public int Id;
            public string Name;
            public ColorData(int id, string name) { Id = id; Name = name; }
        }

        public class SavedColorPreset
        {
            public string PresetName;
            public string VehicleLabel;
            public uint VehicleModelHash;

            public bool IsPrimaryCustom;
            public int PrimaryColorId;
            public int PrimaryR;
            public int PrimaryG;
            public int PrimaryB;
            public int PrimaryPaintType;

            public bool IsSecondaryCustom;
            public int SecondaryColorId;
            public int SecondaryR;
            public int SecondaryG;
            public int SecondaryB;
            public int SecondaryPaintType;

            public int PearlescentColorId;
            public int WheelColorId;
            public int InteriorColorId;
            public int DashboardColorId;
        }

        public class SavedSingleColor
        {
            public string ColorName;
            public int ColorId; // -1 if custom RGB
            public int R;
            public int G;
            public int B;
            public int PaintType; // 1: Metallic, 3: Matte, 4: Metal, 5: Chrome
        }
        #endregion

        #region Properties & Fields
        private const string KVP_PRESETS_KEY = "vmenu2_saved_color_presets";
        private const string KVP_SAVED_COLORS_KEY = "vmenu2_saved_single_colors";

        private Menu _rootColorsMenu;
        private Menu _savedPresetsMenu;
        private Menu _savedColorsMenu;
        private Menu _primaryMenu, _primaryCustomMenu;
        private Menu _secondaryMenu, _secondaryCustomMenu;
        private Menu _pearlMenu, _wheelColorMenu, _interiorMenu, _dashboardMenu;

        private readonly List<Menu> _allColorMenus = new List<Menu>();
        private readonly List<SavedColorPreset> _savedPresetsList = new List<SavedColorPreset>();
        private readonly List<SavedSingleColor> _savedColorsList = new List<SavedSingleColor>();

        private int _currentVehicle = 0;
        private bool _isSyncing = false;
        private bool _filterByCurrentVehicle = false;
        private bool _isConfirmingDelete = false;
        private bool _isListeningForPresetsInput = false;
        private bool _isListeningForColorsInput = false;
        private int _lastDeleteDialogTime = 0;

        // Context tracker for applying single saved color (0 = Primary, 1 = Secondary)
        private int _activeTargetColorZone = 0;

        // Pearlescent state cache to protect custom pearl layers across palette and finish changes
        private int _cachedPearlescent = 0;

        // Root Preset Items References
        private MenuListItem _comboListItem;
        private MenuItem _savedPresetsBtn;

        // Primary Submenu References
        private MenuItem _primSavedColorsBtn;

        // Secondary Submenu References
        private MenuItem _secSavedColorsBtn;

        // Custom Primary References
        private MenuItem _primHexBtn;
        private MenuListItem _primPaintTypeItem;
        private MenuListItem _primHueItem;
        private MenuListItem _primSatItem;
        private MenuListItem _primValItem;

        // Custom Secondary References
        private MenuItem _secHexBtn;
        private MenuListItem _secPaintTypeItem;
        private MenuListItem _secHueItem;
        private MenuListItem _secSatItem;
        private MenuListItem _secValItem;

        // Paint Finish Type Constants
        private static readonly int[] AvailablePaintTypes = new int[] { 1, 3, 4, 5 };
        private static readonly List<string> PaintTypeNames = new List<string>() { "Metallic", "Matte", "Metal", "Chrome" };

        private static readonly List<string> HueSteps = CreateFormattedSteps(360, "°");
        private static readonly List<string> PercentSteps = CreateFormattedSteps(101, "%");
        #endregion

        #region Palettes Database & Name Lists
        // 1. Metallic Palette (87 Colors)
        private static readonly List<ColorData> MetallicColors = new List<ColorData>()
        {
            new ColorData(134, "White"), new ColorData(111, "Ice White"), new ColorData(112, "Frost White"), new ColorData(5, "Bluish Silver"),
            new ColorData(4, "Silver"), new ColorData(6, "Rolled Steel"), new ColorData(7, "Shadow Silver"), new ColorData(10, "Cast Iron Silver"),
            new ColorData(3, "Dark Steel"), new ColorData(8, "Stone Silver"), new ColorData(9, "Midnight Silver"), new ColorData(2, "Black Steel"),
            new ColorData(11, "Anthracite"), new ColorData(1, "Graphite"), new ColorData(0, "Black"), new ColorData(147, "Carbon Black"),
            new ColorData(136, "Salmon Pink"), new ColorData(135, "Hot Pink"), new ColorData(137, "Pfister Pink"), new ColorData(28, "Torino Red"),
            new ColorData(35, "Candy Red"), new ColorData(150, "Lava Red"), new ColorData(27, "Red"), new ColorData(29, "Formula Red"),
            new ColorData(30, "Blaze Red"), new ColorData(31, "Grace Red"), new ColorData(32, "Garnet Red"), new ColorData(33, "Sunset Red"),
            new ColorData(34, "Cabernet Red"), new ColorData(143, "Wine Red"), new ColorData(138, "Bright Orange"), new ColorData(38, "Orange"),
            new ColorData(36, "Sunrise Orange"), new ColorData(89, "Race Yellow"), new ColorData(88, "Yellow"), new ColorData(91, "Dew Yellow"),
            new ColorData(144, "Hunter Green"), new ColorData(139, "Leafy Green"), new ColorData(92, "Lime"), new ColorData(125, "Securicor Green"),
            new ColorData(54, "Gasoline Green"), new ColorData(53, "Green"), new ColorData(52, "Olive Green"), new ColorData(51, "Sea Green"),
            new ColorData(50, "Racing Green"), new ColorData(49, "Dark Green"), new ColorData(67, "Diamond Blue"), new ColorData(157, "Epsilon Blue"),
            new ColorData(140, "Azure Blue"), new ColorData(70, "Ultra Blue"), new ColorData(68, "Surf Blue"), new ColorData(74, "Light Blue"),
            new ColorData(65, "Mariner Blue"), new ColorData(69, "Nautical Blue"), new ColorData(63, "Saxon Blue"), new ColorData(66, "Harbor Blue"),
            new ColorData(73, "Racing Blue"), new ColorData(64, "Blue"), new ColorData(72, "Spinnaker Blue"), new ColorData(61, "Galaxy Blue"),
            new ColorData(62, "Dark Blue"), new ColorData(146, "Very Dark Blue"), new ColorData(141, "Midnight Blue"), new ColorData(145, "Purple"),
            new ColorData(71, "Schafter Purple"), new ColorData(142, "Midnight Purple"), new ColorData(107, "Cream"), new ColorData(106, "Bleached Brown"),
            new ColorData(105, "Sandy Brown"), new ColorData(99, "Straw Brown"), new ColorData(93, "Champagne"), new ColorData(102, "Woodbeech Brown"),
            new ColorData(37, "Gold"), new ColorData(90, "Bronze"), new ColorData(100, "Moss Brown"), new ColorData(98, "Saddle Brown"),
            new ColorData(97, "Maple Brown"), new ColorData(94, "Feltzer Brown"), new ColorData(95, "Creek Brown"), new ColorData(104, "Sienna Brown"),
            new ColorData(103, "Beechwood Brown"), new ColorData(101, "Biston Brown"), new ColorData(96, "Chocolate Brown")
        };

        // 2. Util Palette (25 Colors)
        private static readonly List<ColorData> UtilColors = new List<ColorData>()
        {
            new ColorData(122, "Off White"), new ColorData(18, "Silver"), new ColorData(156, "Alloy Silver"), new ColorData(20, "Shadow Silver"),
            new ColorData(19, "Gun Metal"), new ColorData(17, "Dark Silver"), new ColorData(16, "Black Poly"), new ColorData(15, "Black"),
            new ColorData(44, "Bright Red"), new ColorData(43, "Red"), new ColorData(45, "Garnet Red"), new ColorData(160, "Vanilla Yellow"),
            new ColorData(57, "Green"), new ColorData(56, "Dark Green"), new ColorData(78, "Sea Foam Blue"), new ColorData(127, "Police Car Blue"),
            new ColorData(81, "Bright Blue"), new ColorData(80, "Maui Blue"), new ColorData(79, "Lightning Blue"), new ColorData(77, "Blue"),
            new ColorData(75, "Dark Blue"), new ColorData(76, "Midnight Blue"), new ColorData(110, "Light Brown"), new ColorData(109, "Medium Brown"),
            new ColorData(108, "Brown")
        };

        // 3. Worn Palette (25 Colors)
        private static readonly List<ColorData> WornColors = new List<ColorData>()
        {
            new ColorData(132, "White"), new ColorData(121, "Off White"), new ColorData(24, "Silver"), new ColorData(23, "Silver Gray"),
            new ColorData(25, "Blue Silver"), new ColorData(26, "Shadow Silver"), new ColorData(22, "Graphite"), new ColorData(21, "Black"),
            new ColorData(47, "Golden Red"), new ColorData(46, "Red"), new ColorData(48, "Dark Red"), new ColorData(126, "Taxi Yellow"),
            new ColorData(124, "Coral Orange"), new ColorData(130, "Light Orange"), new ColorData(123, "Orange"), new ColorData(60, "Sea Wash"),
            new ColorData(59, "Green"), new ColorData(58, "Dark Green"), new ColorData(87, "Light Blue"), new ColorData(86, "Blue"),
            new ColorData(85, "Dark Blue"), new ColorData(113, "Honey Beige"), new ColorData(116, "Straw Beige"), new ColorData(114, "Brown"),
            new ColorData(115, "Dark Brown")
        };

        // 4. Matte Palette (22 Colors)
        private static readonly List<ColorData> MatteColors = new List<ColorData>()
        {
            new ColorData(131, "Ice White"), new ColorData(14, "Light Gray"), new ColorData(13, "Gray"), new ColorData(12, "Black"),
            new ColorData(39, "Red"), new ColorData(40, "Dark Red"), new ColorData(41, "Orange"), new ColorData(42, "Yellow"),
            new ColorData(55, "Lime Green"), new ColorData(133, "Olive Army Green"), new ColorData(152, "Olive Drab"), new ColorData(128, "Green"),
            new ColorData(155, "Foliage Green"), new ColorData(151, "Forest Green"), new ColorData(83, "Blue"), new ColorData(82, "Dark Blue"),
            new ColorData(84, "Midnight Blue"), new ColorData(148, "Schafter Purple"), new ColorData(149, "Midnight Purple"), new ColorData(154, "Desert Tan"),
            new ColorData(129, "Brown"), new ColorData(153, "Dark Earth")
        };

        // 5. Metal Palette (6 Colors)
        private static readonly List<ColorData> MetalColors = new List<ColorData>()
        {
            new ColorData(117, "Brushed Steel"), new ColorData(118, "Brushed Black Steel"),
            new ColorData(119, "Brushed Aluminium"), new ColorData(158, "Pure Gold"),
            new ColorData(159, "Brushed Gold"), new ColorData(120, "Chrome")
        };

        // 6. Chameleon Palette (82 Colors, Slot 195 mapped to 243)
        private static readonly List<ColorData> ChameleonColors = new List<ColorData>()
        {
            new ColorData(161, "Anodized Red Pearl"), new ColorData(162, "Anodized Burgundy Pearl"), new ColorData(163, "Anodized Purple Pearl"),
            new ColorData(164, "Anodized Blue Pearl"), new ColorData(165, "Anodized Green Pearl"), new ColorData(166, "Anodized Lime Pearl"),
            new ColorData(167, "Anodized Copper Pearl"), new ColorData(168, "Anodized Bronze Pearl"), new ColorData(169, "Anodized Champagne Pearl"),
            new ColorData(170, "Anodized Gold Pearl"), new ColorData(171, "Green/Blue Flip"), new ColorData(172, "Green/Red Flip"),
            new ColorData(173, "Green/Brown Flip"), new ColorData(174, "Green/Turquoise Flip"), new ColorData(175, "Green/Purple Flip"),
            new ColorData(176, "Teal/Purple Flip"), new ColorData(177, "Turquoise/Red Flip"), new ColorData(178, "Turquoise/Purple Flip"),
            new ColorData(179, "Cyan/Red Flip"), new ColorData(180, "Blue/Pink Flip"), new ColorData(181, "Blue/Green Flip"),
            new ColorData(182, "Purple/Red Flip"), new ColorData(183, "Purple/Green Flip"), new ColorData(184, "Magenta/Green Flip"),
            new ColorData(185, "Magenta/Yellow Flip"), new ColorData(186, "Burgundy/Green Flip"), new ColorData(187, "Magenta/Cyan Flip"),
            new ColorData(188, "Copper/Purple Flip"), new ColorData(189, "Magenta/Orange Flip"), new ColorData(190, "Red/Orange Flip"),
            new ColorData(191, "Orange/Purple Flip"), new ColorData(192, "Orange/Blue Flip"), new ColorData(193, "White/Purple Flip"),
            new ColorData(194, "Red Rainbow Flip"), new ColorData(243, "Blue Rainbow Flip"), new ColorData(196, "Dark Green Pearl"),
            new ColorData(197, "Dark Teal Pearl"), new ColorData(198, "Dark Blue Pearl"), new ColorData(199, "Dark Purple Pearl"),
            new ColorData(200, "Oil Slick Pearl"), new ColorData(201, "Light Green Pearl"), new ColorData(202, "Light Blue Pearl"),
            new ColorData(203, "Light Purple Pearl"), new ColorData(204, "Light Pink Pearl"), new ColorData(205, "Off White Pearl"),
            new ColorData(206, "Soft Pink Pearl"), new ColorData(207, "Pastel Yellow Pearl"), new ColorData(208, "Pastel Green Pearl"),
            new ColorData(209, "Baby Blue Pearl"), new ColorData(210, "Cream Pearl"), new ColorData(211, "White Prismatic Pearl"),
            new ColorData(212, "Graphite Prismatic Pearl"), new ColorData(213, "Blue Prismatic Pearl"), new ColorData(214, "Purple Prismatic Pearl"),
            new ColorData(215, "Pink Prismatic Pearl"), new ColorData(216, "Red Prismatic Pearl"), new ColorData(217, "Green Prismatic Pearl"),
            new ColorData(218, "Black Prismatic Pearl"), new ColorData(219, "Black Oil Spill Prismatic"), new ColorData(220, "Black Rainbow Prismatic"),
            new ColorData(221, "Dark Holographic"), new ColorData(222, "Light Holographic"), new ColorData(223, "Anodized Monochrome"),
            new ColorData(224, "Day Night Flip"), new ColorData(225, "Verlierer Flip"), new ColorData(226, "Anodized Sprunk"),
            new ColorData(227, "Vice City Flip"), new ColorData(228, "Synthwave Pearl"), new ColorData(229, "Seasons Flip"),
            new ColorData(230, "TBoGT Pearl"), new ColorData(231, "Bubblegum Pearl"), new ColorData(232, "Rainbow Prismatic"),
            new ColorData(233, "Sunset Flip"), new ColorData(234, "Visions Prismatic"), new ColorData(235, "Maziora Prismatic"),
            new ColorData(236, "3D Glasses Flip"), new ColorData(237, "Christmas Flip"), new ColorData(238, "Temperature Prismatic"),
            new ColorData(239, "HSW Flip"), new ColorData(240, "Anodized Electro"), new ColorData(241, "Monika Prismatic"),
            new ColorData(242, "Anodized Fubuki")
        };

        private static readonly List<string> MetallicNames = CreateNamesList(MetallicColors);
        private static readonly List<string> UtilNames = CreateNamesList(UtilColors);
        private static readonly List<string> WornNames = CreateNamesList(WornColors);
        private static readonly List<string> MatteNames = CreateNamesList(MatteColors);
        private static readonly List<string> MetalNames = CreateNamesList(MetalColors);
        private static readonly List<string> ChameleonNames = CreateNamesList(ChameleonColors);

        private static readonly Dictionary<int, string> ColorNamesById = BuildColorDatabase();

        private static Dictionary<int, string> BuildColorDatabase()
        {
            var dict = new Dictionary<int, string>();
            var lists = new[] { MetallicColors, UtilColors, WornColors, MatteColors, MetalColors, ChameleonColors };
            for (int l = 0; l < lists.Length; l++)
            {
                var curList = lists[l];
                for (int i = 0; i < curList.Count; i++)
                {
                    dict[curList[i].Id] = curList[i].Name;
                }
            }
            return dict;
        }

        private static string GetColorName(int colorId)
        {
            if (ColorNamesById.TryGetValue(colorId, out string name))
                return name;

            return $"Color #{colorId}";
        }

        private static string GetPaintTypeName(int paintType)
        {
            switch (paintType)
            {
                case 3: return "Matte";
                case 4: return "Metal";
                case 5: return "Chrome";
                case 0:
                case 1:
                case 2:
                default:
                    return "Metallic";
            }
        }

        private static int NormalizePaintType(int rawPaintType)
        {
            if (rawPaintType == 3) return 3;
            if (rawPaintType == 4) return 4;
            if (rawPaintType == 5) return 5;
            return 1;
        }

        private static List<string> CreateFormattedSteps(int count, string suffix)
        {
            var list = new List<string>(count);
            for (int i = 0; i < count; i++) list.Add(i.ToString() + suffix);
            return list;
        }

        private static List<string> CreateNamesList(List<ColorData> list)
        {
            var names = new List<string>(list.Count);
            for (int i = 0; i < list.Count; i++) names.Add(list[i].Name);
            return names;
        }
        #endregion

        #region Constructor & Menu Initialization
        public VehicleColorsMenu()
        {
            LoadPresetsFromKvp();
            LoadSavedColorsFromKvp();
            InitializeMenus();
        }

        public Menu GetMenu() => _rootColorsMenu;
        public bool IsColorsMenu(Menu menu) => menu != null && _allColorMenus.Contains(menu);

        private void InitializeMenus()
        {
            _rootColorsMenu = new Menu("Colors", "VEHICLE RESPRAY & PALETTES");
            MenuController.AddMenu(_rootColorsMenu);
            _allColorMenus.Add(_rootColorsMenu);

            _savedPresetsMenu = new Menu("Saved Presets", "SAVED VEHICLE PALETTES");
            _savedColorsMenu = new Menu("Saved Colors", "SAVED COLOR PALETTE");
            MenuController.AddMenu(_savedPresetsMenu);
            MenuController.AddMenu(_savedColorsMenu);
            _allColorMenus.Add(_savedPresetsMenu);
            _allColorMenus.Add(_savedColorsMenu);

            _primaryMenu = new Menu("Primary Color", "PRIMARY BODY COLOR");
            _primaryCustomMenu = new Menu("Custom Color", "CUSTOM RGB & FINISH");
            _secondaryMenu = new Menu("Secondary Color", "SECONDARY BODY COLOR");
            _secondaryCustomMenu = new Menu("Custom Color", "CUSTOM RGB & FINISH");
            _pearlMenu = new Menu("Pearlescent", "PEARLESCENT FINISH");
            _wheelColorMenu = new Menu("Wheel Color", "WHEEL RIM COLOR");
            _interiorMenu = new Menu("Interior Color", "TRIM & ACCENTS COLOR");
            _dashboardMenu = new Menu("Dashboard Color", "DASHBOARD PANEL COLOR");

            var allSubmenus = new[]
            {
                _savedPresetsMenu, _savedColorsMenu,
                _primaryMenu, _primaryCustomMenu, _secondaryMenu, _secondaryCustomMenu,
                _pearlMenu, _wheelColorMenu, _interiorMenu, _dashboardMenu
            };

            for (int i = 0; i < allSubmenus.Length; i++)
            {
                Menu menu = allSubmenus[i];
                if (menu != null)
                {
                    MenuController.AddMenu(menu);
                    _allColorMenus.Add(menu);
                    HookMenuEvents(menu);
                }
            }

            if (_rootColorsMenu != null)
            {
                HookMenuEvents(_rootColorsMenu);
            }

            MenuController.AddSubmenu(_rootColorsMenu, _savedPresetsMenu);
            MenuController.AddSubmenu(_rootColorsMenu, _primaryMenu);
            MenuController.AddSubmenu(_primaryMenu, _primaryCustomMenu);
            MenuController.AddSubmenu(_primaryMenu, _savedColorsMenu);

            MenuController.AddSubmenu(_rootColorsMenu, _secondaryMenu);
            MenuController.AddSubmenu(_secondaryMenu, _secondaryCustomMenu);
            MenuController.AddSubmenu(_secondaryMenu, _savedColorsMenu);

            MenuController.AddSubmenu(_rootColorsMenu, _pearlMenu);
            MenuController.AddSubmenu(_rootColorsMenu, _wheelColorMenu);
            MenuController.AddSubmenu(_rootColorsMenu, _interiorMenu);
            MenuController.AddSubmenu(_rootColorsMenu, _dashboardMenu);

            _rootColorsMenu.OnMenuOpen += (sender) =>
            {
                int ped = PlayerPedId();
                int veh = GetVehiclePedIsIn(ped, false);

                if (veh != 0 && GetPedInVehicleSeat(veh, -1) == ped)
                {
                    SetVehicleModKit(veh, 0);

                    if (_currentVehicle != veh)
                    {
                        _currentVehicle = veh;
                        BuildAllMenus(veh);
                    }
                    else
                    {
                        SyncAllState(veh);
                    }
                }
            };

            _savedPresetsMenu.OnMenuOpen += (menu) =>
            {
                UpdateSavedPresetsInstructionalButtons();
                ListenForPresetsInput(menu);
            };

            _savedPresetsMenu.OnMenuClose += (menu) =>
            {
                _savedPresetsMenu.InstructionalButtons.Clear();
            };

            _savedColorsMenu.OnMenuOpen += (menu) =>
            {
                UpdateSavedColorsInstructionalButtons();
                ListenForColorsInput(menu);
            };

            _savedColorsMenu.OnMenuClose += (menu) =>
            {
                _savedColorsMenu.InstructionalButtons.Clear();
            };
        }

        private void HookMenuEvents(Menu menu)
        {
            menu.OnListIndexChange += (sender, listItem, oldIndex, newIndex, itemIndex) =>
            {
                if (!_isSyncing && listItem?.ItemData is Action<int> onIndexChanged)
                    onIndexChanged(newIndex);
            };

            menu.OnCheckboxChange += (sender, checkboxItem, itemIndex, isChecked) =>
            {
                if (!_isSyncing && checkboxItem?.ItemData is Action<bool> onCheckboxChanged)
                    onCheckboxChanged(isChecked);
            };

            menu.OnItemSelect += (sender, item, index) =>
            {
                if (!_isSyncing && item?.ItemData is Action onItemSelected)
                    onItemSelected();
            };
        }
        #endregion

        #region Menu Construction
        public void RebuildAllMenus(int veh) => BuildAllMenus(veh);

        public void BuildAllMenus(int veh)
        {
            _isSyncing = true;
            _rootColorsMenu.ClearMenuItems();

            int curPearl = 0, curWheel = 0;
            GetVehicleExtraColours(veh, ref curPearl, ref curWheel);
            _cachedPearlescent = curPearl;

            // ==========================================
            // 1. Presets Controls (Root Menu)
            // ==========================================
            BuildPresetItems(veh);

            // ==========================================
            // 2. Visual Separator (Divider Line)
            // ==========================================
            _rootColorsMenu.AddMenuItem(new MenuSeparatorItem(true));

            // ==========================================
            // 3. Body & Accent Submenus
            // ==========================================
            BuildZoneSubmenu(_primaryMenu, _primaryCustomMenu, veh, 0);
            var primBtn = new MenuItem("Primary Color", "Exterior primary body color.") { Label = "→→→" };
            _rootColorsMenu.AddMenuItem(primBtn);
            MenuController.BindMenuItem(_rootColorsMenu, _primaryMenu, primBtn);

            BuildZoneSubmenu(_secondaryMenu, _secondaryCustomMenu, veh, 1);
            var secBtn = new MenuItem("Secondary Color", "Exterior secondary body color.") { Label = "→→→" };
            _rootColorsMenu.AddMenuItem(secBtn);
            MenuController.BindMenuItem(_rootColorsMenu, _secondaryMenu, secBtn);

            BuildZoneSubmenu(_pearlMenu, null, veh, 2);
            var pearlBtn = new MenuItem("Pearlescent", "Reflective pearlescent highlight.") { Label = "→→→" };
            _rootColorsMenu.AddMenuItem(pearlBtn);
            MenuController.BindMenuItem(_rootColorsMenu, _pearlMenu, pearlBtn);

            BuildZoneSubmenu(_wheelColorMenu, null, veh, 3);
            var wheelBtn = new MenuItem("Wheel Color", "Custom wheel rim color.") { Label = "→→→" };
            _rootColorsMenu.AddMenuItem(wheelBtn);
            MenuController.BindMenuItem(_rootColorsMenu, _wheelColorMenu, wheelBtn);

            BuildZoneSubmenu(_interiorMenu, null, veh, 4);
            var intBtn = new MenuItem("Interior Color", "Seat trim and upholstery accent color.") { Label = "→→→" };
            _rootColorsMenu.AddMenuItem(intBtn);
            MenuController.BindMenuItem(_rootColorsMenu, _interiorMenu, intBtn);

            BuildZoneSubmenu(_dashboardMenu, null, veh, 5);
            var dashBtn = new MenuItem("Dashboard Color", "Dashboard and console trim color.") { Label = "→→→" };
            _rootColorsMenu.AddMenuItem(dashBtn);
            MenuController.BindMenuItem(_rootColorsMenu, _dashboardMenu, dashBtn);

            _isSyncing = false;
        }

        private void BuildPresetItems(int veh)
        {
            int numCombos = GetNumberOfVehicleColours(veh);
            if (numCombos <= 0) numCombos = 1;

            int curCombo = GetVehicleColourCombination(veh);
            bool isPrimCustom = GetIsVehiclePrimaryColourCustom(veh);
            bool isSecCustom = GetIsVehicleSecondaryColourCustom(veh);
            bool isCustom = isPrimCustom || isSecCustom || curCombo == -1;

            if (isCustom)
            {
                var comboItems = new List<string>(numCombos + 1) { "Custom" };
                for (int i = 0; i < numCombos; i++) comboItems.Add($"#{i + 1}");

                _comboListItem = new MenuListItem($"Default Presets [Custom/{numCombos}]", comboItems, 0, "Select factory vehicle color combinations.")
                {
                    Label = "[Custom]"
                };
            }
            else
            {
                var comboItems = new List<string>(numCombos);
                for (int i = 0; i < numCombos; i++) comboItems.Add($"#{i + 1}");

                int safeCombo = MathUtil.Clamp(curCombo, 0, numCombos - 1);
                _comboListItem = new MenuListItem($"Default Presets [{safeCombo + 1}/{numCombos}]", comboItems, safeCombo, "Select factory vehicle color combinations.")
                {
                    Label = $"[{safeCombo + 1}/{numCombos}]"
                };
            }

            UpdateComboPresetState(veh, false);

            _comboListItem.ItemData = new Action<int>((newIdx) =>
            {
                int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                if (activeVeh == 0) return;

                int totalCombos = GetNumberOfVehicleColours(activeVeh);
                if (totalCombos <= 0) totalCombos = 1;

                bool hasCustom = _comboListItem.ListItems.Count > 0 && _comboListItem.ListItems[0] == "Custom";

                if (hasCustom)
                {
                    if (newIdx == 0)
                    {
                        _comboListItem.Text = $"Default Presets [Custom/{totalCombos}]";
                        _comboListItem.Label = "[Custom]";
                        return;
                    }

                    int targetPreset = MathUtil.Clamp(newIdx - 1, 0, totalCombos - 1);

                    ClearVehicleCustomPrimaryColour(activeVeh);
                    ClearVehicleCustomSecondaryColour(activeVeh);
                    SetVehicleColourCombination(activeVeh, targetPreset);

                    int pVal = 0, wVal = 0;
                    GetVehicleExtraColours(activeVeh, ref pVal, ref wVal);
                    _cachedPearlescent = pVal;

                    var standardItems = new List<string>(totalCombos);
                    for (int i = 0; i < totalCombos; i++) standardItems.Add($"#{i + 1}");

                    _comboListItem.ListItems = standardItems;
                    _comboListItem.ListIndex = targetPreset;
                    _comboListItem.Text = $"Default Presets [{targetPreset + 1}/{totalCombos}]";
                    _comboListItem.Label = $"[{targetPreset + 1}/{totalCombos}]";

                    int p = 0, s = 0;
                    GetVehicleColours(activeVeh, ref p, ref s);
                    _comboListItem.Description = $"Colors: {GetColorName(p)} | {GetColorName(s)}";

                    SyncAllState(activeVeh, false);
                }
                else
                {
                    int targetPreset = MathUtil.Clamp(newIdx, 0, totalCombos - 1);

                    ClearVehicleCustomPrimaryColour(activeVeh);
                    ClearVehicleCustomSecondaryColour(activeVeh);
                    SetVehicleColourCombination(activeVeh, targetPreset);

                    int pVal = 0, wVal = 0;
                    GetVehicleExtraColours(activeVeh, ref pVal, ref wVal);
                    _cachedPearlescent = pVal;

                    _comboListItem.Text = $"Default Presets [{targetPreset + 1}/{totalCombos}]";
                    _comboListItem.Label = $"[{targetPreset + 1}/{totalCombos}]";
                    _comboListItem.ListIndex = targetPreset;

                    int p = 0, s = 0;
                    GetVehicleColours(activeVeh, ref p, ref s);
                    _comboListItem.Description = $"Colors: {GetColorName(p)} | {GetColorName(s)}";

                    SyncAllState(activeVeh, false);
                }
            });
            _rootColorsMenu.AddMenuItem(_comboListItem);

            // Saved Presets Submenu Button
            _savedPresetsBtn = new MenuItem("Saved Presets", "Browse and apply your saved custom color palettes.") { Label = "→→→" };
            _rootColorsMenu.AddMenuItem(_savedPresetsBtn);
            MenuController.BindMenuItem(_rootColorsMenu, _savedPresetsMenu, _savedPresetsBtn);

            RebuildSavedPresetsMenu(veh);
        }

        private void UpdateSavedPresetsInstructionalButtons()
        {
            _savedPresetsMenu.InstructionalButtons.Clear();
            _savedPresetsMenu.InstructionalButtons[Control.FrontendAccept] = "Apply";
            _savedPresetsMenu.InstructionalButtons[Control.FrontendCancel] = "Back";
            _savedPresetsMenu.InstructionalButtons[Control.SelectWeapon] = _filterByCurrentVehicle ? "Show All Models" : "Filter Current Model";
            _savedPresetsMenu.InstructionalButtons[Control.Jump] = "Delete Preset";
        }

        private void UpdateSavedColorsInstructionalButtons()
        {
            _savedColorsMenu.InstructionalButtons.Clear();
            _savedColorsMenu.InstructionalButtons[Control.FrontendAccept] = "Apply";
            _savedColorsMenu.InstructionalButtons[Control.FrontendCancel] = "Back";
            _savedColorsMenu.InstructionalButtons[Control.Jump] = "Delete Color";
        }

        private void RebuildSavedPresetsMenu(int veh)
        {
            _savedPresetsMenu.ClearMenuItems();

            uint curModel = (veh != 0) ? (uint)GetEntityModel(veh) : 0;
            string modelLabel = (veh != 0) ? GetVehicleModelLabel(curModel) : "Current Model";

            _savedPresetsMenu.MenuSubtitle = _filterByCurrentVehicle && veh != 0
                ? $"FILTER: {modelLabel.ToUpper()}"
                : "SAVED VEHICLE PALETTES";

            UpdateSavedPresetsInstructionalButtons();

            // Fixed Item 0: Save Preset Button
            var savePresetBtn = new MenuItem("Save Preset", "Save current vehicle colors as a custom preset.");
            savePresetBtn.ItemData = new Action(async () =>
            {
                int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                if (activeVeh == 0) return;

                string presetName = await PromptKeyboardInput("", 20, "VMENU2_ENTER_PRESET_NAME", "Enter Preset Name (1-20 Characters):");
                if (string.IsNullOrWhiteSpace(presetName)) return;

                SaveActiveVehiclePreset(activeVeh, presetName.Trim());
            });
            _savedPresetsMenu.AddMenuItem(savePresetBtn);

            // Fixed Item 1: Separator Line
            _savedPresetsMenu.AddMenuItem(new MenuSeparatorItem(true));

            // Dynamic Preset List Items
            var itemsToDisplay = (_filterByCurrentVehicle && veh != 0)
                ? _savedPresetsList.Where(p => p.VehicleModelHash == curModel).ToList()
                : _savedPresetsList;

            for (int i = 0; i < itemsToDisplay.Count; i++)
            {
                SavedColorPreset preset = itemsToDisplay[i];

                var presetItem = new MenuItem(preset.VehicleLabel, $"Apply preset '{preset.PresetName}'.")
                {
                    Label = preset.PresetName,
                    ItemData = preset
                };

                int pr = preset.IsPrimaryCustom ? preset.PrimaryR : 0;
                int pg = preset.IsPrimaryCustom ? preset.PrimaryG : 0;
                int pb = preset.IsPrimaryCustom ? preset.PrimaryB : 0;

                int sr = preset.IsSecondaryCustom ? preset.SecondaryR : 0;
                int sg = preset.IsSecondaryCustom ? preset.SecondaryG : 0;
                int sb = preset.IsSecondaryCustom ? preset.SecondaryB : 0;

                presetItem.SetColors(pr, pg, pb, sr, sg, sb);
                _savedPresetsMenu.AddMenuItem(presetItem);
            }

            _savedPresetsMenu.OnItemSelect -= HandleSavedPresetSelection;
            _savedPresetsMenu.OnItemSelect += HandleSavedPresetSelection;
        }

        private void RebuildSavedColorsMenu()
        {
            _savedColorsMenu.ClearMenuItems();
            _savedColorsMenu.MenuSubtitle = "SAVED COLOR PALETTE";

            UpdateSavedColorsInstructionalButtons();

            // Fixed Item 0: Save Color Button
            var saveColorBtn = new MenuItem("Save Color", "Save current paint shade to custom colors.");
            saveColorBtn.ItemData = new Action(async () =>
            {
                int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                if (activeVeh == 0) return;

                string colorName = await PromptKeyboardInput("", 20, "VMENU2_ENTER_COL_NAME", "Enter Color Name (1-20 Characters):");
                if (string.IsNullOrWhiteSpace(colorName)) return;

                SaveActiveSingleColor(activeVeh, _activeTargetColorZone, colorName.Trim());
            });
            _savedColorsMenu.AddMenuItem(saveColorBtn);

            // Fixed Item 1: Separator Line
            _savedColorsMenu.AddMenuItem(new MenuSeparatorItem(true));

            // Dynamic Saved Colors List Items
            for (int i = 0; i < _savedColorsList.Count; i++)
            {
                SavedSingleColor c = _savedColorsList[i];
                string finishLabel = GetPaintTypeName(c.PaintType);

                var colorItem = new MenuItem(c.ColorName, $"Apply saved {finishLabel.ToLower()} shade.")
                {
                    Label = finishLabel,
                    ItemData = c
                };

                colorItem.SetColors(c.R, c.G, c.B, c.R, c.G, c.B);
                _savedColorsMenu.AddMenuItem(colorItem);
            }

            _savedColorsMenu.OnItemSelect -= HandleSavedColorSelection;
            _savedColorsMenu.OnItemSelect += HandleSavedColorSelection;
        }

        private void HandleSavedPresetSelection(Menu sender, MenuItem item, int index)
        {
            // Ignore fixed header items (index 0 and 1)
            if (index < 2) return;

            if (_isConfirmingDelete || (GetGameTimer() - _lastDeleteDialogTime < 500)) return;

            if (item?.ItemData is SavedColorPreset preset)
            {
                int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                if (activeVeh != 0)
                {
                    ApplySavedPreset(preset, activeVeh);
                }
            }
        }

        private void HandleSavedColorSelection(Menu sender, MenuItem item, int index)
        {
            // Ignore fixed header items (index 0 and 1)
            if (index < 2) return;

            if (_isConfirmingDelete || (GetGameTimer() - _lastDeleteDialogTime < 500)) return;

            if (item?.ItemData is SavedSingleColor savedColor)
            {
                int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                if (activeVeh != 0)
                {
                    ApplySavedSingleColor(savedColor, activeVeh, _activeTargetColorZone);
                }
            }
        }

        private async void ListenForPresetsInput(Menu menu)
        {
            if (_isListeningForPresetsInput) return;
            _isListeningForPresetsInput = true;

            while (menu.Visible)
            {
                await BaseScript.Delay(0);

                if (_isConfirmingDelete) continue;

                // Disable actions on background while in menu
                DisableControlAction(0, (int)Control.SelectWeapon, true);
                DisableControlAction(2, (int)Control.SelectWeapon, true);
                DisableControlAction(0, (int)Control.Jump, true);
                DisableControlAction(2, (int)Control.Jump, true);

                // Control.SelectWeapon (Tab / Weapon Wheel) -> Toggle Model Filter
                if (IsControlJustPressed(0, (int)Control.SelectWeapon) || IsDisabledControlJustPressed(0, (int)Control.SelectWeapon) ||
                    IsControlJustPressed(2, (int)Control.SelectWeapon) || IsDisabledControlJustPressed(2, (int)Control.SelectWeapon))
                {
                    _filterByCurrentVehicle = !_filterByCurrentVehicle;
                    PlaySoundFrontend(-1, "NAV_LEFT_RIGHT", "HUD_FRONTEND_DEFAULT_SOUNDSET", false);

                    int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                    RebuildSavedPresetsMenu(activeVeh);
                    await BaseScript.Delay(150);
                }

                // Control.Jump (Space / Square / X) -> Confirm Delete Preset (Only if selection index >= 2)
                if (IsControlJustPressed(0, (int)Control.Jump) || IsDisabledControlJustPressed(0, (int)Control.Jump) ||
                    IsControlJustPressed(2, (int)Control.Jump) || IsDisabledControlJustPressed(2, (int)Control.Jump))
                {
                    if (menu.CurrentIndex >= 2)
                    {
                        MenuItem selectedItem = (menu.Size > 0 && menu.CurrentIndex >= 0 && menu.CurrentIndex < menu.Size)
                            ? menu.GetMenuItems()[menu.CurrentIndex]
                            : null;

                        if (selectedItem?.ItemData is SavedColorPreset presetToDelete)
                        {
                            await ConfirmAndDeletePreset(presetToDelete);
                        }
                    }
                }
            }

            _isListeningForPresetsInput = false;
        }

        private async void ListenForColorsInput(Menu menu)
        {
            if (_isListeningForColorsInput) return;
            _isListeningForColorsInput = true;

            while (menu.Visible)
            {
                await BaseScript.Delay(0);

                if (_isConfirmingDelete) continue;

                // Disable actions on background while in menu
                DisableControlAction(0, (int)Control.Jump, true);
                DisableControlAction(2, (int)Control.Jump, true);

                // Control.Jump (Space / Square / X) -> Confirm Delete Single Color (Only if selection index >= 2)
                if (IsControlJustPressed(0, (int)Control.Jump) || IsDisabledControlJustPressed(0, (int)Control.Jump) ||
                    IsControlJustPressed(2, (int)Control.Jump) || IsDisabledControlJustPressed(2, (int)Control.Jump))
                {
                    if (menu.CurrentIndex >= 2)
                    {
                        MenuItem selectedItem = (menu.Size > 0 && menu.CurrentIndex >= 0 && menu.CurrentIndex < menu.Size)
                            ? menu.GetMenuItems()[menu.CurrentIndex]
                            : null;

                        if (selectedItem?.ItemData is SavedSingleColor colorToDelete)
                        {
                            await ConfirmAndDeleteSingleColor(colorToDelete);
                        }
                    }
                }
            }

            _isListeningForColorsInput = false;
        }

        private async Task ConfirmAndDeletePreset(SavedColorPreset preset)
        {
            _isConfirmingDelete = true;
            MenuController.DisableMenuButtons = true;
            MenuController.DisableBackButton = true;
            bool confirmed = false;
            bool decided = false;

            while (IsControlPressed(0, (int)Control.Jump) || IsDisabledControlPressed(0, (int)Control.Jump) ||
                   IsControlPressed(2, (int)Control.Jump) || IsDisabledControlPressed(2, (int)Control.Jump))
            {
                await BaseScript.Delay(0);
            }

            AddTextEntry("VMENU2_DEL_TITLE", "DELETE PRESET");
            AddTextEntry("VMENU2_DEL_MSG", $"Are you sure you want to delete preset '{preset.PresetName}'?~n~~s~This action cannot be undone.");

            await BaseScript.Delay(50);

            while (!decided)
            {
                await BaseScript.Delay(0);

                SetWarningMessageWithAlert("VMENU2_DEL_TITLE", "VMENU2_DEL_MSG", 12, 0, null, 0, 0, 0, null, null, true, 0);

                DisableControlAction(0, 201, true);
                DisableControlAction(2, 201, true);
                DisableControlAction(0, 202, true);
                DisableControlAction(2, 202, true);
                DisableControlAction(0, 177, true);
                DisableControlAction(2, 177, true);
                DisableControlAction(0, 176, true);
                DisableControlAction(2, 176, true);
                DisableControlAction(0, 18, true);
                DisableControlAction(2, 18, true);

                if (IsDisabledControlJustPressed(0, 201) || IsControlJustPressed(0, 201) ||
                    IsDisabledControlJustPressed(2, 201) || IsControlJustPressed(2, 201) ||
                    IsDisabledControlJustPressed(0, 176) || IsControlJustPressed(0, 176) ||
                    IsDisabledControlJustPressed(2, 176) || IsControlJustPressed(2, 176) ||
                    IsDisabledControlJustPressed(0, 18) || IsControlJustPressed(0, 18) ||
                    IsDisabledControlJustPressed(2, 18) || IsControlJustPressed(2, 18))
                {
                    confirmed = true;
                    decided = true;
                }
                else if (IsDisabledControlJustPressed(0, 202) || IsControlJustPressed(0, 202) ||
                         IsDisabledControlJustPressed(2, 202) || IsControlJustPressed(2, 202) ||
                         IsDisabledControlJustPressed(0, 177) || IsControlJustPressed(0, 177) ||
                         IsDisabledControlJustPressed(2, 177) || IsControlJustPressed(2, 177))
                {
                    confirmed = false;
                    decided = true;
                }
            }

            while (IsControlPressed(0, 201) || IsDisabledControlPressed(0, 201) ||
                   IsControlPressed(2, 201) || IsDisabledControlPressed(2, 201) ||
                   IsControlPressed(0, 202) || IsDisabledControlPressed(0, 202) ||
                   IsControlPressed(2, 202) || IsDisabledControlPressed(2, 202) ||
                   IsControlPressed(0, 177) || IsDisabledControlPressed(0, 177) ||
                   IsControlPressed(2, 177) || IsDisabledControlPressed(2, 177) ||
                   IsControlPressed(0, 176) || IsDisabledControlPressed(0, 176) ||
                   IsControlPressed(2, 176) || IsDisabledControlPressed(2, 176) ||
                   IsControlPressed(0, 18) || IsDisabledControlPressed(0, 18) ||
                   IsControlPressed(2, 18) || IsDisabledControlPressed(2, 18))
            {
                DisableControlAction(0, 201, true);
                DisableControlAction(2, 201, true);
                DisableControlAction(0, 202, true);
                DisableControlAction(2, 202, true);
                DisableControlAction(0, 177, true);
                DisableControlAction(2, 177, true);
                DisableControlAction(0, 176, true);
                DisableControlAction(2, 176, true);
                DisableControlAction(0, 18, true);
                DisableControlAction(2, 18, true);
                await BaseScript.Delay(0);
            }

            for (int i = 0; i < 10; i++)
            {
                DisableControlAction(0, 201, true);
                DisableControlAction(2, 201, true);
                DisableControlAction(0, 202, true);
                DisableControlAction(2, 202, true);
                DisableControlAction(0, 177, true);
                DisableControlAction(2, 177, true);
                DisableControlAction(0, 176, true);
                DisableControlAction(2, 176, true);
                DisableControlAction(0, 18, true);
                DisableControlAction(2, 18, true);
                await BaseScript.Delay(0);
            }

            _lastDeleteDialogTime = GetGameTimer();
            MenuController.DisableMenuButtons = false;
            MenuController.DisableBackButton = false;
            _isConfirmingDelete = false;

            if (confirmed)
            {
                _savedPresetsList.Remove(preset);
                SavePresetsToKvp();

                int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                RebuildSavedPresetsMenu(activeVeh);
                PlaySoundFrontend(-1, "DELETE", "HUD_DEATHMATCH_SOUNDSET", false);
            }
        }

        private async Task ConfirmAndDeleteSingleColor(SavedSingleColor color)
        {
            _isConfirmingDelete = true;
            MenuController.DisableMenuButtons = true;
            MenuController.DisableBackButton = true;
            bool confirmed = false;
            bool decided = false;

            while (IsControlPressed(0, (int)Control.Jump) || IsDisabledControlPressed(0, (int)Control.Jump) ||
                   IsControlPressed(2, (int)Control.Jump) || IsDisabledControlPressed(2, (int)Control.Jump))
            {
                await BaseScript.Delay(0);
            }

            AddTextEntry("VMENU2_DEL_COL_TITLE", "DELETE COLOR");
            AddTextEntry("VMENU2_DEL_COL_MSG", $"Are you sure you want to delete color '{color.ColorName}'?~n~~s~This action cannot be undone.");

            await BaseScript.Delay(50);

            while (!decided)
            {
                await BaseScript.Delay(0);

                SetWarningMessageWithAlert("VMENU2_DEL_COL_TITLE", "VMENU2_DEL_COL_MSG", 12, 0, null, 0, 0, 0, null, null, true, 0);

                DisableControlAction(0, 201, true);
                DisableControlAction(2, 201, true);
                DisableControlAction(0, 202, true);
                DisableControlAction(2, 202, true);
                DisableControlAction(0, 177, true);
                DisableControlAction(2, 177, true);
                DisableControlAction(0, 176, true);
                DisableControlAction(2, 176, true);
                DisableControlAction(0, 18, true);
                DisableControlAction(2, 18, true);

                if (IsDisabledControlJustPressed(0, 201) || IsControlJustPressed(0, 201) ||
                    IsDisabledControlJustPressed(2, 201) || IsControlJustPressed(2, 201) ||
                    IsDisabledControlJustPressed(0, 176) || IsControlJustPressed(0, 176) ||
                    IsDisabledControlJustPressed(2, 176) || IsControlJustPressed(2, 176) ||
                    IsDisabledControlJustPressed(0, 18) || IsControlJustPressed(0, 18) ||
                    IsDisabledControlJustPressed(2, 18) || IsControlJustPressed(2, 18))
                {
                    confirmed = true;
                    decided = true;
                }
                else if (IsDisabledControlJustPressed(0, 202) || IsControlJustPressed(0, 202) ||
                         IsDisabledControlJustPressed(2, 202) || IsControlJustPressed(2, 202) ||
                         IsDisabledControlJustPressed(0, 177) || IsControlJustPressed(0, 177) ||
                         IsDisabledControlJustPressed(2, 177) || IsControlJustPressed(2, 177))
                {
                    confirmed = false;
                    decided = true;
                }
            }

            while (IsControlPressed(0, 201) || IsDisabledControlPressed(0, 201) ||
                   IsControlPressed(2, 201) || IsDisabledControlPressed(2, 201) ||
                   IsControlPressed(0, 202) || IsDisabledControlPressed(0, 202) ||
                   IsControlPressed(2, 202) || IsDisabledControlPressed(2, 202) ||
                   IsControlPressed(0, 177) || IsDisabledControlPressed(0, 177) ||
                   IsControlPressed(2, 177) || IsDisabledControlPressed(2, 177) ||
                   IsControlPressed(0, 176) || IsDisabledControlPressed(0, 176) ||
                   IsControlPressed(2, 176) || IsDisabledControlPressed(2, 176) ||
                   IsControlPressed(0, 18) || IsDisabledControlPressed(0, 18) ||
                   IsControlPressed(2, 18) || IsDisabledControlPressed(2, 18))
            {
                DisableControlAction(0, 201, true);
                DisableControlAction(2, 201, true);
                DisableControlAction(0, 202, true);
                DisableControlAction(2, 202, true);
                DisableControlAction(0, 177, true);
                DisableControlAction(2, 177, true);
                DisableControlAction(0, 176, true);
                DisableControlAction(2, 176, true);
                DisableControlAction(0, 18, true);
                DisableControlAction(2, 18, true);
                await BaseScript.Delay(0);
            }

            for (int i = 0; i < 10; i++)
            {
                DisableControlAction(0, 201, true);
                DisableControlAction(2, 201, true);
                DisableControlAction(0, 202, true);
                DisableControlAction(2, 202, true);
                DisableControlAction(0, 177, true);
                DisableControlAction(2, 177, true);
                DisableControlAction(0, 176, true);
                DisableControlAction(2, 176, true);
                DisableControlAction(0, 18, true);
                DisableControlAction(2, 18, true);
                await BaseScript.Delay(0);
            }

            _lastDeleteDialogTime = GetGameTimer();
            MenuController.DisableMenuButtons = false;
            MenuController.DisableBackButton = false;
            _isConfirmingDelete = false;

            if (confirmed)
            {
                _savedColorsList.Remove(color);
                SaveSavedColorsToKvp();

                RebuildSavedColorsMenu();
                PlaySoundFrontend(-1, "DELETE", "HUD_DEATHMATCH_SOUNDSET", false);
            }
        }

        private void SaveActiveVehiclePreset(int veh, string presetName)
        {
            bool isPrimCustom = GetIsVehiclePrimaryColourCustom(veh);
            int primCol = 0, secCol = 0;
            GetVehicleColours(veh, ref primCol, ref secCol);

            int pr = 0, pg = 0, pb = 0;
            int primPaint = 1, dummyCol = 0, dummyPearl = 0;
            GetVehicleModColor_1(veh, ref primPaint, ref dummyCol, ref dummyPearl);
            primPaint = NormalizePaintType(primPaint);

            if (isPrimCustom)
            {
                GetVehicleCustomPrimaryColour(veh, ref pr, ref pg, ref pb);
            }

            bool isSecCustom = GetIsVehicleSecondaryColourCustom(veh);
            int sr = 0, sg = 0, sb = 0;
            int secPaint = 1, dummyCol2 = 0;
            GetVehicleModColor_2(veh, ref secPaint, ref dummyCol2);
            secPaint = NormalizePaintType(secPaint);

            if (isSecCustom)
            {
                GetVehicleCustomSecondaryColour(veh, ref sr, ref sg, ref sb);
            }

            int curPearl = 0, curWheel = 0;
            GetVehicleExtraColours(veh, ref curPearl, ref curWheel);
            if (curPearl == 0 && _cachedPearlescent != 0) curPearl = _cachedPearlescent;

            int curInterior = 0, curDash = 0;
            GetVehicleInteriorColour(veh, ref curInterior);
            GetVehicleDashboardColour(veh, ref curDash);

            uint modelHash = (uint)GetEntityModel(veh);
            string vehLabel = GetVehicleModelLabel(modelHash);

            var newPreset = new SavedColorPreset
            {
                PresetName = presetName,
                VehicleLabel = vehLabel,
                VehicleModelHash = modelHash,

                IsPrimaryCustom = isPrimCustom,
                PrimaryColorId = primCol,
                PrimaryR = pr,
                PrimaryG = pg,
                PrimaryB = pb,
                PrimaryPaintType = primPaint,

                IsSecondaryCustom = isSecCustom,
                SecondaryColorId = secCol,
                SecondaryR = sr,
                SecondaryG = sg,
                SecondaryB = sb,
                SecondaryPaintType = secPaint,

                PearlescentColorId = curPearl,
                WheelColorId = curWheel,
                InteriorColorId = curInterior,
                DashboardColorId = curDash
            };

            _savedPresetsList.Add(newPreset);
            SavePresetsToKvp();

            RebuildSavedPresetsMenu(veh);
            PlaySoundFrontend(-1, "SELECT", "HUD_FRONTEND_DEFAULT_SOUNDSET", false);
        }

        private void SaveActiveSingleColor(int veh, int zoneType, string colorName)
        {
            bool isPrimary = (zoneType == 0);
            bool isCustom = isPrimary ? GetIsVehiclePrimaryColourCustom(veh) : GetIsVehicleSecondaryColourCustom(veh);

            int p = 0, s = 0;
            GetVehicleColours(veh, ref p, ref s);
            int activeColorId = isPrimary ? p : s;

            int r = 0, g = 0, b = 0;
            int rawPaint = 1, dummyCol = 0, dummyPearl = 0;

            if (isPrimary)
            {
                GetVehicleModColor_1(veh, ref rawPaint, ref dummyCol, ref dummyPearl);
                if (isCustom) GetVehicleCustomPrimaryColour(veh, ref r, ref g, ref b);
            }
            else
            {
                GetVehicleModColor_2(veh, ref rawPaint, ref dummyCol);
                if (isCustom) GetVehicleCustomSecondaryColour(veh, ref r, ref g, ref b);
            }

            int normalizedPaint = NormalizePaintType(rawPaint);

            var newColor = new SavedSingleColor
            {
                ColorName = colorName,
                ColorId = isCustom ? -1 : activeColorId,
                R = r,
                G = g,
                B = b,
                PaintType = normalizedPaint
            };

            _savedColorsList.Add(newColor);
            SaveSavedColorsToKvp();

            RebuildSavedColorsMenu();
            PlaySoundFrontend(-1, "SELECT", "HUD_FRONTEND_DEFAULT_SOUNDSET", false);
        }

        private void ApplySavedPreset(SavedColorPreset preset, int veh)
        {
            if (veh == 0 || !DoesEntityExist(veh)) return;

            SetVehicleModKit(veh, 0);

            // 1. Primary Color
            if (preset.IsPrimaryCustom)
            {
                SetVehicleModColor_1(veh, preset.PrimaryPaintType, 0, preset.PearlescentColorId);
                SetVehicleCustomPrimaryColour(veh, preset.PrimaryR, preset.PrimaryG, preset.PrimaryB);
            }
            else
            {
                ClearVehicleCustomPrimaryColour(veh);
                int p = 0, s = 0;
                GetVehicleColours(veh, ref p, ref s);
                SetVehicleColours(veh, preset.PrimaryColorId, s);
            }

            // 2. Secondary Color
            if (preset.IsSecondaryCustom)
            {
                SetVehicleModColor_2(veh, preset.SecondaryPaintType, 0);
                SetVehicleCustomSecondaryColour(veh, preset.SecondaryR, preset.SecondaryG, preset.SecondaryB);
            }
            else
            {
                ClearVehicleCustomSecondaryColour(veh);
                int p = 0, s = 0;
                GetVehicleColours(veh, ref p, ref s);
                SetVehicleColours(veh, p, preset.SecondaryColorId);
            }

            // 3. Pearlescent & Wheel Color
            _cachedPearlescent = preset.PearlescentColorId;
            SetVehicleExtraColours(veh, preset.PearlescentColorId, preset.WheelColorId);

            // 4. Interior & Dashboard
            SetVehicleInteriorColour(veh, preset.InteriorColorId);
            SetVehicleDashboardColour(veh, preset.DashboardColorId);

            SyncAllState(veh);
            PlaySoundFrontend(-1, "NAV_LEFT_RIGHT", "HUD_FRONTEND_DEFAULT_SOUNDSET", false);
        }

        private void ApplySavedSingleColor(SavedSingleColor c, int veh, int zoneType)
        {
            if (veh == 0 || !DoesEntityExist(veh)) return;

            SetVehicleModKit(veh, 0);

            int p = 0, s = 0;
            GetVehicleColours(veh, ref p, ref s);

            int curPearl = 0, curWheel = 0;
            GetVehicleExtraColours(veh, ref curPearl, ref curWheel);
            if (curPearl != 0) _cachedPearlescent = curPearl;

            if (zoneType == 0) // Primary
            {
                if (c.ColorId != -1)
                {
                    ClearVehicleCustomPrimaryColour(veh);
                    SetVehicleColours(veh, c.ColorId, s);
                    SetVehicleModColor_1(veh, c.PaintType, 0, _cachedPearlescent);
                }
                else
                {
                    SetVehicleModColor_1(veh, c.PaintType, 0, _cachedPearlescent);
                    SetVehicleCustomPrimaryColour(veh, c.R, c.G, c.B);
                }
                SetVehicleExtraColours(veh, _cachedPearlescent, curWheel);
            }
            else if (zoneType == 1) // Secondary
            {
                if (c.ColorId != -1)
                {
                    ClearVehicleCustomSecondaryColour(veh);
                    SetVehicleColours(veh, p, c.ColorId);
                    SetVehicleModColor_2(veh, c.PaintType, 0);
                }
                else
                {
                    SetVehicleModColor_2(veh, c.PaintType, 0);
                    SetVehicleCustomSecondaryColour(veh, c.R, c.G, c.B);
                }
            }

            SyncAllState(veh);
            PlaySoundFrontend(-1, "NAV_LEFT_RIGHT", "HUD_FRONTEND_DEFAULT_SOUNDSET", false);
        }

        private static string GetVehicleModelLabel(uint modelHash)
        {
            string gameName = GetDisplayNameFromVehicleModel(modelHash);
            if (string.IsNullOrEmpty(gameName)) return "Vehicle";

            string labelText = GetLabelText(gameName);
            if (!string.IsNullOrEmpty(labelText) && labelText != "NULL")
            {
                return labelText;
            }

            string lowerName = gameName.ToLower();
            if (lowerName.Length <= 1) return lowerName.ToUpper();

            return char.ToUpper(lowerName[0]) + lowerName.Substring(1);
        }

        private void LoadPresetsFromKvp()
        {
            _savedPresetsList.Clear();
            string rawData = GetResourceKvpString(KVP_PRESETS_KEY);
            if (string.IsNullOrEmpty(rawData)) return;

            string[] lines = rawData.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string[] p = lines[i].Split('\t');
                if (p.Length >= 18)
                {
                    try
                    {
                        var preset = new SavedColorPreset
                        {
                            PresetName = p[0],
                            VehicleLabel = p[1],
                            VehicleModelHash = uint.Parse(p[2]),
                            IsPrimaryCustom = bool.Parse(p[3]),
                            PrimaryColorId = int.Parse(p[4]),
                            PrimaryR = int.Parse(p[5]),
                            PrimaryG = int.Parse(p[6]),
                            PrimaryB = int.Parse(p[7]),
                            PrimaryPaintType = int.Parse(p[8]),
                            IsSecondaryCustom = bool.Parse(p[9]),
                            SecondaryColorId = int.Parse(p[10]),
                            SecondaryR = int.Parse(p[11]),
                            SecondaryG = int.Parse(p[12]),
                            SecondaryB = int.Parse(p[13]),
                            SecondaryPaintType = int.Parse(p[14]),
                            PearlescentColorId = int.Parse(p[15]),
                            WheelColorId = int.Parse(p[16]),
                            InteriorColorId = int.Parse(p[17]),
                            DashboardColorId = int.Parse(p[18])
                        };
                        _savedPresetsList.Add(preset);
                    }
                    catch (Exception) { }
                }
            }
        }

        private void SavePresetsToKvp()
        {
            var lines = new List<string>(_savedPresetsList.Count);
            for (int i = 0; i < _savedPresetsList.Count; i++)
            {
                SavedColorPreset p = _savedPresetsList[i];
                string line = $"{p.PresetName.Replace('\t', ' ')}\t{p.VehicleLabel.Replace('\t', ' ')}\t{p.VehicleModelHash}\t" +
                              $"{p.IsPrimaryCustom}\t{p.PrimaryColorId}\t{p.PrimaryR}\t{p.PrimaryG}\t{p.PrimaryB}\t{p.PrimaryPaintType}\t" +
                              $"{p.IsSecondaryCustom}\t{p.SecondaryColorId}\t{p.SecondaryR}\t{p.SecondaryG}\t{p.SecondaryB}\t{p.SecondaryPaintType}\t" +
                              $"{p.PearlescentColorId}\t{p.WheelColorId}\t{p.InteriorColorId}\t{p.DashboardColorId}";
                lines.Add(line);
            }

            SetResourceKvp(KVP_PRESETS_KEY, string.Join("\n", lines));
        }

        private void LoadSavedColorsFromKvp()
        {
            _savedColorsList.Clear();
            string rawData = GetResourceKvpString(KVP_SAVED_COLORS_KEY);
            if (string.IsNullOrEmpty(rawData)) return;

            string[] lines = rawData.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string[] p = lines[i].Split('\t');
                if (p.Length >= 6)
                {
                    try
                    {
                        var color = new SavedSingleColor
                        {
                            ColorName = p[0],
                            ColorId = int.Parse(p[1]),
                            R = int.Parse(p[2]),
                            G = int.Parse(p[3]),
                            B = int.Parse(p[4]),
                            PaintType = int.Parse(p[5])
                        };
                        _savedColorsList.Add(color);
                    }
                    catch (Exception) { }
                }
            }
        }

        private void SaveSavedColorsToKvp()
        {
            var lines = new List<string>(_savedColorsList.Count);
            for (int i = 0; i < _savedColorsList.Count; i++)
            {
                SavedSingleColor c = _savedColorsList[i];
                string line = $"{c.ColorName.Replace('\t', ' ')}\t{c.ColorId}\t{c.R}\t{c.G}\t{c.B}\t{c.PaintType}";
                lines.Add(line);
            }

            SetResourceKvp(KVP_SAVED_COLORS_KEY, string.Join("\n", lines));
        }

        private void UpdateComboPresetState(int veh, bool updateIndex = true)
        {
            if (_comboListItem == null) return;

            int numCombos = GetNumberOfVehicleColours(veh);
            if (numCombos <= 0) numCombos = 1;

            int curCombo = GetVehicleColourCombination(veh);
            bool isPrimCustom = GetIsVehiclePrimaryColourCustom(veh);
            bool isSecCustom = GetIsVehicleSecondaryColourCustom(veh);
            bool isCustom = isPrimCustom || isSecCustom || curCombo == -1;

            int p = 0, s = 0;
            GetVehicleColours(veh, ref p, ref s);

            int pr = 0, pg = 0, pb = 0;
            if (isPrimCustom)
            {
                GetVehicleCustomPrimaryColour(veh, ref pr, ref pg, ref pb);
            }

            int sr = 0, sg = 0, sb = 0;
            if (isSecCustom)
            {
                GetVehicleCustomSecondaryColour(veh, ref sr, ref sg, ref sb);
            }

            string pDisplay = isPrimCustom ? $"#{pr:X2}{pg:X2}{pb:X2}" : GetColorName(p);
            string sDisplay = isSecCustom ? $"#{sr:X2}{sg:X2}{sb:X2}" : GetColorName(s);

            if (isCustom)
            {
                if (updateIndex || _comboListItem.ListItems.Count == 0 || _comboListItem.ListItems[0] != "Custom")
                {
                    var customOptions = new List<string>(numCombos + 1) { "Custom" };
                    for (int i = 0; i < numCombos; i++) customOptions.Add($"#{i + 1}");

                    _comboListItem.ListItems = customOptions;
                    _comboListItem.ListIndex = 0;
                }

                _comboListItem.Text = $"Default Presets [Custom/{numCombos}]";
                _comboListItem.Label = "[Custom]";
            }
            else
            {
                int safeCombo = MathUtil.Clamp(curCombo, 0, numCombos - 1);
                if (updateIndex || _comboListItem.ListItems.Count == 0 || _comboListItem.ListItems[0] == "Custom")
                {
                    var standardOptions = new List<string>(numCombos);
                    for (int i = 0; i < numCombos; i++) standardOptions.Add($"#{i + 1}");

                    _comboListItem.ListItems = standardOptions;
                    _comboListItem.ListIndex = safeCombo;
                }

                _comboListItem.Text = $"Default Presets [{_comboListItem.ListIndex + 1}/{numCombos}]";
                _comboListItem.Label = $"[{_comboListItem.ListIndex + 1}/{numCombos}]";
            }

            _comboListItem.Description = $"Colors: {pDisplay} | {sDisplay}";
        }

        private void BuildZoneSubmenu(Menu targetMenu, Menu customSubmenu, int veh, int zoneType)
        {
            targetMenu.ClearMenuItems();

            // 1. Submenu Custom Color (Only for Primary and Secondary)
            if (customSubmenu != null)
            {
                BuildCustomSubmenu(customSubmenu, veh, zoneType);
                var customBtn = new MenuItem("Custom Color", "Custom HEX code, HSV sliders, and finish.") { Label = "→→→" };
                targetMenu.AddMenuItem(customBtn);
                MenuController.BindMenuItem(targetMenu, customSubmenu, customBtn);
            }

            // 2. Saved Colors & Copy From Buttons (Only for Primary & Secondary)
            if (zoneType == 0 || zoneType == 1)
            {
                var savedColorsBtn = new MenuItem("Saved Colors", "Browse and apply single saved colors.") { Label = "→→→" };
                targetMenu.AddMenuItem(savedColorsBtn);
                MenuController.BindMenuItem(targetMenu, _savedColorsMenu, savedColorsBtn);

                bool isPrimary = (zoneType == 0);
                var copyBtn = new MenuItem(isPrimary ? "Copy From Secondary" : "Copy From Primary", isPrimary ? "Copy secondary color to primary." : "Copy primary color to secondary.");
                copyBtn.ItemData = new Action(() =>
                {
                    int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                    if (activeVeh == 0) return;

                    SetVehicleModKit(activeVeh, 0);

                    if (isPrimary)
                    {
                        bool isSecCustom = GetIsVehicleSecondaryColourCustom(activeVeh);
                        if (isSecCustom)
                        {
                            int srcR = 0, srcG = 0, srcB = 0, srcPaint = 1, dummyCol = 0;
                            GetVehicleCustomSecondaryColour(activeVeh, ref srcR, ref srcG, ref srcB);
                            GetVehicleModColor_2(activeVeh, ref srcPaint, ref dummyCol);

                            int curPearlVal = 0, curWheel = 0;
                            GetVehicleExtraColours(activeVeh, ref curPearlVal, ref curWheel);

                            int pearlToApply = _cachedPearlescent;

                            SetVehicleCustomPrimaryColour(activeVeh, srcR, srcG, srcB);
                            SetVehicleModColor_1(activeVeh, srcPaint, 0, pearlToApply);
                            SetVehicleExtraColours(activeVeh, pearlToApply, curWheel);
                        }
                        else
                        {
                            int copyP = 0, copyS = 0, copyPearl = 0, copyWheel = 0;
                            GetVehicleColours(activeVeh, ref copyP, ref copyS);
                            GetVehicleExtraColours(activeVeh, ref copyPearl, ref copyWheel);

                            ClearVehicleCustomPrimaryColour(activeVeh);
                            SetVehicleColours(activeVeh, copyS, copyS);
                            SetVehicleExtraColours(activeVeh, copyPearl, copyWheel);
                        }
                    }
                    else
                    {
                        bool isPrimCustom = GetIsVehiclePrimaryColourCustom(activeVeh);
                        if (isPrimCustom)
                        {
                            int srcR = 0, srcG = 0, srcB = 0, srcPaint = 1, dummyCol = 0, dummyPearl = 0;
                            GetVehicleCustomPrimaryColour(activeVeh, ref srcR, ref srcG, ref srcB);
                            GetVehicleModColor_1(activeVeh, ref srcPaint, ref dummyCol, ref dummyPearl);

                            int curPearlVal = 0, curWheel = 0;
                            GetVehicleExtraColours(activeVeh, ref curPearlVal, ref curWheel);

                            SetVehicleCustomSecondaryColour(activeVeh, srcR, srcG, srcB);
                            SetVehicleModColor_2(activeVeh, srcPaint, 0);
                        }
                        else
                        {
                            int copyP = 0, copyS = 0, copyPearl = 0, copyWheel = 0;
                            GetVehicleColours(activeVeh, ref copyP, ref copyS);
                            GetVehicleExtraColours(activeVeh, ref copyPearl, ref copyWheel);

                            ClearVehicleCustomSecondaryColour(activeVeh);
                            SetVehicleColours(activeVeh, copyP, copyP);
                            SetVehicleExtraColours(activeVeh, copyPearl, copyWheel);
                        }
                    }

                    SyncAllState(activeVeh);

                    int vehAfterCopy = GetVehiclePedIsIn(PlayerPedId(), false);
                    if (vehAfterCopy != 0)
                    {
                        UpdateComboPresetState(vehAfterCopy, true);
                    }
                });
                targetMenu.AddMenuItem(copyBtn);

                if (zoneType == 0)
                {
                    _primSavedColorsBtn = savedColorsBtn;
                }
                else
                {
                    _secSavedColorsBtn = savedColorsBtn;
                }

                savedColorsBtn.ItemData = new Action(() =>
                {
                    _activeTargetColorZone = zoneType;
                });

                // 3. Visual Separator before factory palettes
                targetMenu.AddMenuItem(new MenuSeparatorItem(true));
            }

            // Factory Shade Palettes
            int currentColorId = GetZoneColorId(veh, zoneType);

            AddPaletteCategoryItem(targetMenu, zoneType, "Metallic", MetallicColors, MetallicNames, currentColorId);
            AddPaletteCategoryItem(targetMenu, zoneType, "Util", UtilColors, UtilNames, currentColorId);
            AddPaletteCategoryItem(targetMenu, zoneType, "Worn", WornColors, WornNames, currentColorId);
            AddPaletteCategoryItem(targetMenu, zoneType, "Matte", MatteColors, MatteNames, currentColorId);
            AddPaletteCategoryItem(targetMenu, zoneType, "Metal", MetalColors, MetalNames, currentColorId);
            AddPaletteCategoryItem(targetMenu, zoneType, "Chameleon", ChameleonColors, ChameleonNames, currentColorId);

            RebuildSavedColorsMenu();
        }

        private void AddPaletteCategoryItem(Menu targetMenu, int zoneType, string categoryName, List<ColorData> list, List<string> names, int currentColorId)
        {
            int selectedIdx = FindColorIndex(list, currentColorId);

            var item = new MenuListItem($"{categoryName} [{selectedIdx + 1}/{list.Count}]", names, selectedIdx, $"Select {categoryName.ToLower()} shade.")
            {
                Label = $"[{selectedIdx + 1}/{list.Count}]"
            };

            item.ItemData = new Action<int>((newIdx) =>
            {
                item.Text = $"{categoryName} [{newIdx + 1}/{list.Count}]";
                item.Label = $"[{newIdx + 1}/{list.Count}]";
                ApplyZoneColor(zoneType, list[newIdx].Id);

                int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                if (activeVeh != 0)
                {
                    UpdateComboPresetState(activeVeh, true);
                }
            });

            targetMenu.AddMenuItem(item);
        }

        private void BuildCustomSubmenu(Menu customMenu, int veh, int zoneType)
        {
            customMenu.ClearMenuItems();
            bool isPrimary = (zoneType == 0);

            int r = 255, g = 255, b = 255;
            if (isPrimary) GetVehicleCustomPrimaryColour(veh, ref r, ref g, ref b);
            else GetVehicleCustomSecondaryColour(veh, ref r, ref g, ref b);

            RgbToHsv(r, g, b, out int h, out int s, out int v);

            string hexStr = $"#{r:X2}{g:X2}{b:X2}";
            var hexBtn = new MenuItem("Enter HEX Code", "Input hex color string (e.g. #FF5500).") { Label = $"[{hexStr}]" };

            int currentPaintType = 1, curCol = 0, curPearl = 0;
            if (isPrimary) GetVehicleModColor_1(veh, ref currentPaintType, ref curCol, ref curPearl);
            else GetVehicleModColor_2(veh, ref currentPaintType, ref curCol);

            int paintIdx = FindPaintTypeIndex(currentPaintType);

            var paintTypeItem = new MenuListItem($"Paint Type [{paintIdx + 1}/{PaintTypeNames.Count}]", PaintTypeNames, paintIdx, "Choose custom paint finish reflection.")
            {
                Label = $"[{paintIdx + 1}/{PaintTypeNames.Count}]"
            };

            var hueItem = new MenuListItem("Hue", HueSteps, h, "Adjust color hue.") { ShowColorPanel = true, ColorPanelColorType = MenuListItem.ColorPanelType.Hue };
            var satItem = new MenuListItem("Saturation", PercentSteps, s, "Adjust color saturation.") { ShowColorPanel = true, ColorPanelColorType = MenuListItem.ColorPanelType.Saturation };
            var valItem = new MenuListItem("Brightness", PercentSteps, v, "Adjust color brightness.") { ShowColorPanel = true, ColorPanelColorType = MenuListItem.ColorPanelType.Lightness };

            paintTypeItem.ItemData = new Action<int>((newIdx) =>
            {
                paintTypeItem.Text = $"Paint Type [{newIdx + 1}/{PaintTypeNames.Count}]";
                paintTypeItem.Label = $"[{newIdx + 1}/{PaintTypeNames.Count}]";

                int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                if (activeVeh == 0) return;

                SetVehicleModKit(activeVeh, 0);

                int targetPaint = AvailablePaintTypes[newIdx];
                int curPearlVal = 0, curWheel = 0;
                GetVehicleExtraColours(activeVeh, ref curPearlVal, ref curWheel);

                if (isPrimary)
                {
                    if (curPearlVal != 0) _cachedPearlescent = curPearlVal;

                    int curR = 255, curG = 255, curB = 255;
                    GetVehicleCustomPrimaryColour(activeVeh, ref curR, ref curG, ref curB);

                    int pearlToApply = _cachedPearlescent;

                    SetVehicleModColor_1(activeVeh, targetPaint, 0, pearlToApply);
                    SetVehicleCustomPrimaryColour(activeVeh, curR, curG, curB);
                    SetVehicleExtraColours(activeVeh, pearlToApply, curWheel);
                }
                else
                {
                    int curR = 255, curG = 255, curB = 255;
                    GetVehicleCustomSecondaryColour(activeVeh, ref curR, ref curG, ref curB);

                    SetVehicleModColor_2(activeVeh, targetPaint, 0);
                    SetVehicleCustomSecondaryColour(activeVeh, curR, curG, curB);
                }
            });

            hexBtn.ItemData = new Action(async () =>
            {
                string result = await PromptKeyboardInput(hexStr, 7, "VMENU2_ENTER_HEX", "Enter HEX Color Code (#RRGGBB):");
                if (!string.IsNullOrEmpty(result))
                {
                    result = result.Replace("#", "").Trim();
                    if (result.Length == 6 && int.TryParse(result, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int hexVal))
                    {
                        int newR = (hexVal >> 16) & 0xFF, newG = (hexVal >> 8) & 0xFF, newB = hexVal & 0xFF;
                        int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                        if (activeVeh != 0)
                        {
                            SetVehicleModKit(activeVeh, 0);
                            int targetPaint = AvailablePaintTypes[paintTypeItem.ListIndex];
                            int curPearlVal = 0, curWheel = 0;
                            GetVehicleExtraColours(activeVeh, ref curPearlVal, ref curWheel);

                            if (isPrimary)
                            {
                                if (curPearlVal != 0) _cachedPearlescent = curPearlVal;
                                int pearlToApply = _cachedPearlescent;

                                SetVehicleCustomPrimaryColour(activeVeh, newR, newG, newB);
                                SetVehicleModColor_1(activeVeh, targetPaint, 0, pearlToApply);
                                SetVehicleExtraColours(activeVeh, pearlToApply, curWheel);
                            }
                            else
                            {
                                SetVehicleCustomSecondaryColour(activeVeh, newR, newG, newB);
                                SetVehicleModColor_2(activeVeh, targetPaint, 0);
                            }

                            UpdateComboPresetState(activeVeh, true);
                        }

                        RgbToHsv(newR, newG, newB, out int nH, out int nS, out int nV);
                        hexBtn.Label = $"[#{newR:X2}{newG:X2}{newB:X2}]";
                        hueItem.ListIndex = nH;
                        satItem.ListIndex = nS;
                        valItem.ListIndex = nV;
                    }
                }
            });

            Action updateHsv = () =>
            {
                int activeVeh = GetVehiclePedIsIn(PlayerPedId(), false);
                if (activeVeh == 0) return;

                SetVehicleModKit(activeVeh, 0);
                int cH = hueItem.ListIndex, cS = satItem.ListIndex, cV = valItem.ListIndex;
                HsvToRgb(cH, cS, cV, out int cR, out int cG, out int cB);

                int targetPaint = AvailablePaintTypes[paintTypeItem.ListIndex];
                int curPearlVal = 0, curWheel = 0;
                GetVehicleExtraColours(activeVeh, ref curPearlVal, ref curWheel);

                if (isPrimary)
                {
                    if (curPearlVal != 0) _cachedPearlescent = curPearlVal;
                    int pearlToApply = _cachedPearlescent;

                    SetVehicleCustomPrimaryColour(activeVeh, cR, cG, cB);
                    SetVehicleModColor_1(activeVeh, targetPaint, 0, pearlToApply);
                    SetVehicleExtraColours(activeVeh, pearlToApply, curWheel);
                }
                else
                {
                    SetVehicleCustomSecondaryColour(activeVeh, cR, cG, cB);
                    SetVehicleModColor_2(activeVeh, targetPaint, 0);
                }

                hexBtn.Label = $"[#{cR:X2}{cG:X2}{cB:X2}]";
                UpdateComboPresetState(activeVeh, true);
            };

            hueItem.ItemData = new Action<int>((newH) => { updateHsv(); });
            satItem.ItemData = new Action<int>((newS) => { updateHsv(); });
            valItem.ItemData = new Action<int>((newV) => { updateHsv(); });

            customMenu.AddMenuItem(hexBtn);
            customMenu.AddMenuItem(paintTypeItem);
            customMenu.AddMenuItem(hueItem);
            customMenu.AddMenuItem(satItem);
            customMenu.AddMenuItem(valItem);

            if (isPrimary)
            {
                _primHexBtn = hexBtn;
                _primPaintTypeItem = paintTypeItem;
                _primHueItem = hueItem;
                _primSatItem = satItem;
                _primValItem = valItem;
            }
            else
            {
                _secHexBtn = hexBtn;
                _secPaintTypeItem = paintTypeItem;
                _secHueItem = hueItem;
                _secSatItem = satItem;
                _secValItem = valItem;
            }
        }
        #endregion

        #region In-Place State Synchronization
        public void SyncAllState(int veh, bool updateComboIndex = true)
        {
            _isSyncing = true;
            SetVehicleModKit(veh, 0);

            int curPearl = 0, curWheel = 0;
            GetVehicleExtraColours(veh, ref curPearl, ref curWheel);
            if (curPearl != 0) _cachedPearlescent = curPearl;

            UpdateComboPresetState(veh, updateComboIndex);

            SyncZoneMenu(_primaryMenu, veh, 0);
            SyncZoneMenu(_secondaryMenu, veh, 1);
            SyncZoneMenu(_pearlMenu, veh, 2);
            SyncZoneMenu(_wheelColorMenu, veh, 3);
            SyncZoneMenu(_interiorMenu, veh, 4);
            SyncZoneMenu(_dashboardMenu, veh, 5);

            SyncCustomFields(veh, 0, _primHexBtn, _primPaintTypeItem, _primHueItem, _primSatItem, _primValItem);
            SyncCustomFields(veh, 1, _secHexBtn, _secPaintTypeItem, _secHueItem, _secSatItem, _secValItem);

            _isSyncing = false;
        }

        private void SyncZoneMenu(Menu zoneMenu, int veh, int zoneType)
        {
            int currentColorId = GetZoneColorId(veh, zoneType);
            var items = zoneMenu.GetMenuItems();

            for (int i = 0; i < items.Count; i++)
            {
                if (items[i] is MenuListItem listItem)
                {
                    List<ColorData> palette = null;
                    string catName = "";

                    if (listItem.Text.StartsWith("Metallic")) { palette = MetallicColors; catName = "Metallic"; }
                    else if (listItem.Text.StartsWith("Util")) { palette = UtilColors; catName = "Util"; }
                    else if (listItem.Text.StartsWith("Worn")) { palette = WornColors; catName = "Worn"; }
                    else if (listItem.Text.StartsWith("Matte")) { palette = MatteColors; catName = "Matte"; }
                    else if (listItem.Text.StartsWith("Metal")) { palette = MetalColors; catName = "Metal"; }
                    else if (listItem.Text.StartsWith("Chameleon")) { palette = ChameleonColors; catName = "Chameleon"; }

                    if (palette != null)
                    {
                        int idx = FindColorIndex(palette, currentColorId);
                        listItem.ListIndex = idx;
                        listItem.Text = $"{catName} [{idx + 1}/{palette.Count}]";
                        listItem.Label = $"[{idx + 1}/{palette.Count}]";
                    }
                }
            }
        }

        private void SyncCustomFields(int veh, int zoneType, MenuItem hexBtn, MenuListItem ptItem, MenuListItem hueItem, MenuListItem satItem, MenuListItem valItem)
        {
            if (hexBtn == null || ptItem == null || hueItem == null || satItem == null || valItem == null) return;

            bool isPrimary = (zoneType == 0);
            int r = 255, g = 255, b = 255;
            if (isPrimary) GetVehicleCustomPrimaryColour(veh, ref r, ref g, ref b);
            else GetVehicleCustomSecondaryColour(veh, ref r, ref g, ref b);

            RgbToHsv(r, g, b, out int h, out int s, out int v);
            hexBtn.Label = $"[#{r:X2}{g:X2}{b:X2}]";

            int currentPaintType = 1, curCol = 0, curPearl = 0;
            if (isPrimary) GetVehicleModColor_1(veh, ref currentPaintType, ref curCol, ref curPearl);
            else GetVehicleModColor_2(veh, ref currentPaintType, ref curCol);

            int paintIdx = FindPaintTypeIndex(currentPaintType);
            ptItem.ListIndex = paintIdx;
            ptItem.Text = $"Paint Type [{paintIdx + 1}/{PaintTypeNames.Count}]";
            ptItem.Label = $"[{paintIdx + 1}/{PaintTypeNames.Count}]";

            hueItem.ListIndex = h;
            satItem.ListIndex = s;
            valItem.ListIndex = v;
        }
        #endregion

        #region Helpers & Native Actions
        private static int FindColorIndex(List<ColorData> list, int colorId)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].Id == colorId) return i;
            }
            return 0;
        }

        private static int FindPaintTypeIndex(int paintType)
        {
            for (int i = 0; i < AvailablePaintTypes.Length; i++)
            {
                if (AvailablePaintTypes[i] == paintType) return i;
            }
            return 0;
        }

        private static int GetZoneColorId(int veh, int zoneType)
        {
            int p = 0, s = 0, pearl = 0, wheel = 0, interior = 0, dash = 0;
            GetVehicleColours(veh, ref p, ref s);
            GetVehicleExtraColours(veh, ref pearl, ref wheel);
            GetVehicleInteriorColour(veh, ref interior);
            GetVehicleDashboardColour(veh, ref dash);

            switch (zoneType)
            {
                case 0: return p;
                case 1: return s;
                case 2: return pearl;
                case 3: return wheel;
                case 4: return interior;
                case 5: return dash;
                default: return 0;
            }
        }

        private void ApplyZoneColor(int zoneType, int colorId)
        {
            int ped = PlayerPedId();
            int veh = GetVehiclePedIsIn(ped, false);
            if (veh == 0 || !DoesEntityExist(veh)) return;

            int p = 0, s = 0, pearl = 0, wheel = 0;
            GetVehicleColours(veh, ref p, ref s);
            GetVehicleExtraColours(veh, ref pearl, ref wheel);

            switch (zoneType)
            {
                case 0:
                    ClearVehicleCustomPrimaryColour(veh);
                    SetVehicleColours(veh, colorId, s);
                    SetVehicleExtraColours(veh, pearl, wheel);
                    break;
                case 1:
                    ClearVehicleCustomSecondaryColour(veh);
                    SetVehicleColours(veh, p, colorId);
                    SetVehicleExtraColours(veh, pearl, wheel);
                    break;
                case 2:
                    _cachedPearlescent = colorId;
                    SetVehicleExtraColours(veh, colorId, wheel);
                    break;
                case 3:
                    SetVehicleExtraColours(veh, pearl, colorId);
                    break;
                case 4:
                    SetVehicleInteriorColour(veh, colorId);
                    break;
                case 5:
                    SetVehicleDashboardColour(veh, colorId);
                    break;
            }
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

        private static async Task<string> PromptKeyboardInput(string defaultText, int maxLength, string entryKey = "VMENU2_ENTER_HEX", string titleText = "Enter Text:")
        {
            AddTextEntry(entryKey, titleText);
            DisplayOnscreenKeyboard(1, entryKey, "", defaultText ?? "", "", "", "", maxLength);
            int status;
            while ((status = UpdateOnscreenKeyboard()) == 0) await BaseScript.Delay(0);
            while (IsDisabledControlPressed(0, 201) || IsControlPressed(0, 201) || IsDisabledControlPressed(2, 201) || IsControlPressed(2, 201)) await BaseScript.Delay(0);
            await BaseScript.Delay(100);
            return status == 1 ? GetOnscreenKeyboardResult() : null;
        }
        #endregion
    }
}