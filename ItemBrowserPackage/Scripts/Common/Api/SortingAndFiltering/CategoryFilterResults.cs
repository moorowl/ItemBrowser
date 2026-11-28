using System.Collections.Generic;
using System.Linq;
using ItemBrowser.Utilities;

namespace ItemBrowser.Common.Api.SortingAndFiltering {
	public class CategoryFilterResults {
		public HashSet<ObjectDataCD> Results;

		private CategoryFilterResults(HashSet<ObjectDataCD> matches) {
			Results = matches;
		}

		public bool Matches(ObjectDataCD objectData) {
			if (objectData.variation > 0 && !ObjectUtility.IsPrimaryVariation(objectData))
				return Results.Contains(objectData) || Results.Contains(new ObjectDataCD { objectID = objectData.objectID });
			
			return Results.Contains(objectData);
		}
		
		public static CategoryFilterResults Create(CategoryFilter filter, HashSet<ObjectDataCD> objectsToFilter, int? currentPrimaryCategoryIndex, int? currentSecondaryCategoryIndex) {
			var matches = new HashSet<ObjectDataCD>(objectsToFilter.Count);

			if (currentPrimaryCategoryIndex == null && currentSecondaryCategoryIndex == null) {
				foreach (var objectData in objectsToFilter)
					matches.Add(objectData);
			} else if (currentPrimaryCategoryIndex != null && currentSecondaryCategoryIndex == null) {
				var secondaryCategories = filter.PrimaryCategories[currentPrimaryCategoryIndex.Value].SecondaryCategories;

				foreach (var objectData in objectsToFilter) {
					foreach (var secondaryCategory in secondaryCategories) {
						if (secondaryCategory.Function(objectData)) {
							matches.Add(objectData);
							break;
						}
					}
				}
			} else if (currentPrimaryCategoryIndex != null) {
				var secondaryCategory = filter.PrimaryCategories[currentPrimaryCategoryIndex.Value].SecondaryCategories[currentSecondaryCategoryIndex.Value];

				foreach (var objectData in objectsToFilter) {
					if (secondaryCategory.Function(objectData))
						matches.Add(objectData);
				}
			}

			return new CategoryFilterResults(matches);
		}

		public static bool Equals(CategoryFilterResults a, CategoryFilterResults b) {
			if (a == null || b == null || a.Results.Count != b.Results.Count)
				return false;

			return a.Results.SequenceEqual(b.Results);
		}
	}
}