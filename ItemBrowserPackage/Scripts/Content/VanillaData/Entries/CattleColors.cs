using System.Collections.Generic;
using ItemBrowser.Common.Api.Entries;
using UnityEngine;

namespace ItemBrowser.Content.VanillaData.Entries {
	public record CattleColors : ObjectEntry {
		// TODO This assumes all cattle will have 5 variations, maybe change to support mods that add a different amount (or no variations?)
		public const int MaxCattleColors = 5;
		
		public override ObjectEntryCategory Category => new("ItemBrowser-ObjectEntryNames/CattleColors", ObjectID.PaintBrushYellow, VanillaPriorities.CattleColors);
		
		public ObjectID Cattle { get; set; }
		public int ColorIndex { get; set; }
		
		public class Provider : ObjectEntryProvider {
			public override void Register(ObjectEntryRegistry registry, List<(ObjectData ObjectData, GameObject Authoring)> allObjects) {
				foreach (var (objectData, _) in allObjects) {
					if (!PugDatabase.HasComponent<CattleCD>(objectData))
						continue;

					for (var i = 0; i < MaxCattleColors; i++) {
						var entry = new CattleColors {
							Cattle = objectData.objectID,
							ColorIndex = i
						};
						registry.Register(ObjectEntryType.Usage, objectData, entry);
					}
				}
			}
		}
	}
}