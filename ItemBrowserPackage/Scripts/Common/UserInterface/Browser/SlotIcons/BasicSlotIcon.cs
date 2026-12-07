using System.Collections.Generic;
using ItemBrowser.Common.Api;
using ItemBrowser.Common.Input;
using ItemBrowser.Common.Options;
using ItemBrowser.Common.Options.DiscoveredObjects;
using ItemBrowser.Common.UserInterface.Browser;
using ItemBrowser.Utilities;
using ItemBrowser.Utilities.DataStructures;
using PugTilemap;

namespace ItemBrowser.Common.UserInterface.SlotIcons {
	public class BasicSlotIcon : SlotIcon {
		private static readonly Dictionary<ObjectID, int> LevelOverrides = new();

		public override ContainedObjectsBuffer ContainedObject {
			get {
				var baseObjectData = _objectsToDisplay.CurrentObjectData;
				return new ContainedObjectsBuffer {
					objectData = new ObjectDataCD {
						objectID = baseObjectData.objectID,
						amount = baseObjectData.amount,
						variation = LevelOverrides.TryGetValue(baseObjectData.objectID, out var levelOverride) ? levelOverride : baseObjectData.variation,
						variationUpdateCount = baseObjectData.variationUpdateCount
					}
				};
			}
		}
		public override (int Min, int Max) Amount { get; } = (1, 1);

		private readonly CyclingObjectData _objectsToDisplay;

		public BasicSlotIcon(ObjectDataCD objectData) {
			_objectsToDisplay = new CyclingObjectData(new ObjectDataCD[] {
				objectData
			});

			Amount = (objectData.amount, objectData.amount);
		}

		public BasicSlotIcon(ObjectDataCD objectData, (int Min, int Max) amount) : this(objectData) {
			Amount = amount;
		}

		public BasicSlotIcon(ObjectDataCD objectData, int amount) : this(objectData) {
			Amount = (amount, amount);
		}

		public BasicSlotIcon(params ObjectDataCD[] objectData) {
			_objectsToDisplay = new CyclingObjectData(objectData);
		}

		public override void Update(SlotUIBase slot) {
			_objectsToDisplay.Update(slot);

			if (slot is ItemBrowserSlot { IsSelected: true })
				UpdateLevelOverriding();
		}

		private void UpdateLevelOverriding() {
			var canBeUpgraded = ObjectCategoryTagsCD.HasTag(PugDatabase.GetComponent<ObjectCategoryTagsCD>(ContainedObject.objectID).tagsBitMask, ObjectCategoryTag.CanBeUpgraded);

			if (canBeUpgraded) {
				var baseLevel = PugDatabase.GetComponent<LevelCD>(ContainedObject.objectID).level;
				var currentLevelOverride = LevelOverrides.GetValueOrDefault(ContainedObject.objectID, baseLevel);
				var newLevelOverride = currentLevelOverride;

				if (currentLevelOverride > baseLevel) {
					ItemBrowserAPI.ItemBrowserUI.ShowButtonHint(ButtonHint.PreviousLevel);
					
					if (InputHelper.IsPreviewPreviousLevelHeld)
						newLevelOverride--;
				}

				if (currentLevelOverride < LevelScaling.GetMaxLevel()) {
					ItemBrowserAPI.ItemBrowserUI.ShowButtonHint(ButtonHint.NextLevel);
					
					if (InputHelper.IsPreviewNextLevelHeld)
						newLevelOverride++;
				}

				if (newLevelOverride != currentLevelOverride) {
					if (newLevelOverride == baseLevel)
						LevelOverrides.Remove(ContainedObject.objectID);
					else
						LevelOverrides[ContainedObject.objectID] = newLevelOverride;
				}
			}
		}
		
		public override bool HasBeenDiscovered(SlotUIBase slot, out float temporaryTimeRemaining) {
			return DiscoveredTracker.HasBeenDiscoveredInDiscoveryMode(_objectsToDisplay.CurrentObjectData, out temporaryTimeRemaining);
		}

		public override void SetTemporarilyDiscovered(SlotUIBase slot, float? duration = null) {
			DiscoveredTracker.SetTemporarilyDiscovered(_objectsToDisplay.CurrentObjectData, duration);
		}

		public override bool ShowDetails(SlotUIBase slot, DetailsTab initialTab) {
			return ItemBrowserAPI.ItemBrowserUI.ShowDetails(_objectsToDisplay.CurrentObjectData, initialTab);
		}

		public override TextAndFormatFields GetHoverTitle(SlotUIBase slot) {
			var objectName = new TextAndFormatFields {
				text = ObjectUtility.GetLocalizedDisplayNameOrDefault(_objectsToDisplay.CurrentObjectData),
				dontLocalize = true
			};
			
			if (!DiscoveredTracker.HasBeenDiscoveredInDiscoveryMode(_objectsToDisplay.CurrentObjectData, out _)) {
				objectName = new TextAndFormatFields {
					text = "ItemBrowser-General/Undiscovered"
				};
			}

			var objectInfo = PugDatabase.GetObjectInfo(_objectsToDisplay.CurrentObjectData.objectID);
			if (objectInfo != null)
				objectName.color = Manager.text.GetRarityColor(objectInfo.rarity);

			return objectName;
		}

