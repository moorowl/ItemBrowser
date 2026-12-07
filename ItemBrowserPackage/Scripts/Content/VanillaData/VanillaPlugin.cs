using System;
using System.Collections.Generic;
using System.Linq;
using I2.Loc;
using ItemBrowser.Common.Api;
using ItemBrowser.Common.Api.Entries;
using ItemBrowser.Common.Api.SortingAndFiltering;
using ItemBrowser.Common.Options;
using ItemBrowser.Common.Options.DiscoveredObjects;
using ItemBrowser.Common.UserInterface.Browser;
using ItemBrowser.Content.VanillaData.Entries;
using ItemBrowser.Utilities;
using Pug.Properties;
using PugMod;
using UnityEngine;

namespace ItemBrowser.Content.VanillaData {
	public class VanillaPlugin : ItemBrowserPlugin {
		public override bool AutomaticallyRegisterFromAssets => true;

		private const int CattleVariationCount = 5;

		public override void OnEarlyRegister(ItemBrowserRegistry registry) {
			foreach (var objectData in ObjectUtility.GetAllObjects()) {
				if (IsItemIndexed(objectData))
					registry.AddItem(objectData);

				if (IsCreatureIndexed(objectData))
					registry.AddCreature(objectData);
				
				if (IsTechnicalObject(objectData))
					registry.AddTechnicalObject(objectData);
					
				if (IsDeprecatedObject(objectData))
					registry.AddDeprecatedObject(objectData);
			}

			foreach (var objectData in ObjectUtility.GetAllObjectsAndCookedFood()) {
				if (PugDatabase.HasComponent<CookingIngredientCD>(objectData) || (objectData.variation > 0 && PugDatabase.HasComponent<CookedFoodCD>(objectData)))
					registry.AddToCooking(objectData);
			}
		}

		public override void OnRegister(ItemBrowserRegistry registry) {
			AddProviders(registry);
		}

		public override void OnLateRegister(ItemBrowserRegistry registry) {
			foreach (var objectData in ObjectUtility.GetAllObjects()) {
				if (IsChecklistObject(objectData)) {
					if (PugDatabase.HasComponent<PetSkinPoolBuffer>(objectData)) {
						var petSkinPoolBuffer = PugDatabase.GetBuffer<PetSkinPoolBuffer>(objectData);
						if (petSkinPoolBuffer.Length >= 1) {
							for (var i = 0; i < petSkinPoolBuffer.Length; i++) {
								registry.AddToChecklist(new ObjectDataCD {
									objectID = objectData.objectID,
									variationUpdateCount = i
								});
							}
						}
					} else if (PugDatabase.HasComponent<CattleCD>(objectData)) {
						// TODO This assumes all cattle will have 5 variations, maybe change to support mods that add a different amount (or no variations?)
						for (var i = 0; i < CattleVariationCount; i++) {
							registry.AddToChecklist(new ObjectDataCD {
								objectID = objectData.objectID,
								variation = i
							});
						}
					} else {
						registry.AddToChecklist(new ObjectDataCD {
							objectID = objectData.objectID,
							variation = objectData.variation
						});
					}
				}
			}

			AddSorters(registry);
			AddFilters(registry);
		}

		private static void AddProviders(ItemBrowserRegistry registry) {
			var providers = new ObjectEntryProvider[] {
				new ArchaeologistDrops.Provider(),
				new BackgroundPerks.Provider(),
				new CattleProduce.Provider(),
				new Crafting.Provider(),
				new Drops.Provider(),
				new Farming.Provider(),
				new Fishing.Provider(),
				new JewelryCrafter.Provider(),
				new LockedChestDrops.Provider(),
				new Merchant.Provider(),
				new NaturalSpawnInitial.Provider(),
				new NaturalSpawnRespawn.Provider(),
				new OreBoulderExtraction.Provider(),
				new Salvaging.Provider(),
				new Trading.Provider(),
				new Loot.Provider(),
				new ChallengeArenaReward.Provider(),
				new VanillaData.Entries.VendingMachine.Provider(),
				new StructureContents.Provider(),
				new NaturalSpawnAroundObject.Provider(),
				new TerrainGeneration.Provider(),
				new MerchantSpawning.Provider(),
				new Miscellaneous.Provider(),
				new Breeding.Provider(),
				new CreatureSummoning.Provider(),
				new UpgradeMaterial.Provider(),
				new DropsWhenDamaged.Provider(),
				new Unlocking.Provider(),
				new Bucketing.Provider(),
				new CookingIngredient.Provider(),
				new TerritoryContents.Provider(),
				new SeedExtracting.Provider(),
				new CritterCatching.Provider(),
				new PetTalents.Provider(),
				new Saddling.Provider(),
				new CattleColors.Provider(),
				new PetColors.Provider()
			};
			
			foreach (var provider in providers)
				registry.AddEntryProvider(provider);
		}
		
