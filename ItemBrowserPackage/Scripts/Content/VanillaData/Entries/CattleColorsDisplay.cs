using ItemBrowser.Common.Api.Entries;
using ItemBrowser.Common.UserInterface.SlotIcons;
using ItemBrowser.Common.UserInterface.Browser;
using PugMod;

namespace ItemBrowser.Content.VanillaData.Entries {
	public class CattleColorsDisplay : ObjectEntryDisplay<CattleColors> {
		public ItemBrowserSlot cattleSlot;
		public PugText colorIndexText;
		public string colorIndexTerm;

		protected override void OnRender(CattleColors entry) {
			cattleSlot.Icon = new BasicSlotIcon(new ObjectDataCD {
				objectID = entry.Cattle,
				variation = entry.ColorIndex
			});

			var text = string.Format(API.Localization.GetLocalizedTerm(colorIndexTerm) ?? colorIndexTerm, entry.ColorIndex + 1);
			colorIndexText.Render(text);
		}

		protected override void OnRenderDescription(CattleColors entry, EntryDescriptionButton description) { }
	}
}