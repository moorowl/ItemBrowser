using System.Collections.Generic;
using UnityEngine;

namespace ItemBrowser.Common.Api.SortingAndFiltering {
	public record CategoryFilter {
		public readonly string Name;
		public string[] NameFormatFields { get; set; }
		public bool LocalizeNameFormatFields { get; set; } = true;

		public List<PrimaryCategory> PrimaryCategories { get; set; } = new();
		public FilterAndSorterScope Scope { get; set; } = FilterAndSorterScope.All;
		
		public CategoryFilter(string name) {
			Name = name;
		}
		
		public record PrimaryCategory {
			public readonly string Name;
			public string[] NameFormatFields { get; set; }
			public bool LocalizeNameFormatFields { get; set; } = true;
			
			public Sprite IconFromSprite { get; set; }
			public ObjectID IconFromObject { get; set; }
			public string Symbol { get; set; } = "?";

			public List<SecondaryCategory> SecondaryCategories = new();

			public PrimaryCategory(string name) {
				Name = name;
			}
		}

		public record SecondaryCategory {
			public readonly string Name;
			public string[] NameFormatFields { get; set; }
			public bool LocalizeNameFormatFields { get; set; } = true;
			
			public Sprite IconFromSprite { get; set; }
			public ObjectID IconFromObject { get; set; }
			public string Symbol { get; set; } = "?";

			public Filter.FilterDelegate Function { get; set; }

			public SecondaryCategory(string name) {
				Name = name;
			}
		}
	}
}