		private static void AddSorters(ItemBrowserRegistry registry) {
			registry.AddSorter(new Sorter("ItemBrowser-Sorters/Alphabetical") {
				Function = allObjectData => allObjectData.OrderByDescending(objectData => {
					if (PugDatabase.HasComponent<CookedFoodCD>(objectData)) {
						var primaryIngredient = CookedFoodCD.GetPrimaryIngredientFromVariation(objectData.variation);
						var secondaryIngredient = CookedFoodCD.GetSecondaryIngredientFromVariation(objectData.variation);

						if (primaryIngredient != ObjectID.None && secondaryIngredient != ObjectID.None)
							return $"{ObjectUtility.GetLocalizedDisplayName(primaryIngredient)}+{ObjectUtility.GetLocalizedDisplayName(secondaryIngredient)}";
					}

					return ObjectUtility.GetLocalizedDisplayName(objectData) ?? $"ZZZ+{ObjectUtility.GetInternalName(objectData)}:{objectData.variation}";
				}, StringComparer.Create(LocalizationManager.CurrentCulture, true)),
				Scope = FilterAndSorterScope.All
			});
			registry.AddSorter(new Sorter("ItemBrowser-Sorters/InternalIndex") {
				Function = allObjectData => allObjectData.OrderBy(objectData => (int) objectData.objectID * 10000 + objectData.variation),
				AdditionalInfoFunction = objectData => $"{(int) objectData.objectID}:{objectData.variation}",
				Scope = FilterAndSorterScope.All
			});
			registry.AddSorter(new Sorter("ItemBrowser-Sorters/Damage") {
				Function = allObjectData => allObjectData.OrderBy(ObjectUtility.GetDamage),
				AdditionalInfoFunction = objectData => {
					var damage = ObjectUtility.GetDamage(objectData);
					if (damage == 0)
						return null;
					
					var damageVariance = (int) (damage * 0.1f);
					return $"{(damage - damageVariance).ToString()}-{(damage + damageVariance).ToString()}";
				},
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist
			});
			registry.AddSorter(new Sorter("ItemBrowser-Sorters/Armor") {
				Function = allObjectData => allObjectData.OrderBy(ObjectUtility.GetArmor),
				AdditionalInfoFunction = objectData => {
					var armor = ObjectUtility.GetArmor(objectData);
					return armor > 0 ? $"+{armor:0.#}" : null;
				},
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist
			});
			registry.AddSorter(new Sorter("ItemBrowser-Sorters/Level") {
				Function = allObjectData => allObjectData.OrderBy(ObjectUtility.GetBaseLevel),
				AdditionalInfoFunction = objectData => {
					var baseLevel = ObjectUtility.GetBaseLevel(objectData);
					return baseLevel > 0 ? baseLevel.ToString() : null;
				},
				Scope = FilterAndSorterScope.All
			});
			registry.AddSorter(new Sorter("ItemBrowser-Sorters/Value") {
				Function = allObjectData => allObjectData.OrderBy(objectData => ObjectUtility.GetValue(objectData)),
				AdditionalInfoFunction = objectData => {
					var value = ObjectUtility.GetValue(objectData);
					return value != 0 ? value.ToString() : null;
				},
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist
			});
		}
		
		private static void AddFilters(ItemBrowserRegistry registry) {
			registry.AddCategoryFilter(new CategoryFilter("ItemBrowser-CategoryFilters/None") {
				Scope = FilterAndSorterScope.All
			});

			AddFilters_CreativeCategory(registry);
			AddFilters_AddedByNew(registry);
			//AddFilters_AddedBy(registry);
			AddFilters_Damage(registry);
			AddFilters_Equipment(registry);
			AddFilters_Type(registry);
			AddFilters_Utility(registry);
			AddFilters_Faction(registry);
			AddFilters_Rarity(registry);
			AddFilters_Level(registry);
			AddFilters_PlacementSize(registry);
			AddFilters_SourcesAndUsages(registry);
			AddFilters_VersionAdded(registry);
		}

		private static void AddFilters_CreativeCategory(ItemBrowserRegistry registry) {
			var objectIdToCategory = new Dictionary<ObjectID, HashSet<DataBlockAddress>>();
			var objectIDCategoryCollection = Manager.ui.parentCategoryCollection.Get();
			
			foreach (ObjectIDCategoryDataBlock parentCategory in objectIDCategoryCollection) {
				if (parentCategory.icon != null && parentCategory.orderedSubCategories != null) {
					foreach (ObjectIDCategoryDataBlock subCategory in parentCategory.orderedSubCategories.Get()) {
						if (subCategory.icon != null) {
							subCategory.UpdateObjectIdsSet();

							foreach (var objectId in subCategory.ObjectIds) {
								if (!objectIdToCategory.ContainsKey(objectId))
									objectIdToCategory[objectId] = new HashSet<DataBlockAddress>();

								objectIdToCategory[objectId].Add(subCategory.address);
							}
						}
					}
				}
			}

			foreach (var scope in new[] { FilterAndSorterScope.Items, FilterAndSorterScope.Creatures, FilterAndSorterScope.Checklist }) {
				var relevantObjects = GetIndexedObjectsBasedOnScope(ObjectUtility.GetAllObjects().ToHashSet(), scope);
				var primaryCategories = new List<CategoryFilter.PrimaryCategory>();

				foreach (ObjectIDCategoryDataBlock parentCategory in objectIDCategoryCollection) {
					if (parentCategory.icon == null || parentCategory.orderedSubCategories == null)
						continue;
					
					var secondaryCategories = new List<CategoryFilter.SecondaryCategory>();
					foreach (ObjectIDCategoryDataBlock subCategory in parentCategory.orderedSubCategories.Get()) {
						if (!relevantObjects.Any(relevantObject => subCategory.ObjectIds.Contains(relevantObject.objectID)))
							continue;
						
						secondaryCategories.Add(new CategoryFilter.SecondaryCategory($"ItemCategory/{subCategory.name}") {
							IconFromSprite = subCategory.icon,
							Function = objectData => objectIdToCategory.TryGetValue(objectData.objectID, out var belongsToCategories) && belongsToCategories.Contains(subCategory.address),
						});
					}

					if (secondaryCategories.Count > 0) {
						primaryCategories.Add(new CategoryFilter.PrimaryCategory($"ItemCategory/{parentCategory.name}") {
							IconFromSprite = parentCategory.icon,
							SecondaryCategories = secondaryCategories
						});	
					}
				}

				if (primaryCategories.Count > 0) {
					registry.AddCategoryFilter(new CategoryFilter("ItemBrowser-CategoryFilters/CreativeCategory") {
						PrimaryCategories = primaryCategories,
						Scope = scope
					});
				}
			}
		}

