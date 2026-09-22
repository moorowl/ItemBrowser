using System.Collections.Generic;
using System.Linq;
using ItemBrowser.Common.Api.Entries;
using ItemBrowser.Utilities;
using UnityEngine;

namespace ItemBrowser.Content.VanillaData.Entries {
	public record PetColors : ObjectEntry {
		public override ObjectEntryCategory Category => new("ItemBrowser-ObjectEntryNames/PetColors", ObjectID.PaintBrushGreen, VanillaPriorities.PetColors);
		
		public ObjectID Pet { get; set; }
		public int PaletteIndex { get; set; }
		public string PaletteName { get; set; }
		
		public class Provider : ObjectEntryProvider {
			public override void Register(ObjectEntryRegistry registry, List<(ObjectData ObjectData, GameObject Authoring)> allObjects) {
				foreach (var (objectData, _) in allObjects) {
					if (!PugDatabase.TryGetComponent<PetCD>(objectData, out var petCD) || petCD.maxSkins < 2)
						continue;

					var petSkins = Manager.ui.petInfosTable.GetPetSkinInfo(objectData.objectID);
					if (petSkins == null)
						continue;

					for (var i = 0; i < petCD.maxSkins; i++) {
						var entry = new PetColors {
							Pet = objectData.objectID,
							PaletteIndex = i,
							PaletteName = FormatPaletteName(petSkins.skins[i].gradientMapRef.Get()?.name)
						};
						registry.Register(ObjectEntryType.Usage, objectData, entry);
					}
				}
			}

			private static string FormatPaletteName(string name) {
				if (name == null)
					return null;
				
				var firstUnderscore = name.IndexOf('_');
				var lastUnderscore = name.LastIndexOf('_');
				if (firstUnderscore == lastUnderscore || lastUnderscore == -1 || lastUnderscore >= name.Length - 1)
					return "default";
				
				return name[(lastUnderscore + 1)..].ToLowerInvariant();
			}
		}
	}
}