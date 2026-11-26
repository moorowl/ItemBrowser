using ItemBrowser.Common.Api.Entries;
using ItemBrowser.Common.UserInterface.SlotIcons;
using ItemBrowser.Common.UserInterface.Browser;
using PugMod;

namespace ItemBrowser.Content.VanillaData.Entries {
	public class PetColorsDisplay : ObjectEntryDisplay<PetColors> {
		public ItemBrowserSlot petSlot;
		public PugText colorText;
		public string colorTerm;

		protected override void OnRender(PetColors entry) {
			petSlot.Icon = new BasicSlotIcon(new ObjectDataCD {
				objectID = entry.Pet,
				variationUpdateCount = entry.PaletteIndex
			});

			var text = string.Format(API.Localization.GetLocalizedTerm(colorTerm) ?? colorTerm, entry.PaletteIndex + 1, entry.PaletteName);
			colorText.Render(text);
		}

		protected override void OnRenderDescription(PetColors entry, EntryDescriptionButton description) { }
	}
}