		private static void AddFilters_AddedByNew(ItemBrowserRegistry registry) {
			const string addedByGroup = "ItemBrowser-Filters/AddedBy";
			const string unknownModSymbol = "?";
			
			var allModIds = API.ModLoader.LoadedMods.OrderBy(mod => ModUtility.GetDisplayName(mod.ModId)).Select(mod => mod.ModId).ToList();
			allModIds.Insert(0, ModUtility.CoreKeeperModId);
			allModIds.Add(ModUtility.UnknownModId);

			foreach (var scope in new[] { FilterAndSorterScope.Items, FilterAndSorterScope.Creatures, FilterAndSorterScope.Checklist }) {
				var secondaryCategories = new List<CategoryFilter.SecondaryCategory>();
				var associatedObjectsByMod = new Dictionary<long, HashSet<ObjectDataCD>>();

				foreach (var modId in allModIds) {
					var relevantObjects = GetIndexedObjectsBasedOnScope(ObjectUtility.GetAllObjects().ToHashSet(), scope);
					associatedObjectsByMod[modId] = ModUtility.GetAssociatedObjects(modId).Where(associatedObject => relevantObjects.Contains(associatedObject)).ToHashSet();
				}

				if (allModIds.Any(modId => modId != ModUtility.CoreKeeperModId && associatedObjectsByMod[modId].Count > 0)) {
					registry.AddFilter(addedByGroup, new Filter($"{addedByGroup}_FromMods") {
						Symbol = "#",
						Function = ModUtility.IsModded,
						Scope = scope
					});
				}
				
				foreach (var modId in allModIds) {
					var associatedObjects = associatedObjectsByMod[modId];
					if (associatedObjects.Count == 0)
						continue;
					
					var displayName = ModUtility.GetDisplayName(modId);
					var shortDisplayName = ModUtility.GetShortDisplayName(modId);
					var isUnknownMod = modId == ModUtility.UnknownModId;

					if (modId != ModUtility.CoreKeeperModId) {
						registry.AddFilter(addedByGroup, new Filter($"{addedByGroup}_" + (isUnknownMod ? "FromUnknownMod" : "FromMod")) {
							Symbol = shortDisplayName,
							NameFormatFields = new[] { displayName },
							LocalizeNameFormatFields = false,
							DescriptionFormatFields = new[] { displayName },
							LocalizeDescriptionFormatFields = false,
							Function = objectData => associatedObjects.Contains(objectData),
							Scope = scope,
							Group = addedByGroup
						});
					}
					
					secondaryCategories.Add(new CategoryFilter.SecondaryCategory($"{addedByGroup}_" + (isUnknownMod ? "FromUnknownMod" : "FromMod")) {
						Symbol = shortDisplayName,
						NameFormatFields = new[] { displayName },
						LocalizeNameFormatFields = false,
						Function = objectData => associatedObjects.Contains(objectData)
					});
				}

				if (secondaryCategories.Count >= 2) {
					registry.AddCategoryFilter(new CategoryFilter("ItemBrowser-CategoryFilters/Mod") {
						PrimaryCategories = new List<CategoryFilter.PrimaryCategory>() {
							new("") {
								SecondaryCategories = secondaryCategories
							}
						},
						Scope = scope
					});
				}
			}
		}

		private static void AddFilters_AddedBy(ItemBrowserRegistry registry) {
			// Added by
			const string addedByGroup = "ItemBrowser-Filters/AddedBy";
			const string unknownModSymbol = "?";

			var itemsByMod = new Dictionary<long, HashSet<ObjectDataCD>>();
			var creaturesByMod = new Dictionary<long, HashSet<ObjectDataCD>>();
			var checklistObjectsByMod = new Dictionary<long, HashSet<ObjectDataCD>>();
			
			// Setup Mod Name -> Associated items/creatures
			var modsToCheck = API.ModLoader.LoadedMods.OrderBy(mod => ModUtility.GetDisplayName(mod.ModId)).Select(mod => mod.ModId).ToList();
			modsToCheck.Add(ModUtility.UnknownModId);

			foreach (var mod in modsToCheck) {
				var associatedObjects = ModUtility.GetAssociatedObjects(mod);

				var associatedItems = associatedObjects.Where(ItemBrowserAPI.IsItemIndexed).ToHashSet();
				var associatedCreatures = associatedObjects.Where(ItemBrowserAPI.IsCreatureIndexed).ToHashSet();
				var associatedChecklistObjects = associatedObjects.Where(ItemBrowserAPI.IsChecklistIndexed).ToHashSet();

				if (associatedItems.Count > 0)
					itemsByMod.TryAdd(mod, associatedItems);
				
				if (associatedCreatures.Count > 0)
					creaturesByMod.TryAdd(mod, associatedCreatures);
				
				if (associatedChecklistObjects.Count > 0)
					checklistObjectsByMod.TryAdd(mod, associatedChecklistObjects);
			}
			
			// General modded content filters
			if (itemsByMod.Count > 0) {
				registry.AddFilter(addedByGroup, new Filter($"{addedByGroup}_FromMods") {
					Symbol = "#",
					Function = ModUtility.IsModded,
					Scope = FilterAndSorterScope.Items
				});	
			}
			if (creaturesByMod.Count > 0) {
				registry.AddFilter(addedByGroup, new Filter($"{addedByGroup}_FromMods") {
					Symbol = "#",
					Function = ModUtility.IsModded,
					Scope = FilterAndSorterScope.Creatures
				});
			}
			if (checklistObjectsByMod.Count > 0) {
				registry.AddFilter(addedByGroup, new Filter($"{addedByGroup}_FromMods") {
					Symbol = "#",
					Function = ModUtility.IsModded,
					Scope = FilterAndSorterScope.Checklist
				});
			}

			// Specific mod filters
			foreach (var (mod, associatedItems) in itemsByMod) {
				var displayName = ModUtility.GetDisplayName(mod);
				var isUnknownMod = mod == ModUtility.UnknownModId;

				registry.AddFilter(addedByGroup, new Filter($"{addedByGroup}_" + (isUnknownMod ? "FromUnknownMod" : "FromMod")) {
					Symbol = isUnknownMod ? unknownModSymbol : displayName[..Math.Min(displayName.Length, 2)],
					NameFormatFields = new[] { displayName },
					LocalizeNameFormatFields = false,
					DescriptionFormatFields = new[] { displayName },
					LocalizeDescriptionFormatFields = false,
					Function = objectData => associatedItems.Contains(objectData),
					Scope = FilterAndSorterScope.Items,
					Group = addedByGroup
				});
			}
			foreach (var (mod, associatedCreatures) in creaturesByMod) {
				var displayName = ModUtility.GetDisplayName(mod);
				var isUnknownMod = mod == ModUtility.UnknownModId;

				registry.AddFilter(addedByGroup, new Filter($"{addedByGroup}_" + (isUnknownMod ? "FromUnknownMod" : "FromMod")) {
					Symbol = isUnknownMod ? unknownModSymbol : displayName[..Math.Min(displayName.Length, 2)],
					NameFormatFields = new[] { displayName },
					LocalizeNameFormatFields = false,
					DescriptionFormatFields = new[] { displayName },
					LocalizeDescriptionFormatFields = false,
					Function = objectData => associatedCreatures.Contains(objectData),
					Scope = FilterAndSorterScope.Creatures,
					Group = addedByGroup
				});
			}
			foreach (var (mod, associatedChecklistObjects) in checklistObjectsByMod) {
				var displayName = ModUtility.GetDisplayName(mod);
				var isUnknownMod = mod == ModUtility.UnknownModId;

				registry.AddFilter(addedByGroup, new Filter($"{addedByGroup}_" + (isUnknownMod ? "FromUnknownMod" : "FromMod")) {
					Symbol = isUnknownMod ? unknownModSymbol : displayName[..Math.Min(displayName.Length, 2)],
					NameFormatFields = new[] { displayName },
					LocalizeNameFormatFields = false,
					DescriptionFormatFields = new[] { displayName },
					LocalizeDescriptionFormatFields = false,
					Function = objectData => associatedChecklistObjects.Contains(objectData),
					Scope = FilterAndSorterScope.Checklist,
					Group = addedByGroup
				});
			}

			if (itemsByMod.Count > 0) {
				registry.AddCategoryFilter(new CategoryFilter("ItemBrowser-CategoryFilters/Mod") {
					PrimaryCategories = new List<CategoryFilter.PrimaryCategory> {
						new CategoryFilter.PrimaryCategory("") {
							SecondaryCategories = itemsByMod.Select(entry => {
								var displayName = ModUtility.GetDisplayName(entry.Key);
								var isUnknownMod = entry.Key == ModUtility.UnknownModId;
								
								return new CategoryFilter.SecondaryCategory($"{addedByGroup}_" + (isUnknownMod ? "FromUnknownMod" : "FromMod")) {
									Symbol = isUnknownMod ? unknownModSymbol : displayName[..Math.Min(displayName.Length, 2)],
									NameFormatFields = new[] { displayName },
									LocalizeNameFormatFields = false,
									Function = objectData => entry.Value.Contains(objectData)
								};
							})
							.ToList()
						}
					},
					Scope = FilterAndSorterScope.Items
				});
			}
		}