		public override List<TextAndFormatFields> GetHoverDescription(SlotUIBase slot) {
			if (!DiscoveredTracker.HasBeenDiscoveredInDiscoveryMode(_objectsToDisplay.CurrentObjectData, out _))
				return new List<TextAndFormatFields>();
			
			var objectData = _objectsToDisplay.CurrentObjectData;
			var term = ObjectUtility.GetInternalName(objectData);

			var nameTermOverride = Manager.ui.itemOverridesTable.GetNameTermOverride(objectData);
			if (nameTermOverride != null)
				term = nameTermOverride;

			var lines = new List<TextAndFormatFields>();
			var showTechnicalInfo = InputHelper.IsShowTechnicalInfoHeld;

			if (!showTechnicalInfo) {
				lines.Add(new TextAndFormatFields {
					text = $"Items/{term}Desc"
				});
			}

			var objectInfo = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation);
			if (showTechnicalInfo && objectInfo != null) {
				// object id
				lines.Add(new TextAndFormatFields {
					text = "ItemBrowser-TechnicalInfo/ObjectIdAndVariation",
					color = UserInterfaceUtility.DescriptionColor
				});
				lines.Add(new TextAndFormatFields {
					text = $"- {(int)objectData.objectID}:{objectData.variation}",
					dontLocalize = true
				});
				
				// internal name
				lines.Add(new TextAndFormatFields {
					text = "ItemBrowser-TechnicalInfo/InternalName",
					color = UserInterfaceUtility.DescriptionColor
				});
				lines.Add(new TextAndFormatFields {
					text = $"- {ObjectUtility.GetInternalName(objectData.objectID)}",
					dontLocalize = true
				});
				
				// tile
				if (PugDatabase.TryGetComponent<TileCD>(objectData, out var tileCD)) {
					lines.Add(new TextAndFormatFields {
						text = "ItemBrowser-TechnicalInfo/TilesetAndTileType",
						color = UserInterfaceUtility.DescriptionColor
					});
					
					var isBlock = tileCD.tileType == TileType.wall && TileUtility.IsBlock(tileCD.tileType, (Tileset) tileCD.tileset);
					lines.Add(new TextAndFormatFields {
						text = isBlock ? $"- {(Tileset)tileCD.tileset} ({TileType.wall} / {TileType.ground})" : $"- {(Tileset)tileCD.tileset} ({tileCD.tileType})",
						dontLocalize = true
					});
				}

				// authoring
				var authoringPrefab = objectInfo.prefabInfo.GetAuthoring();
				if (authoringPrefab != null) {
					lines.Add(new TextAndFormatFields {
						text = "ItemBrowser-TechnicalInfo/AuthoringPrefab",
						color = UserInterfaceUtility.DescriptionColor
					});
					lines.Add(new TextAndFormatFields {
						text = $"- {authoringPrefab.name}",
						dontLocalize = true
					});
				}
				if (objectInfo.prefabInfo.authoringRef.hasAddress) {
					lines.Add(new TextAndFormatFields {
						text = $"- {objectInfo.prefabInfo.authoringRef.address.ToString()}",
						dontLocalize = true
					});
				}

				// graphical
				var graphicalPrefab = objectInfo.prefabInfo.GetGraphical();
				if (graphicalPrefab != null) {
					lines.Add(new TextAndFormatFields {
						text = "ItemBrowser-TechnicalInfo/GraphicalPrefab",
						color = UserInterfaceUtility.DescriptionColor
					});
					lines.Add(new TextAndFormatFields {
						text = $"- {graphicalPrefab.name}",
						dontLocalize = true
					});
				}
				if (objectInfo.prefabInfo.graphicalRef.hasAddress) {
					lines.Add(new TextAndFormatFields {
						text = $"- {objectInfo.prefabInfo.graphicalRef.address.ToString()}",
						dontLocalize = true
					});
				}
			}

			if (objectData.objectID != ObjectID.None && OptionsManager.Instance.ShowSourceMod) {
				var associatedMod = ModUtility.GetAssociatedMod(objectData);
				lines.Add(new TextAndFormatFields {
					text = ModUtility.GetDisplayName(associatedMod),
					dontLocalize = true,
					color = UserInterfaceUtility.DescriptionColor
				});
			}

			if (ItemBrowserAPI.IsItemIndexed(objectData) && !showTechnicalInfo) {
				MaterialInfoUtility.GetTotalAmountInInventoryAndNearbyChests(Manager.main.player, objectData, out var inInventory, out var inNearbyChests);

				if (inInventory > 0 || inNearbyChests > 0) {
					lines.Add(new TextAndFormatFields {
						text = "ItemBrowser-General/AmountInInventory",
						formatFields = new[] {
							(inInventory + inNearbyChests).ToString()
						},
						dontLocalizeFormatFields = true,
						color = UserInterfaceUtility.AlmostWhiteColor
					});
				}
			}

			return lines;
		}

		public override List<TextAndFormatFields> GetHoverStats(SlotUIBase slot, bool previewReinforced) {
			if (!HasBeenDiscovered(slot, out _))
				return base.GetHoverStats(slot, previewReinforced);

			var lines = new List<TextAndFormatFields>();

			if (!InputHelper.IsShowTechnicalInfoHeld) {
				if (LevelOverrides.ContainsKey(ContainedObject.objectID)) {
					lines.Add(new TextAndFormatFields {
						text = "ItemBrowser-General/PreviewingLevel",
						formatFields = new[] {
							PugDatabase.GetComponent<LevelCD>(ContainedObject.objectID).level.ToString()
						},
						dontLocalizeFormatFields = true,
						color = ItemBrowserAPI.ItemBrowserUI.GetPreviewingLevelColor()
					});
				}
				
				lines.AddRange(slot.GetHoverStats(ContainedObject, previewReinforced, false) ?? new List<TextAndFormatFields>());
			}

			var displayNameNote = ObjectUtility.GetUnlocalizedDisplayNameNote(_objectsToDisplay.CurrentObjectData);
			if (displayNameNote == null)
				return lines;

			lines.Insert(0, new TextAndFormatFields {
				text = displayNameNote,
				color = UserInterfaceUtility.DescriptionColor
			});

			return lines;
		}
	}
}