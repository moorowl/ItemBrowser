using System.Text;
using ItemBrowser.Utilities;
using PugMod;

namespace ItemBrowser.Common.UserInterface.Browser {
	public class ButtonHint {
		public static readonly ButtonHint AddFavorite = Binding("ItemBrowser-ButtonHints/AddFavorite", "ToggleLocking");
		public static readonly ButtonHint RemoveFavorite = Binding("ItemBrowser-ButtonHints/RemoveFavorite", "ToggleLocking");
		public static readonly ButtonHint AddCollected = Binding("ItemBrowser-ButtonHints/AddCollected", "UIInteract");
		public static readonly ButtonHint RemoveCollected = Binding("ItemBrowser-ButtonHints/RemoveCollected", "UIInteract");
		public static readonly ButtonHint DiscoverTemporarily = Binding("ItemBrowser-ButtonHints/DiscoverTemporarily", "UIInteract");
		public static readonly ButtonHint ExcludeFilter = Binding("ItemBrowser-ButtonHints/ExcludeFilter", "UISecondInteract");
		public static readonly ButtonHint IncludeFilter = Binding("ItemBrowser-ButtonHints/IncludeFilter", "UIInteract");
		public static readonly ButtonHint RemoveFilterPrimary = Binding("ItemBrowser-ButtonHints/RemoveFilter", "UIInteract");
		public static readonly ButtonHint RemoveFilterSecondary = Binding("ItemBrowser-ButtonHints/RemoveFilter", "UISecondInteract");
		public static readonly ButtonHint Give = Binding("ItemBrowser-ButtonHints/Give", "ControlMapper/ItemBrowser-SpawnItem");
		public static readonly ButtonHint GoBack = Binding("ItemBrowser-ButtonHints/GoBack", "UIInteract");
		public static readonly ButtonHint RestoreDefaults = Binding("ItemBrowser-ButtonHints/RestoreDefaults", "UISecondInteract");
		public static readonly ButtonHint ViewSource = Binding("ItemBrowser-ButtonHints/ViewSource", "UIInteract");
		public static readonly ButtonHint ViewUsagePrimary = Binding("ItemBrowser-ButtonHints/ViewUsage", "UIInteract");
		public static readonly ButtonHint ViewUsageSecondary = Binding("ItemBrowser-ButtonHints/ViewUsage", "UISecondInteract");
		public static readonly ButtonHint CycleTabLeft = Binding("ItemBrowser-ButtonHints/CycleTabLeft", "ZoomOutMap");
		public static readonly ButtonHint CycleTabRight = Binding("ItemBrowser-ButtonHints/CycleTabRight", "ZoomInMap");
		public static readonly ButtonHint CycleCategoryLeft = Binding("ItemBrowser-ButtonHints/CycleCategoryLeft", "ZoomOutMap");
		public static readonly ButtonHint CycleCategoryRight = Binding("ItemBrowser-ButtonHints/CycleCategoryRight", "ZoomInMap");
		public static readonly ButtonHint CycleSourceLeft = Binding("ItemBrowser-ButtonHints/CycleSourceLeft", "MapPreviousMarker");
		public static readonly ButtonHint CycleSourceRight = Binding("ItemBrowser-ButtonHints/CycleSourceRight", "MapNextMarker");
		public static readonly ButtonHint SearchClear = Binding("ItemBrowser-ButtonHints/SearchClear", "UISecondInteract");
		public static readonly ButtonHint SearchHighlight = Binding("ItemBrowser-ButtonHints/SearchHighlight", "UIInteract", 2);
		public static readonly ButtonHint ToggleBrowser = Binding("ItemBrowser-ButtonHints/ToggleBrowser", "ControlMapper/ItemBrowser-ToggleBrowser");
		public static readonly ButtonHint PreviousLevel = Static("ItemBrowser-ButtonHints/PreviousLevel", "[");
		public static readonly ButtonHint NextLevel = Static("ItemBrowser-ButtonHints/NextLevel", "]");

		private readonly string _name;
		private readonly string _binding;
		private readonly string _key;
		private readonly int _pressesRequired;

		private ButtonHint(string name, string binding, string key, int pressesRequired = 1) {
			_name = name;
			_binding = binding;
			_key = key;
			_pressesRequired = pressesRequired;
		}

		public (string GlyphText, string NameText, string AmountText) GetLocalizedDescription(object[] formatFields = null) {
			var glyphText = _key ?? (GetInputGlyph(_binding) ?? "?");
			var nameText = API.Localization.GetLocalizedTerm(_name) ?? _name;
			if (formatFields is { Length: >= 1 })
				nameText = string.Format(nameText, formatFields);

			var optionalAmountText = _pressesRequired > 1 ? $"x{_pressesRequired}" : "";

			return (glyphText, nameText, optionalAmountText);
		}

		private static ButtonHint Binding(string name, string binding, int pressesRequired = 1) {
			return new ButtonHint(name, binding, null, pressesRequired);
		}

		private static ButtonHint Static(string name, string key, int pressesRequired = 1) {
			return new ButtonHint(name, null, key, pressesRequired);
		}

		private static string GetInputGlyph(string binding) {
			var prefersJoystick = Manager.input.IsAnyGamepadConnected() && !UserInterfaceUtility.IsUsingMouseOrKeyboard;
			return prefersJoystick ? Manager.ui.GetShortCutString(binding, true, true) : Manager.ui.GetShortCutString(binding, false);
		}
	}
}