		private static void AddFilters_Damage(ItemBrowserRegistry registry) {
			// Item damage
			const string damageGroup = "ItemBrowser-Filters/Damage";
			registry.AddFilter(damageGroup, new Filter($"{damageGroup}_AnyDamage") {
				Symbol = "#",
				Function = objectData => ObjectUtility.GetDamage(objectData.objectID, objectData.variation) > 0,
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist,
				Group = damageGroup
			});
			registry.AddFilter(damageGroup, new Filter($"{damageGroup}_PhysicalMeleeDamage") {
				IconFromObject = ObjectID.RustyDagger,
				Function = objectData => ObjectUtility.GetDamage(objectData, ObjectUtility.DamageCategory.PhysicalMelee) > 0,
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist,
				Group = damageGroup
			});
			registry.AddFilter(damageGroup, new Filter($"{damageGroup}_PhysicalRangeDamage") {
				IconFromObject = ObjectID.Slingshot,
				Function = objectData => ObjectUtility.GetDamage(objectData, ObjectUtility.DamageCategory.PhysicalRange) > 0,
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist,
				Group = damageGroup
			});
			registry.AddFilter(damageGroup, new Filter($"{damageGroup}_MagicDamage") {
				IconFromObject = ObjectID.BasicStaff,
				Function = objectData => ObjectUtility.GetDamage(objectData, ObjectUtility.DamageCategory.Magic) > 0,
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist,
				Group = damageGroup
			});
			registry.AddFilter(damageGroup, new Filter($"{damageGroup}_SummonDamage") {
				IconFromObject = ObjectID.TomeOfRange,
				Function = objectData => ObjectUtility.GetDamage(objectData, ObjectUtility.DamageCategory.Summon) > 0,
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist,
				Group = damageGroup
			});
			registry.AddFilter(damageGroup, new Filter($"{damageGroup}_ExplosiveDamage") {
				IconFromObject = ObjectID.Bomb,
				Function = objectData => ObjectUtility.GetDamage(objectData, ObjectUtility.DamageCategory.Explosive) > 0,
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist,
				Group = damageGroup
			});
		}
		
