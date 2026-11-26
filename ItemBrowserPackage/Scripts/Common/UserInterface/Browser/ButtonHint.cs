using System.Text;
using ItemBrowser.Utilities;
using PugMod;

namespace ItemBrowser.Common.UserInterface.Browser {
	public class ButtonHint {
		public static readonly ButtonHint AddFavorite = new("ItemBrowser-ButtonHints/AddFavorite", "ToggleLocking");
		public static readonly ButtonHint RemoveFavorite = new("ItemBrowser-ButtonHints/RemoveFavorite", "ToggleLocking");
		public static readonly ButtonHint AddCollected = new("ItemBrowser-ButtonHints/AddCollected", "UIInteract");
		public static readonly ButtonHint RemoveCollected = new("ItemBrowser-ButtonHints/RemoveCollected", "UIInteract");
		public static readonly ButtonHint DiscoverTemporarily = new("ItemBrowser-ButtonHints/DiscoverTemporarily", "UIInteract");
		public static readonly ButtonHint ExcludeFilter = new("ItemBrowser-ButtonHints/ExcludeFilter", "UISecondInteract");
		public static readonly ButtonHint IncludeFilter = new("ItemBrowser-ButtonHints/IncludeFilter", "UIInteract");
		public static readonly ButtonHint RemoveFilterPrimary = new("ItemBrowser-ButtonHints/RemoveFilter", "UIInteract");
		public static readonly ButtonHint RemoveFilterSecondary = new("ItemBrowser-ButtonHints/RemoveFilter", "UISecondInteract");
		public static readonly ButtonHint Give = new("ItemBrowser-ButtonHints/Give", "ControlMapper/ItemBrowser-SpawnItem");
		public static readonly ButtonHint GoBack = new("ItemBrowser-ButtonHints/GoBack", "UIInteract");
		public static readonly ButtonHint RestoreDefaults = new("ItemBrowser-ButtonHints/RestoreDefaults", "UISecondInteract");
		public static readonly ButtonHint ViewSource = new("ItemBrowser-ButtonHints/ViewSource", "UIInteract");
		public static readonly ButtonHint ViewUsagePrimary = new("ItemBrowser-ButtonHints/ViewUsage", "UIInteract");
		public static readonly ButtonHint ViewUsageSecondary = new("ItemBrowser-ButtonHints/ViewUsage", "UISecondInteract");
		public static readonly ButtonHint CycleTabLeft = new("ItemBrowser-ButtonHints/CycleTabLeft", "ZoomOutMap");
		public static readonly ButtonHint CycleTabRight = new("ItemBrowser-ButtonHints/CycleTabRight", "ZoomInMap");
		public static readonly ButtonHint CycleCategoryLeft = new("ItemBrowser-ButtonHints/CycleCategoryLeft", "ZoomOutMap");
		public static readonly ButtonHint CycleCategoryRight = new("ItemBrowser-ButtonHints/CycleCategoryRight",  "ZoomInMap");
		public static readonly ButtonHint CycleSourceLeft = new("ItemBrowser-ButtonHints/CycleSourceLeft", "MapPreviousMarker");
		public static readonly ButtonHint CycleSourceRight = new("ItemBrowser-ButtonHints/CycleSourceRight", "MapNextMarker");
        public static readonly ButtonHint SearchClear = new("ItemBrowser-ButtonHints/SearchClear", "UISecondInteract");
        public static readonly ButtonHint SearchHighlight = new("ItemBrowser-ButtonHints/SearchHighlight", "UIInteract", 2);
		public static readonly ButtonHint ToggleBrowser = new("ItemBrowser-ButtonHints/ToggleBrowser", "ControlMapper/ItemBrowser-ToggleBrowser");
		
		private readonly string _name;
		private readonly string _binding;
		private readonly int _pressesRequired;

		public ButtonHint(string name, string binding, int pressesRequired = 1) {
			_name = name;
			_binding = binding;
			_pressesRequired = pressesRequired;
		}

		public (string GlyphText, string NameText, string AmountText) GetLocalizedDescription(object[] formatFields = null) {
			var glyphText = GetInputGlyph(_binding) ?? "?";
			var nameText = API.Localization.GetLocalizedTerm(_name) ?? _name;
			if (formatFields is { Length: >= 1 })
				nameText = string.Format(nameText, formatFields);

			var optionalAmountText = _pressesRequired > 1 ? $"x{_pressesRequired}" : "";

			return (glyphText, nameText, optionalAmountText);
		}
		
		private static string GetInputGlyph(string binding) {
			var prefersJoystick = Manager.input.IsAnyGamepadConnected() && !UserInterfaceUtility.IsUsingMouseOrKeyboard;
			return prefersJoystick ? Manager.ui.GetShortCutString(binding, true, true) : Manager.ui.GetShortCutString(binding, false);
		}
	}
}