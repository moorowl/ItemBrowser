using System.Collections.Generic;
using ItemBrowser.Utilities;

namespace ItemBrowser.Common.UserInterface.Browser {
	public class CategoryFilterButton : ItemBrowserButton {
		public ObjectListView objectListView;
		
		public override List<TextAndFormatFields> GetHoverDescription() {
			return new List<TextAndFormatFields> {
				new() {
					text = objectListView.CurrentCategoryFilter.Name,
					color = UserInterfaceUtility.DescriptionColor
				}
			};
		}
	}
}