		private static void AddFilters_Equipment(ItemBrowserRegistry registry) {
			// Item equipment
			const string equipmentGroup = "ItemBrowser-Filters/Equipment";
			registry.AddFilter(equipmentGroup, new Filter($"{equipmentGroup}_Weapon") {
				IconFromObject = ObjectID.TinDagger,
				Function = objectData => {
					var objectType = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation).objectType;
					if (PugDatabase.HasComponent<HasWeaponDamageCD>(objectData) && !ObjectUtility.ToolObjectTypes.Contains(objectType) && objectType != ObjectType.PlaceablePrefab && objectType != ObjectType.TrainingDummy && !(PugDatabase.TryGetComponent<BeamWeaponCD>(objectData, out var beamWeaponCD) && beamWeaponCD.isStickyBeam))
						return true;

					return PugDatabase.TryGetComponent<SecondaryUseCD>(objectData, out var secondaryUse) && secondaryUse.summonsMinion;
				},
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist,
				Group = equipmentGroup
			});
			registry.AddFilter(equipmentGroup, new Filter($"{equipmentGroup}_Tool") {
				IconFromObject = ObjectID.Bucket,
				Function = objectData => {
					var objectType = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation).objectType;
					return (ObjectUtility.ToolObjectTypes.Contains(objectType) && objectType != ObjectType.PlaceablePrefab && objectType != ObjectType.TrainingDummy) || (PugDatabase.TryGetComponent<BeamWeaponCD>(objectData, out var beamWeaponCD) && beamWeaponCD.isStickyBeam);
				},
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist,
				Group = equipmentGroup
			});
			registry.AddFilter(equipmentGroup, new Filter($"{equipmentGroup}_Armor") {
				IconFromObject = ObjectID.IronShield,
				Function = objectData => {
					var objectType = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation).objectType;
					return ObjectUtility.ArmorObjectTypes.Contains(objectType);
				},
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist,
				Group = equipmentGroup
			});
			registry.AddFilter(equipmentGroup, new Filter($"{equipmentGroup}_Helm") {
				IconFromObject = ObjectID.IronHelm,
				Function = objectData => {
					var objectType = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation).objectType;
					return objectType == ObjectType.Helm;
				},
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist,
				Group = equipmentGroup
			});
			registry.AddFilter(equipmentGroup, new Filter($"{equipmentGroup}_BreastArmor") {
				IconFromObject = ObjectID.IronBreastArmor,
				Function = objectData => {
					var objectType = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation).objectType;
					return objectType == ObjectType.BreastArmor;
				},
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist,
				Group = equipmentGroup
			});
			registry.AddFilter(equipmentGroup, new Filter($"{equipmentGroup}_PantsArmor") {
				IconFromObject = ObjectID.IronPantsArmor,
				Function = objectData => {
					var objectType = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation).objectType;
					return objectType == ObjectType.PantsArmor;
				},
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist,
				Group = equipmentGroup
			});
			registry.AddFilter(equipmentGroup, new Filter($"{equipmentGroup}_Accessory") {
				IconFromObject = ObjectID.HeartBerryNecklace,
				Function = objectData => {
					var objectType = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation).objectType;
					return ObjectUtility.AccessoryObjectTypes.Contains(objectType);
				},
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist,
				Group = equipmentGroup
			});
			registry.AddFilter(equipmentGroup, new Filter($"{equipmentGroup}_Ring") {
				IconFromObject = ObjectID.CavelingMothersRing,
				Function = objectData => {
					var objectType = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation).objectType;
					return objectType == ObjectType.Ring;
				},
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist,
				Group = equipmentGroup
			});
			registry.AddFilter(equipmentGroup, new Filter($"{equipmentGroup}_Necklace") {
				IconFromObject = ObjectID.GoldCrystalNecklace,
				Function = objectData => {
					var objectType = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation).objectType;
					return objectType == ObjectType.Necklace;
				},
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist,
				Group = equipmentGroup
			});
			registry.AddFilter(equipmentGroup, new Filter($"{equipmentGroup}_OffHand") {
				IconFromObject = ObjectID.OracleDeck,
				Function = objectData => {
					var objectType = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation).objectType;
					return objectType == ObjectType.Offhand;
				},
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist,
				Group = equipmentGroup
			});
			registry.AddFilter(equipmentGroup, new Filter($"{equipmentGroup}_Bag") {
				IconFromObject = ObjectID.ExplorerBackpack,
				Function = objectData => {
					var objectType = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation).objectType;
					return objectType == ObjectType.Bag;
				},
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist,
				Group = equipmentGroup
			});
			registry.AddFilter(equipmentGroup, new Filter($"{equipmentGroup}_Pouch") {
				IconFromObject = ObjectID.ValuablePouch,
				Function = objectData => {
					var objectType = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation).objectType;
					return objectType == ObjectType.Pouch;
				},
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist,
				Group = equipmentGroup
			});
			registry.AddFilter(equipmentGroup, new Filter($"{equipmentGroup}_Lantern") {
				IconFromObject = ObjectID.Lantern,
				Function = objectData => {
					var objectType = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation).objectType;
					return objectType == ObjectType.Lantern;
				},
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist,
				Group = equipmentGroup
			});
			registry.AddFilter(equipmentGroup, new Filter($"{equipmentGroup}_Pet") {
				IconFromObject = ObjectID.PetCat,
				Function = PugDatabase.HasComponent<PetCD>,
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist,
				Group = equipmentGroup
			});
		}
		
		private static void AddFilters_Type(ItemBrowserRegistry registry) {
			// Creature type
			const string typeGroup = "ItemBrowser-Filters/Type";
			registry.AddFilter(typeGroup, new Filter($"{typeGroup}_Hostile") {
				IconFromObject = ObjectID.AggressiveSlimeBlob,
				Function = objectData => !ObjectCategoryTagsCD.HasTag(PugDatabase.GetComponent<ObjectCategoryTagsCD>(objectData).tagsBitMask, ObjectCategoryTag.NonHostileCreature)
				                         && !PugDatabase.HasComponent<CattleCD>(objectData)
				                         && !PugDatabase.HasComponent<MountCD>(objectData)
				                         && !PugDatabase.HasComponent<CritterCD>(objectData)
				                         && !PugDatabase.HasComponent<MerchantCD>(objectData),
				Scope = FilterAndSorterScope.Creatures,
				Group = typeGroup
			});
			registry.AddFilter(typeGroup, new Filter($"{typeGroup}_Boss") {
				IconFromObject = ObjectID.SlimeBossCrystal,
				Function = objectData => PugDatabase.HasComponent<BossCD>(objectData) || ObjectUtility.GetCategories(objectData).Contains("Boss/BossCreature"),
				Scope = FilterAndSorterScope.Creatures,
				Group = typeGroup
			});
			registry.AddFilter(typeGroup, new Filter($"{typeGroup}_Merchant") {
				IconFromObject = ObjectID.SlimeMerchant,
				Function = PugDatabase.HasComponent<MerchantCD>,
				Scope = FilterAndSorterScope.Creatures,
				Group = typeGroup
			});
			registry.AddFilter(typeGroup, new Filter($"{typeGroup}_Cattle") {
				IconFromObject = ObjectID.Cow,
				Function = objectData => PugDatabase.HasComponent<CattleCD>(objectData) || PugDatabase.HasComponent<MountCD>(objectData),
				Scope = FilterAndSorterScope.Creatures | FilterAndSorterScope.Checklist,
				Group = typeGroup
			});
			registry.AddFilter(typeGroup, new Filter($"{typeGroup}_Critter") {
				IconFromObject = ObjectID.ButterflySunset,
				Function = PugDatabase.HasComponent<CritterCD>,
				Scope = FilterAndSorterScope.Creatures,
				Group = typeGroup
			});
			
			var ingredientTypes = new(IngredientType Type, ObjectID Icon)[] {
				(IngredientType.Plant, ObjectID.HeartBerry),
				(IngredientType.Fish, ObjectID.OrangeCaveGuppy),
				(IngredientType.Meat, ObjectID.Egg)
			};

			foreach (var ingredientType in ingredientTypes) {
				registry.AddFilter(typeGroup, new Filter($"{typeGroup}_{ingredientType.Type}") {
					IconFromObject = ingredientType.Icon,
					Function = objectData => {
						if (PugDatabase.HasComponent<CookedFoodCD>(objectData)) {
							var primaryIngredient = new ObjectDataCD {
								objectID = CookedFoodCD.GetPrimaryIngredientFromVariation(objectData.variation)
							};
							var secondaryIngredient = new ObjectDataCD {
								objectID = CookedFoodCD.GetSecondaryIngredientFromVariation(objectData.variation)
							};

							if (PugDatabase.TryGetComponent<CookingIngredientCD>(primaryIngredient, out var primaryCookingIngredientCD) && primaryCookingIngredientCD.ingredientType == ingredientType.Type)
								return true;
							
							if (PugDatabase.TryGetComponent<CookingIngredientCD>(secondaryIngredient, out var secondaryCookingIngredientCD) && secondaryCookingIngredientCD.ingredientType == ingredientType.Type)
								return true;

							return false;
						}
						
						return PugDatabase.TryGetComponent<CookingIngredientCD>(objectData, out var cookingIngredientCD) && cookingIngredientCD.ingredientType == ingredientType.Type;
					},
					Scope = FilterAndSorterScope.Cooking,
					Group = typeGroup
				});
			}
		}
		
		private static void AddFilters_Utility(ItemBrowserRegistry registry) {
			// Utility
			const string utilityGroup = "ItemBrowser-Filters/Utility";
			registry.AddFilter(utilityGroup, new Filter($"{utilityGroup}_Placeable") {
				IconFromObject = ObjectID.WoodTable,
				Function = objectData => {
					var objectType = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation).objectType;
					return (objectType == ObjectType.PlaceablePrefab || objectType == ObjectType.TrainingDummy)
					       && PugDatabase.TryGetComponent<ObjectPropertiesCD>(objectData, out var properties)
					       && properties.Has(PropertyID.PlaceableObject.placeableObject);
				},
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist
			});
			registry.AddFilter(utilityGroup, new Filter($"{utilityGroup}_Consumable") {
				IconFromObject = ObjectID.HeartberrySoda,
				Function = objectData => PugDatabase.HasComponent<GivesConditionsWhenConsumedBuffer>(objectData)
				                         || (PugDatabase.TryGetComponent<CastItemCD>(objectData, out var castItem) && castItem.useType != CastItemUseType.LeashCattle),
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist
			});
			registry.AddFilter(utilityGroup, new Filter($"{utilityGroup}_CookingIngredient") {
				IconFromObject = ObjectID.HeartBerry,
				Function = objectData => ObjectCategoryTagsCD.HasTag(PugDatabase.GetComponent<ObjectCategoryTagsCD>(objectData).tagsBitMask, ObjectCategoryTag.CookingIngredient),
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist
			});
			registry.AddFilter(utilityGroup, new Filter($"{utilityGroup}_Paintable") {
				IconFromObject = ObjectID.PaintBrushTeal,
				Function = PugDatabase.HasComponent<PaintableObjectCD>,
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist
			});
			registry.AddFilter(utilityGroup, new Filter($"{utilityGroup}_Craftable") {
				IconFromObject = ObjectID.CopperWorkbench,
				Function = objectData => {
					if (!ItemBrowserAPI.ObjectEntryRegistry.GetEntries<Crafting>(ObjectEntryType.Source, objectData).Any())
						return false;

					return MaterialInfoUtility.HasMaterialsInInventoryAndNearbyChestsToCraft(Manager.main.player, objectData);
				},
				FunctionIsDynamic = true,
				CausesItemCraftingRequirementsToDisplay = true,
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist
			});
			registry.AddFilter(utilityGroup, new Filter($"{utilityGroup}_Craftable") {
				IconFromObject = ObjectID.CookingPot,
				Function = objectData => {
					return MaterialInfoUtility.HasMaterialsInInventoryAndNearbyChestsToCraft(Manager.main.player, objectData);
				},
				FunctionIsDynamic = true,
				Scope = FilterAndSorterScope.Cooking
			});
			registry.AddFilter(utilityGroup, new Filter($"{utilityGroup}_InInventory") {
				IconFromObject = ObjectID.InventoryChest,
				Function = objectData => {
					MaterialInfoUtility.GetTotalAmountInInventoryAndNearbyChests(Manager.main.player, objectData, out var amountInInventory, out var amountInChests);
					return amountInInventory > 0 || amountInChests > 0;
				},
				FunctionIsDynamic = true,
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist | FilterAndSorterScope.Cooking
			});
			registry.AddFilter(utilityGroup, new Filter($"{utilityGroup}_Discovered") {
				IconFromObject = ObjectID.CartographyTable,
				Function = DiscoveredTracker.HasBeenDiscovered,
				FunctionIsDynamic = true,
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist | FilterAndSorterScope.Cooking
			});
			registry.AddFilter(utilityGroup, new Filter($"{utilityGroup}_Favorited") {
				IconFromObject = ObjectID.KingSlimeCrown,
				Function = objectData => OptionsManager.Instance.HasTag(objectData, ObjectTagType.Favorited),
				FunctionIsDynamic = true,
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist | FilterAndSorterScope.Cooking
			});
			/*registry.AddFilter(utilityGroup, new Filter($"{utilityGroup}_Collected") {
				Icon = ObjectID.CritterCatcher,
				Function = objectData => OptionsManager.Instance.HasTag(objectData, ObjectTagType.Collected),
				FunctionIsDynamic = true,
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist
			});*/
			registry.AddFilter(utilityGroup, new Filter($"{utilityGroup}_ExcludedFromChecklist") {
				IconFromObject = ObjectID.WallExplosiveBlock,
				Function = objectData => OptionsManager.Instance.HasTag(objectData, ObjectTagType.ExcludeFromChecklist),
				FunctionIsDynamic = true,
				Scope = FilterAndSorterScope.Checklist
			});
			registry.AddFilter(utilityGroup, new Filter($"{utilityGroup}_NonObtainable") {
				IconFromObject = ObjectID.WallObsidianBlock,
				Function = ObjectUtility.IsNonObtainable,
				Scope = FilterAndSorterScope.Items
			});
			registry.AddFilter(utilityGroup, new Filter($"{utilityGroup}_Technical") {
				IconFromObject = ObjectID.MechanicalPart,
				Function = ItemBrowserAPI.IsTechnicalObject,
				DefaultState = () => FilterState.Exclude,
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Creatures
			});
			registry.AddFilter(utilityGroup, new Filter($"{utilityGroup}_NoSources") {
				IconFromObject = ObjectID.JingleJamCookie,
				Function = objectData => !ItemBrowserAPI.ObjectEntryRegistry.GetAllEntries(ObjectEntryType.Source, objectData).Any(),
				Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Creatures
			});
			registry.AddFilter(utilityGroup, new Filter($"{utilityGroup}_NoSources") {
				IconFromObject = ObjectID.JingleJamCookie,
				Function = objectData => {
					if (PugDatabase.HasComponent<CookedFoodCD>(objectData)) {
						var primaryIngredient = new ObjectDataCD {
							objectID = CookedFoodCD.GetPrimaryIngredientFromVariation(objectData.variation)
						};
						var secondaryIngredient = new ObjectDataCD {
							objectID = CookedFoodCD.GetSecondaryIngredientFromVariation(objectData.variation)
						};

						return !ItemBrowserAPI.ObjectEntryRegistry.GetAllEntries(ObjectEntryType.Source, primaryIngredient).Any() || !ItemBrowserAPI.ObjectEntryRegistry.GetAllEntries(ObjectEntryType.Source, secondaryIngredient).Any();
					}

					return !ItemBrowserAPI.ObjectEntryRegistry.GetAllEntries(ObjectEntryType.Source, objectData).Any();
				},
				Scope = FilterAndSorterScope.Cooking
			});
		}
		
		private static readonly HashSet<FactionID> UnusedCreatureFactions = new() {
			FactionID.AttacksAllButNotPlayer,
			FactionID.PlayerMinion,
			FactionID.Explosion,
			FactionID.__MAX_VALUE
		};
		
		private static void AddFilters_Faction(ItemBrowserRegistry registry) {
			// Creature faction
			const string factionGroup = "ItemBrowser-Filters/Faction";
			foreach (var faction in Enum.GetValues(typeof(FactionID)).Cast<FactionID>()) {
				if (UnusedCreatureFactions.Contains(faction))
					continue;
				
				registry.AddFilter(factionGroup, new Filter($"ItemBrowser-FactionNames/{faction}", $"{factionGroup}_FactionDesc") {
					Symbol = faction.ToString()[..2],
					DescriptionFormatFields = new[] {
						$"ItemBrowser-FactionNames/{faction}"
					},
					Function = objectData => PugDatabase.TryGetComponent<FactionCD>(objectData, out var factionCD) && factionCD.faction == faction,
					Scope = FilterAndSorterScope.Creatures,
					Group = factionGroup
				});
			}
		}
		
		private static void AddFilters_Rarity(ItemBrowserRegistry registry) {
			// Item rarity
			const string rarityGroup = "ItemBrowser-Filters/Rarity";
			foreach (var rarity in Enum.GetValues(typeof(Rarity)).Cast<Rarity>()) {
				registry.AddFilter(rarityGroup, new Filter($"{rarityGroup}_{rarity}") {
					Symbol = rarity.ToString()[..2],
					Function = objectData => PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation).rarity == rarity,
					Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist,
					Group = rarityGroup
				});
			}
			
			registry.AddFilter(rarityGroup, new Filter($"{rarityGroup}_FoodUncommonOrRare") {
				IconFromObject = ObjectID.CookedCake,
				Function = objectData => {
					if (!PugDatabase.HasComponent<CookedFoodCD>(objectData))
						return false;
					
					var rarity = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation).rarity;
					return rarity == Rarity.Uncommon || rarity == Rarity.Rare;
				},
				Scope = FilterAndSorterScope.Cooking,
				Group = rarityGroup
			});
			registry.AddFilter(rarityGroup, new Filter($"{rarityGroup}_FoodEpic") {
				IconFromObject = ObjectID.CookedCakeRare,
				Function = objectData => {
					if (!PugDatabase.HasComponent<CookedFoodCD>(objectData))
						return false;
					
					var rarity = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation).rarity;
					return rarity == Rarity.Epic;
				},
				Scope = FilterAndSorterScope.Cooking,
				Group = rarityGroup
			});
		}
		
		private static void AddFilters_Level(ItemBrowserRegistry registry) {
			// Item level
			const string levelGroup = "ItemBrowser-Filters/Level";
			for (var i = 1; i <= LevelScaling.GetMaxLevel(); i++) {
				var level = i;
				registry.AddFilter(levelGroup, new Filter($"{levelGroup}_Level") {
					Symbol = level.ToString(),
					NameFormatFields = new[] { level.ToString() },
					LocalizeNameFormatFields = false,
					DescriptionFormatFields = new[] { level.ToString() },
					LocalizeDescriptionFormatFields = false,
					Function = objectData => ObjectUtility.GetBaseLevel(objectData) == level,
					Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist,
					Group = levelGroup
				});
			}
		}
		
		private static void AddFilters_PlacementSize(ItemBrowserRegistry registry) {
			// Placement size
			const string placementSizeGroup = "ItemBrowser-Filters/PlacementSize";
			const int maxNormalPlacementSize = 4;

			var largeObjects = new HashSet<ObjectDataCD>();
			
			foreach (var (placementSize, associatedObjects) in ObjectUtility.GetAllUniquePlacementOrientations()) {
				if (placementSize.x > maxNormalPlacementSize || placementSize.y > maxNormalPlacementSize) {
					foreach (var associatedObject in associatedObjects)
						largeObjects.Add(associatedObject);
						
					continue;
				}
				
				registry.AddFilter(placementSizeGroup, new Filter($"{placementSizeGroup}_PlacementSize") {
					Symbol = $"{placementSize.x}x{placementSize.y}",
					NameFormatFields = new[] { $"{placementSize.x}x{placementSize.y}" },
					LocalizeNameFormatFields = false,
					DescriptionFormatFields = new[] { $"{placementSize.x}x{placementSize.y}" },
					LocalizeDescriptionFormatFields = false,
					Function = objectData => associatedObjects.Contains(objectData),
					VariationIsImportant = true,
					Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist,
					Group = placementSizeGroup
				});
			}

			if (largeObjects.Count > 0) {
				registry.AddFilter(placementSizeGroup, new Filter($"{placementSizeGroup}_PlacementSize_Large") {
					Symbol = "XL",
					DescriptionFormatFields = new[] { $"{maxNormalPlacementSize}x{maxNormalPlacementSize}" },
					LocalizeDescriptionFormatFields = false,
					Function = objectData => largeObjects.Contains(objectData),
					VariationIsImportant = true,
					Scope = FilterAndSorterScope.Items | FilterAndSorterScope.Checklist,
					Group = placementSizeGroup
				});
			}
		}

		private static void AddFilters_VersionAdded(ItemBrowserRegistry registry) {
			// Version added
			const string versionGroup = "ItemBrowser-Filters/VersionAdded";
			foreach (var version in ObjectsAddedByVersion.AllVersions) {
				if (!TryGetScopeForObjectList(version.Objects, out var scope))
					continue;

				registry.AddFilter(versionGroup, new Filter($"{versionGroup}_Version") {
					IconFromObject = version.Icon,
					NameFormatFields = new[] { version.Name },
					LocalizeNameFormatFields = false,
					DescriptionFormatFields = new[] { version.Name },
					LocalizeDescriptionFormatFields = false,
					Function = objectData => version.Objects.Contains(objectData.objectID),
					Scope = scope,
					Group = versionGroup
				});
			}
		}
		
		private static void AddFilters_SourcesAndUsages(ItemBrowserRegistry registry) {
			var entryRegistry = ItemBrowserAPI.ObjectEntryRegistry;
			
			// Sources
			const string sourceGroup = "ItemBrowser-Filters/Source";

			foreach (var (category, objects) in entryRegistry.GetAllUniqueCategoriesAndAssociatedObjects(ObjectEntryType.Source).OrderByDescending(entry => entry.Category.Priority)) {
				if (!TryGetScopeForObjectList(objects, out var scope))
					continue;
				
				registry.AddFilter(sourceGroup, new Filter($"{sourceGroup}_Source") {
					IconFromObject = category.Icon,
					NameFormatFields = new[] { API.Localization.GetLocalizedTerm(category.Title) ?? category.Title },
					LocalizeNameFormatFields = true,
					DescriptionFormatFields = new[] { category.Title },
					LocalizeDescriptionFormatFields = true,
					Function = objectData => objects.Contains(objectData),
					Scope = scope,
					Group = sourceGroup
				});
			}
			
			// Usages
			const string usageGroup = "ItemBrowser-Filters/Usage";

			foreach (var (category, objects) in entryRegistry.GetAllUniqueCategoriesAndAssociatedObjects(ObjectEntryType.Usage).OrderByDescending(entry => entry.Category.Priority)) {
				if (!TryGetScopeForObjectList(objects, out var scope))
					continue;
				
				registry.AddFilter(usageGroup, new Filter($"{usageGroup}_Usage") {
					IconFromObject = category.Icon,
					NameFormatFields = new[] { API.Localization.GetLocalizedTerm(category.Title) ?? category.Title },
					LocalizeNameFormatFields = true,
					DescriptionFormatFields = new[] { category.Title },
					LocalizeDescriptionFormatFields = true,
					Function = objectData => objects.Contains(objectData),
					Scope = scope,
					Group = usageGroup
				});
			}
		}
		
		private static bool TryGetScopeForObjectList(HashSet<ObjectDataCD> objects, out FilterAndSorterScope scope) {
			scope = FilterAndSorterScope.None;
			if (objects.Any(IsItemIndexed))
				scope |= FilterAndSorterScope.Items;
			if (objects.Any(IsCreatureIndexed))
				scope |= FilterAndSorterScope.Creatures;
			if (objects.Any(IsChecklistObject))
				scope |= FilterAndSorterScope.Checklist;
			
			return scope != FilterAndSorterScope.None;
		}
		
		private static bool TryGetScopeForObjectList(HashSet<ObjectID> objects, out FilterAndSorterScope scope) {
			scope = FilterAndSorterScope.None;
			if (objects.Any(id => IsItemIndexed(new ObjectDataCD { objectID = id })))
				scope |= FilterAndSorterScope.Items;
			if (objects.Any(id => IsCreatureIndexed(new ObjectDataCD { objectID = id })))
				scope |= FilterAndSorterScope.Creatures;
			if (objects.Any(id => IsChecklistObject(new ObjectDataCD { objectID = id })))
				scope |= FilterAndSorterScope.Checklist;
			
			return scope != FilterAndSorterScope.None;
		}

		private static List<ObjectDataCD> GetIndexedObjectsBasedOnScope(HashSet<ObjectDataCD> allObjects, FilterAndSorterScope scope) {
			var results = new List<ObjectDataCD>();

			if (scope.HasFlag(FilterAndSorterScope.Items))
				results.AddRange(allObjects.Where(IsItemIndexed));
			if (scope.HasFlag(FilterAndSorterScope.Creatures))
				results.AddRange(allObjects.Where(IsCreatureIndexed));
			if (scope.HasFlag(FilterAndSorterScope.Checklist))
				results.AddRange(allObjects.Where(IsChecklistObject));
			
			return results;
		}

		private static bool IsItemIndexed(ObjectDataCD objectData) {
			var objectInfo = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation);
			if (objectInfo == null)
				return false;

			if (PugDatabase.HasComponent<CookedFoodCD>(objectData))
				return false;
			
			if (objectInfo.objectType is ObjectType.Creature or ObjectType.Critter && !PugDatabase.HasComponent<PetCD>(objectData))
				return false;

			if (!ObjectUtility.IsPrimaryVariation(objectData) && !ObjectCategoryTagsCD.HasTag(PugDatabase.GetComponent<ObjectCategoryTagsCD>(objectData).tagsBitMask, ObjectCategoryTag.Destructible))
				return false;
			
			return !objectInfo.isCustomScenePrefab;
		}
		
		private static bool IsCreatureIndexed(ObjectDataCD objectData) {
			var objectInfo = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation);
			if (objectInfo == null)
				return false;

			if (PugDatabase.HasComponent<CookedFoodCD>(objectData))
				return false;

			if ((objectInfo.objectType != ObjectType.Creature && objectInfo.objectType != ObjectType.Critter) || PugDatabase.HasComponent<PetCD>(objectData))
				return false;

			if (!ObjectUtility.IsPrimaryVariation(objectData))
				return false;

			return !objectInfo.isCustomScenePrefab;
		}

		private static bool IsChecklistObject(ObjectDataCD objectData) {
			if (PugDatabase.HasComponent<CattleCD>(objectData))
				return true;
			
			if (!IsItemIndexed(objectData))
				return false;

			if (ObjectUtility.IsNonObtainable(objectData) || ObjectUtility.GetLocalizedDisplayName(objectData) == null || PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation)?.icon == null)
				return false;

			if (!ItemBrowserAPI.ObjectEntryRegistry.GetAllEntries(ObjectEntryType.Source, objectData).Any())
				return false;

			return true;
		}
		
		private static bool IsTechnicalObject(ObjectDataCD objectData) {
			return ObjectUtility.GetLocalizedDisplayName(objectData) == null && ObjectUtility.GetUnlocalizedDisplayNameNote(objectData) == null;
		}
		
		private static bool IsDeprecatedObject(ObjectDataCD objectData) {
			// HydraWorkbench is listed as deprecated even though it's still craftable
			return ObjectUtility.GetCategories(objectData).Contains("NonObtainable/Deprecated") && objectData.objectID != ObjectID.HydraWorkbench;
		}
	}
}