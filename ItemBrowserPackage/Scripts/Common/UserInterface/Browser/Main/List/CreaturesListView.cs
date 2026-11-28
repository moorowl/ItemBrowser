using System.Collections.Generic;
using ItemBrowser.Common.Api;
using ItemBrowser.Common.Api.SortingAndFiltering;

namespace ItemBrowser.Common.UserInterface.Browser { 
	public class CreaturesListView : ObjectListView {
		public override List<Sorter> GetSorters() {
			return ItemBrowserAPI.Registry.CreatureSorters;
		}

		public override List<(string Group, Filter Filter)> GetFilters() {
			return ItemBrowserAPI.Registry.CreatureFilters;
		}
		
		public override List<CategoryFilter> GetCategoryFilters() {
			return ItemBrowserAPI.Registry.CreatureCategoryFilters;
		}

		public override HashSet<ObjectDataCD> GetIncludedObjects() {
			return ItemBrowserAPI.Registry.Creatures;
		}
	}
}