using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using I2.Loc;
using ItemBrowser.Common.Api;
using ItemBrowser.Common.Api.Entries;
using ItemBrowser.Common.Api.Overrides;
using ItemBrowser.Utilities.Extensions;
using PlayerEquipment;
using Pug.Properties;
using PugMod;
using PugTilemap;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace ItemBrowser.Utilities {
	public static class ObjectUtility {
		public static readonly IEnumerable<ObjectType> ArmorObjectTypes = new List<ObjectType> {
			ObjectType.Helm,
			ObjectType.BreastArmor,
			ObjectType.PantsArmor
		};
		public static readonly IEnumerable<ObjectType> AccessoryObjectTypes = new List<ObjectType> {
			ObjectType.Ring,
			ObjectType.Necklace,
			ObjectType.Offhand,
			ObjectType.Lantern
		};
		public static readonly IEnumerable<ObjectType> ToolObjectTypes = new List<ObjectType> {
			ObjectType.MiningPick,
			ObjectType.Sledge,
			ObjectType.DrillTool,
			ObjectType.Shovel,
			ObjectType.FishingRod,
			ObjectType.Hoe,
			ObjectType.PaintTool,
			ObjectType.Bucket,
			ObjectType.RoofingTool,
			ObjectType.Seeder,
			ObjectType.AreaSnapshotTool
		};
		public static readonly IEnumerable<ObjectType> MiningToolObjectTypes = new List<ObjectType> {
			ObjectType.MiningPick,
			ObjectType.Sledge,
			ObjectType.DrillTool
		};
		public static readonly IEnumerable<ObjectType> CreatureObjectTypes = new List<ObjectType> {
			ObjectType.Creature,
			ObjectType.Critter,
			ObjectType.Pet,
			ObjectType.PlayerType
		};
		public static readonly IEnumerable<ObjectType> PlaceableObjectTypes = new List<ObjectType> {
			ObjectType.PlaceablePrefab,
			ObjectType.TrainingDummy,
			ObjectType.NonObtainable
		};
		
		private static readonly Dictionary<ObjectID, string> InternalNames = new();
		private static readonly Dictionary<ObjectDataCD, string> DisplayNames = new();
		private static readonly Dictionary<ObjectDataCD, string> DisplayNameNotes = new();
		private static readonly Dictionary<ObjectDataCD, string> Descriptions = new();
		private static readonly Dictionary<ObjectID, HashSet<string>> Categories = new();
		private static readonly Dictionary<ObjectDataCD, int> PrimaryVariations = new();
		private static readonly Dictionary<ObjectDataCD, HashSet<ConditionID>> AssociatedConditions = new();
		private static readonly Dictionary<ObjectDataCD, HashSet<string>> AssociatedConditionCategories = new();
		private static readonly Dictionary<ObjectDataCD, float> ArmorValues = new();
		private static readonly Dictionary<ObjectDataCD, Sprite> IconOverrides = new();
		internal static readonly Dictionary<ObjectCategoryTag, HashSet<ObjectDataCD>> TagLookup = new();
		private static readonly Dictionary<ObjectID, int> InteractSounds = new();
		private static readonly Dictionary<ObjectDataCD, List<int2>> PlacementOrientations = new();
		
		internal static void Bake() {
			BakeDisplayNamesAndNotes();
			BakeCategories();
			BakePrimaryVariations();
			BakeConditions();
			BakeTagLookup();
			BakeInteractSounds();
			BakePlacementOrientations();
		}

		private static void BakeDisplayNamesAndNotes() {
			InternalNames.Clear();
			DisplayNames.Clear();
			DisplayNameNotes.Clear();
			Descriptions.Clear();
			IconOverrides.Clear();

			var nameOverrides = new Dictionary<ObjectDataCD, string>();
			var nameNotes = new Dictionary<ObjectDataCD, string>();

			foreach (var objectOverride in ScriptableData.GetDataBlocks<ItemBrowserObjectOverrideDataBlock>()) {
				var appliesToObjectData = objectOverride.AppliesToObjectData;
				
				if (objectOverride.overrideName && !string.IsNullOrWhiteSpace(objectOverride.name))
					nameOverrides.TryAdd(appliesToObjectData, objectOverride.name);
				
				if (objectOverride.overrideIcon)
					IconOverrides.TryAdd(appliesToObjectData, objectOverride.icon);
				
				if (objectOverride.showNameNote)
					nameNotes.TryAdd(appliesToObjectData, objectOverride.nameNote);
			}
			
			foreach (var objectData in GetAllObjectsAndCookedFood()) {
				InternalNames.TryAdd(objectData.objectID, API.Authoring.ObjectProperties.TryGetPropertyString(objectData.objectID, "name", out var internalName) ? internalName : objectData.objectID.ToString());
				
				// Setup display names
				string localizedName;
				string unlocalizedName;
				if (nameOverrides.TryGetValue(objectData, out var term)) {
					localizedName = API.Localization.GetLocalizedTerm(term);
					unlocalizedName = term;
				} else {
					var localizedNameFormatFields = PlayerController.GetObjectName(new ContainedObjectsBuffer {
						objectData = objectData
					}, true);
					var unlocalizedNameFormatFields = PlayerController.GetObjectName(new ContainedObjectsBuffer {
						objectData = objectData
					}, false);

					localizedName = localizedNameFormatFields.text;
					unlocalizedName = unlocalizedNameFormatFields.text;
					
					if (localizedNameFormatFields.dontLocalize)
						localizedName = unlocalizedNameFormatFields.text;
				}

				if (localizedName != null)
					DisplayNames.TryAdd(objectData, localizedName.Replace("\n", ""));
				
				if (nameNotes.TryGetValue(objectData, out var unlocalizedNameNote))
					DisplayNameNotes.TryAdd(objectData, unlocalizedNameNote);

				var localizedDescription = API.Localization.GetLocalizedTerm($"Items/{PlayerController.GetAnyObjectIDReplaceForNameAndDesc(objectData.objectID)}Desc");
				if (localizedDescription != null)
					Descriptions.TryAdd(objectData, localizedDescription);
			}
			
			// Setup display name sort orders
			//DisplayNameSortOrders.Clear();
			var objectNames = new List<(ObjectDataCD ObjectData, string Name)>();
			
			foreach (var objectData in GetAllObjectsAndCookedFood()) {
				var objectName = DisplayNames.GetValueOrDefault(objectData);
				objectName ??= $"ZZZ+{GetInternalName(objectData.objectID)}+{objectData.variation}";
				objectName += $"+{objectData.variation}";

				objectNames.Add((objectData, objectName));
			}
			
			objectNames.Sort((a, b) => string.Compare(a.Name, b.Name, LocalizationManager.CurrentCulture, CompareOptions.StringSort));

			for (var i = 0; i < objectNames.Count; i++) {
				var (objectData, _) = objectNames[i];
				//DisplayNameSortOrders.TryAdd(objectData, i);
			}
		}

		private static void BakeCategories() {
			Categories.Clear();

			foreach (var objectData in GetAllObjects()) {
				if (!Categories.ContainsKey(objectData.objectID))
					Categories[objectData.objectID] = new HashSet<string>();
			}
			
			foreach (var subCategory in ObjectIDCategoryCache.SubCategories) {
				foreach (var objectId in subCategory.ObjectIds) {
					if (!Categories.TryGetValue(objectId, out var categories))
						continue;
					
					categories.Add(subCategory.ToString());
				}
			}
		}
		
		private static void BakePrimaryVariations() {
			PrimaryVariations.Clear();
			
			var nameToPrimaryVariation = new Dictionary<string, int>();
			foreach (var objectData in GetAllObjectsAndCookedFood().OrderBy(objectData => objectData.variation)) {
				var displayName = DisplayNames.GetValueOrDefault(objectData) ?? $"{objectData.objectID}:{objectData.variation}";
				var displayNameNote = DisplayNameNotes.GetValueOrDefault(objectData);

				if (displayNameNote != null)
					displayName = $"{displayName} ({displayNameNote})";

				if (PugDatabase.HasComponent<CookedFoodCD>(objectData)) {
					PrimaryVariations[objectData] = objectData.variation;
				} else if (nameToPrimaryVariation.TryGetValue(displayName, out var primaryVariation)) {
					PrimaryVariations[objectData] = primaryVariation;
				} else {
					nameToPrimaryVariation[displayName] = objectData.variation;
					PrimaryVariations[objectData] = objectData.variation;
				}
			}
		}
		
		private static void BakeConditions() {
			AssociatedConditions.Clear();
			AssociatedConditionCategories.Clear();
			ArmorValues.Clear();

			var conditionToCategory = new Dictionary<ConditionID, string>();
			foreach (var conditionCategory in Manager.ui.conditionsIconsTable.conditionCategories) {
				foreach (var condition in conditionCategory.conditions)
					conditionToCategory.TryAdd(condition.Id, conditionCategory.category);
			}
			
			foreach (var objectData in GetAllObjectsAndCookedFood()) {
				var associatedConditions = new List<(ConditionID Id, int Value)>();
				
				// Equipped conditions
				if (PugDatabase.HasComponent<GivesConditionsWhenEquippedBuffer>(objectData)) {
					foreach (var givesConditionsWhenEquipped in PugDatabase.GetBuffer<GivesConditionsWhenEquippedBuffer>(objectData))
						associatedConditions.Add((givesConditionsWhenEquipped.equipmentCondition.id, givesConditionsWhenEquipped.equipmentCondition.value));
				}
				
				// Consumed conditions
				if (PugDatabase.HasComponent<CookedFoodCD>(objectData) && objectData.variation != 0) {
					var ingredients = default(FixedList64Bytes<ObjectDataCD>);
					ingredients.Add(objectData);
					ingredients.Add(new ObjectDataCD {
						objectID = CookedFoodCD.GetPrimaryIngredientFromVariation(objectData.variation),
						amount = 1
					});
					ingredients.Add(new ObjectDataCD {
						objectID = CookedFoodCD.GetSecondaryIngredientFromVariation(objectData.variation),
						amount = 1
					});

					var querySystem = Manager.main.player.querySystem;
					var singleton = querySystem.GetSingleton<PugDatabase.DatabaseBankCD>();
					var singleton2 = querySystem.GetSingleton<ConditionsTableCD>();
					var componentLookup = querySystem.GetComponentLookup<FlowerCD>();
					var componentLookup2 = querySystem.GetComponentLookup<FishCD>();
					var bufferLookup = querySystem.GetBufferLookup<GivesConditionsWhenConsumedBuffer>();
					var conditionsOnConsume = ConditionUIExtensions.GetConditionsOnConsume(objectData, ingredients, true, Entity.Null, singleton, singleton2, componentLookup, componentLookup2, bufferLookup, default, Allocator.Temp);

					for (var i = 0; i < conditionsOnConsume.Length; i++)
						associatedConditions.Add((conditionsOnConsume[i].conditionID, conditionsOnConsume[i].value));
				} else if (PugDatabase.HasComponent<GivesConditionsWhenConsumedBuffer>(objectData)) {
					foreach (var givesConditionsWhenEquipped in PugDatabase.GetBuffer<GivesConditionsWhenConsumedBuffer>(objectData)) {
						associatedConditions.Add((givesConditionsWhenEquipped.conditionDataContainer.conditionData.conditionID, givesConditionsWhenEquipped.conditionDataContainer.conditionData.value));
						
						if (PugDatabase.HasComponent<CookingIngredientCD>(objectData))
							associatedConditions.Add((givesConditionsWhenEquipped.conditionDataContainer.conditionDataWhenCooked.conditionID, givesConditionsWhenEquipped.conditionDataContainer.conditionDataWhenCooked.value));
					}
				}

				// Set bonus conditions
				var setBonusesTable = Manager.ui.mouse.setBonusesTable;
				var associatedSetBonus = setBonusesTable.GetSetBonusID(objectData.objectID);
				if (associatedSetBonus != SetBonusID.None) {
					var associatedSetBonusInfo = setBonusesTable.GetSetBonusInfo(associatedSetBonus);
					
					foreach (var data in associatedSetBonusInfo.setBonusDatas)
						associatedConditions.Add((data.conditionData.conditionID, data.conditionData.value));
				}
				
				// Creature conditions (pets)
				if (PugDatabase.HasComponent<ConditionsBuffer>(objectData)) {
					foreach (var initialCondition in PugDatabase.GetBuffer<ConditionsBuffer>(objectData))
						associatedConditions.Add((initialCondition.condition.conditionData.conditionID, initialCondition.condition.conditionData.value));
				}
				if (PugDatabase.TryGetComponent<InitialRandomConditionsCD>(objectData, out var initialRandomConditionsCD)) {
					ref var initialConditions = ref initialRandomConditionsCD.initialConditions.Value;
					
					for (var i = 0; i < initialConditions.Length; i++)
						associatedConditions.Add((initialConditions[i].condition.conditionID, initialConditions[i].condition.value));
				}
				
				// Pet talents
				if (PugDatabase.HasComponent<PetTalentPoolBuffer>(objectData)) {
					foreach (var petTalent in PugDatabase.GetBuffer<PetTalentPoolBuffer>(objectData)) {
						if (!ScriptableData.TryGetDataBlock<PetTalentDataBlock>(petTalent.petTalentID, out var talentDataBlock))
							continue;

						associatedConditions.Add((talentDataBlock.conditionID, talentDataBlock.value));
					}
				}

				var highestArmorValue = associatedConditions
					.Where(associatedCondition => {
						var conditionEffect = Manager.ui.conditionsIconsTable.GetConditionInfo(associatedCondition.Id).effect;
						return conditionEffect is ConditionEffect.Armor or ConditionEffect.ArmorPercentage;
					})
					.Select(associatedCondition => {
						var value = associatedCondition.Value;
						return Manager.ui.conditionsIconsTable.GetConditionInfo(associatedCondition.Id).showDecimal ? value / 10f : value;
					})
					.DefaultIfEmpty(0f)
					.Max();

				ArmorValues.TryAdd(objectData, highestArmorValue);
				AssociatedConditions.TryAdd(objectData, associatedConditions.Select(condition => condition.Id).ToHashSet());
				AssociatedConditionCategories.TryAdd(objectData, associatedConditions
					.Select(associatedCondition => associatedCondition.Id)
					.Where(id => id != ConditionID.None)
					.Select(id => conditionToCategory.GetValueOrDefault(id))
					.ToHashSet()
				);
			}
		}

		private static void BakeTagLookup() {
			TagLookup.Clear();

			foreach (var objectData in GetAllObjects()) {
				var objectInfo = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation);

				foreach (var tag in objectInfo.tags) {
					if (!TagLookup.ContainsKey(tag))
						TagLookup[tag] = new HashSet<ObjectDataCD>();
					
					TagLookup[tag].Add(objectData);
				}
			}
		}

		private static void BakeInteractSounds() {
			InteractSounds.Clear();
			
			foreach (var objectData in GetAllObjects()) {
				if (objectData.variation != 0)
					continue;
				
				if (PugDatabase.TryGetComponent<CustomAttackSoundCD>(objectData, out var customAttackSoundCD))
					TryAddSound(objectData, customAttackSoundCD.attackSoundId);
				
				if (PugDatabase.TryGetComponent<InstrumentCD>(objectData, out var instrumentCD))
					TryAddSound(objectData, instrumentCD.noteSound);

				if (PugDatabase.TryGetComponent<TileEffectCD>(objectData, out var tileEffectCD))
					TryAddSound(objectData, tileEffectCD.sfxTableDamageId);

				if (TryGetEntityMono(objectData, out var entityMono))
					TryAddSound(objectData, entityMono.soundOptions?.takeDamageSfx.value ?? 0);
				
				switch (PugDatabase.GetObjectInfo(objectData.objectID).objectType) {
					case ObjectType.Helm:
					case ObjectType.BreastArmor:
					case ObjectType.PantsArmor:
					case ObjectType.Necklace:
					case ObjectType.Ring:
					case ObjectType.Offhand:
					case ObjectType.Bag:
					case ObjectType.Lantern:
					case ObjectType.Pouch:
					case ObjectType.MeleeWeapon:
						TryAddSound(objectData, SfxTableID.inventorySFXEquipmentTab);
						break;
					case ObjectType.RangeWeapon:
						TryAddSound(objectData, SfxTableID.strongAttackBow);
						break;
					case ObjectType.SummoningWeapon:
						TryAddSound(objectData, SfxTableID.spawnBatMinion);
						break;
					case ObjectType.ThrowingWeapon:
					case ObjectType.Shovel:
					case ObjectType.Hoe:
					case ObjectType.MiningPick:
					case ObjectType.PaintTool:
					case ObjectType.FishingRod:
					case ObjectType.BugNet:
					case ObjectType.Sledge:
						TryAddSound(objectData, SfxTableID.swingNormalAttackSfx);
						break;
					case ObjectType.RoofingTool:
						TryAddSound(objectData, SfxTableID.roofingTool);
						break;
					case ObjectType.PlaceablePrefab:
						TryAddSound(objectData, SfxTableID.defaultTakeDamage);
						break;
					case ObjectType.Eatable:
						TryAddSound(objectData, SfxTableID.cattleEating);
						break;
					case ObjectType.TrainingDummy:
						TryAddSound(objectData, SfxTableID.trainingDummyHitSfx);
						break;
				}
			}

			return;

			void TryAddSound(ObjectDataCD objectData, int sound) {
				if (sound != 0)
					InteractSounds.TryAdd(objectData.objectID, sound);
			}
		}
		
		private static void BakePlacementOrientations() {
			PlacementOrientations.Clear();

			var databaseBankCD = ClientWorldStateSystem.PugDatabaseBank;
			
			foreach (var objectData in GetAllObjects()) {
				if (!PugDatabase.TryGetComponent<ObjectPropertiesCD>(objectData, out var objectPropertiesCD))
					continue;

				if (!objectPropertiesCD.Has(PropertyID.PlaceableObject.placeableObject))
					continue;

				if (!objectPropertiesCD.Has(PropertyID.PlaceableObject.canBePlacedOnLava)
				    && !objectPropertiesCD.Has(PropertyID.PlaceableObject.canBePlacedOnObjects)
				    && !objectPropertiesCD.Has(PropertyID.PlaceableObject.canBePlacedOnBlockingObjects)
				    && !objectPropertiesCD.Has(PropertyID.PlaceableObject.canBePlacedOnPit)
				    && !objectPropertiesCD.Has(PropertyID.PlaceableObject.canBePlacedOnBlockingObjects)
				    && !objectPropertiesCD.Has(PropertyID.PlaceableObject.canBePlacedOnPlayer)
				    && !objectPropertiesCD.Has(PropertyID.PlaceableObject.canBePlacedOnImmuneTiles)
				    && !objectPropertiesCD.Has(PropertyID.PlaceableObject.canNotBePlacedOnObjects)
				    && !objectPropertiesCD.Has(PropertyID.PlaceableObject.canBePlacedOnAnyWalkableTile)
				    && !objectPropertiesCD.Has(PropertyID.PlaceableObject.canBePlacedOnLowColliders))
					continue;

				ref var objectInfo = ref PugDatabase.GetEntityObjectInfo(objectData.objectID, databaseBankCD.databaseBankBlob, objectData.variation);
				if (!PlaceableObjectTypes.Contains(objectInfo.objectType))
					continue;

				var orientations = new List<int2> {
					objectInfo.prefabTileSize
				};

				if (PugDatabase.HasComponent<DirectionCD>(objectData) && (objectInfo.prefabTileSize.x > 1 || objectInfo.prefabTileSize.y > 1)) {
					var rotatedOrientation = new int2(objectInfo.prefabTileSize.y, objectInfo.prefabTileSize.x);
					
					if (rotatedOrientation.x != objectInfo.prefabTileSize.x)
						orientations.Add(rotatedOrientation);
				}

				PlacementOrientations.TryAdd(objectData, orientations);
			}
		}
		
		public static string GetLocalizedDisplayName(ObjectDataCD objectData) {
			return DisplayNames.GetValueOrDefault(objectData) ?? DisplayNames.GetValueOrDefault(new ObjectDataCD {
				objectID = objectData.objectID
			});
		}
		
		public static string GetLocalizedDisplayName(ObjectID id, int variation = 0) {
			return GetLocalizedDisplayName(new ObjectDataCD { objectID = id, variation = variation });
		}

		public static string GetLocalizedDisplayNameOrDefault(ObjectDataCD objectData) {
			var displayName = GetLocalizedDisplayName(objectData);
			if (displayName == null)
				return objectData.objectID == ObjectID.None ? GetInternalName(objectData) : $"{GetInternalName(objectData)} ({objectData.variation})";

			return displayName;
		}
		
		public static string GetLocalizedDisplayNameOrDefault(ObjectID id, int variation = 0) {
			return GetLocalizedDisplayNameOrDefault(new ObjectDataCD { objectID = id, variation = variation });
		}

		public static string GetUnlocalizedDisplayNameNote(ObjectDataCD objectData) {
			return DisplayNameNotes.GetValueOrDefault(objectData);
		}
		
		public static string GetUnlocalizedDisplayNameNote(ObjectID id, int variation = 0) {
			return GetUnlocalizedDisplayNameNote(new ObjectDataCD { objectID = id, variation = variation });
		}
		
		public static string GetLocalizedDescription(ObjectDataCD objectData) {
			return Descriptions.GetValueOrDefault(objectData);
		}
		
		public static string GetLocalizedDescription(ObjectID id, int variation = 0) {
			return GetLocalizedDescription(new ObjectDataCD { objectID = id, variation = variation });
		}
		
		public static string GetInternalName(ObjectDataCD objectData) {
			return InternalNames.TryGetValue(objectData.objectID, out var internalName) ? internalName : objectData.objectID.ToString();
		}
		
		public static string GetInternalName(ObjectID id) {
			return GetInternalName(new ObjectDataCD { objectID = id });
		}

		public static HashSet<string> GetCategories(ObjectDataCD objectData) {
			return Categories.TryGetValue(objectData.objectID, out var categories) ? categories : new HashSet<string>();
		}
		
		public static HashSet<string> GetCategories(ObjectID id) {
			return GetCategories(new ObjectDataCD { objectID = id });
		}

		public static int GetPrimaryVariation(ObjectDataCD objectData) {
			return PrimaryVariations.GetValueOrDefault(objectData, 0);
		}
		
		public static int GetPrimaryVariation(ObjectID id, int variation = 0) {
			return GetPrimaryVariation(new ObjectDataCD { objectID = id, variation = variation });
		}

		public static bool IsPrimaryVariation(ObjectDataCD objectData) {
			return GetPrimaryVariation(objectData) == objectData.variation;
		}
		
		public static bool IsPrimaryVariation(ObjectID id, int variation) {
			return IsPrimaryVariation(new ObjectDataCD { objectID = id, variation = variation });
		}
		
		public static HashSet<ConditionID> GetAssociatedConditions(ObjectDataCD objectData) {
			return AssociatedConditions.GetValueOrDefault(objectData) ?? AssociatedConditions.GetValueOrDefault(new ObjectDataCD {
				objectID = objectData.objectID
			});
		}
		
		public static HashSet<ConditionID> GetAssociatedConditions(ObjectID id, int variation) {
			return GetAssociatedConditions(new ObjectDataCD { objectID = id, variation = variation });
		}

		public static HashSet<string> GetAssociatedConditionCategories(ObjectDataCD objectData) {
			return AssociatedConditionCategories.GetValueOrDefault(objectData) ?? AssociatedConditionCategories.GetValueOrDefault(new ObjectDataCD {
				objectID = objectData.objectID
			});
		}
		
		public static HashSet<string> GetAssociatedConditionCategories(ObjectID id, int variation) {
			return GetAssociatedConditionCategories(new ObjectDataCD { objectID = id, variation = variation });
		}

		public static Sprite GetIcon(ObjectDataCD objectData, bool preferSmallIcons = false) {
			var objectInfo = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation);
			if (objectInfo == null)
				return null;
			
			var iconToUse = preferSmallIcons ? (objectInfo.smallIcon ?? objectInfo.icon) : objectInfo.icon;
			var iconOverride = Manager.ui.itemOverridesTable.GetIconOverride(objectData, preferSmallIcons);
			if (iconOverride != null)
				iconToUse = iconOverride;
			
			if (IconOverrides.TryGetValue(objectData, out iconOverride))
				iconToUse = iconOverride;

			return iconToUse;
		}
		
		public static Sprite GetIcon(ObjectID id, int variation = 0, bool preferSmallIcons = false) {
			return GetIcon(new ObjectDataCD { objectID = id, variation = variation }, preferSmallIcons);
		}

		public static bool IsNonObtainable(ObjectDataCD objectData) {
			var objectInfo = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation);
			if (objectInfo == null)
				return true;

			if (PugDatabase.HasComponent<PetCD>(objectData))
				return false;
			
			if (objectInfo.objectType is ObjectType.NonObtainable or ObjectType.Creature or ObjectType.Critter or ObjectType.PlayerType && !(PugDatabase.HasComponent<CraftingCD>(objectData) && !PugDatabase.HasComponent<CattleCD>(objectData)))
				return true;

			if (PugDatabase.HasComponent<DontSerializeCD>(objectData) && !PugDatabase.HasComponent<TileCD>(objectData) && objectInfo.objectType is not ObjectType.Creature or ObjectType.Critter)
				return true;
			
			var primaryPrefabEntity = PugDatabase.GetPrimaryPrefabEntity(objectData.objectID, ClientWorldStateSystem.PugDatabaseBank.databaseBankBlob, objectData.variation);
			if (primaryPrefabEntity != Entity.Null) {
				if ((EntityUtility.IsComponentEnabled<DontDropSelfCD>(primaryPrefabEntity, API.Client.World) && !PugDatabase.HasComponent<DiggableCD>(objectData)) && !PugDatabase.HasComponent<IsExplosiveCD>(objectData) && !PugDatabase.HasComponent<ExplodeStateCD>(objectData) && !PugDatabase.HasComponent<WayPointCD>(objectData) && !PugDatabase.HasComponent<PortalCD>(objectData))
					return true;
			}
			
			if (IsIndestructible(objectData))
				return true;

			if (!ItemBrowserAPI.ObjectEntryRegistry.GetAllEntries(ObjectEntryType.Source, objectData).Any())
				return true;

			return false;
		}
		
		public static bool IsNonObtainable(ObjectID id, int variation = 0) {
			return IsNonObtainable(new ObjectDataCD { objectID = id, variation = variation });
		}

		public static bool IsIndestructible(ObjectDataCD objectData) {
			if (PugDatabase.HasComponent<AllowHealthRegenerationInCombatCD>(objectData) && PugDatabase.GetComponent<HealthCD>(objectData).maxHealth >= 9999999 && PugDatabase.GetComponent<HealthRegenerationCD>(objectData).NormalizedHealthIncreasePerFiveSeconds >= 1f)
				return true;
			
			if (PugDatabase.TryGetComponent<DamageReductionCD>(objectData, out var damageReductionCD) && damageReductionCD.reduction >= 999999)
				return true;
			
			if (PugDatabase.HasComponent<ProjectileCD>(objectData) || PugDatabase.HasComponent<MortarProjectileCD>(objectData))
				return true;
			
			if (PugDatabase.TryGetComponent<SnakeMovementStateCD>(objectData, out var snakeMovementStateCD) && snakeMovementStateCD.tailObjectId == objectData.objectID)
				return true;
			
			var primaryPrefabEntity = PugDatabase.GetPrimaryPrefabEntity(objectData.objectID, ClientWorldStateSystem.PugDatabaseBank.databaseBankBlob, objectData.variation);
			if (primaryPrefabEntity != Entity.Null && EntityUtility.IsComponentEnabled<IndestructibleCD>(primaryPrefabEntity, API.Client.World))
				return true;

			return false;
		}
		
		public static bool IsIndestructible(ObjectID id, int variation = 0) {
			return IsIndestructible(new ObjectDataCD { objectID = id, variation = variation });
		}
		
		public static IEnumerable<ObjectDataCD> GroupAndSumObjects(IEnumerable<ObjectDataCD> objects, bool ignoreVariation) {
			return objects.GroupBy(objectData => ignoreVariation ? (int) objectData.objectID : (((int) objectData.objectID) * 10000) + objectData.variation)
				.Select(group => {
					var first = group.First();
					return new ObjectDataCD {
						objectID = first.objectID,
						variation = first.variation,
						amount = group.Sum(objectData => PugDatabase.GetObjectInfo(first.objectID, first.variation) is { isStackable: true } ? objectData.amount : 1)
					};
				});
		}
		
		public static IEnumerable<CraftingObject> GroupAndSumObjects(IEnumerable<CraftingObject> objects) {
			return objects.GroupBy(objectData => objectData.objectID)
				.Select(group => {
					var first = group.First();
					return new CraftingObject {
						objectID = first.objectID,
						amount = group.Sum(objectData => PugDatabase.GetObjectInfo(first.objectID) is { isStackable: true } ? objectData.amount : 1)
					};
				});
		}
		
		public static IEnumerable<ObjectDataCD> GetAllObjects() {
			return PugDatabase.objectsByType.Keys;
		}
		
		public static IEnumerable<ObjectDataCD> GetAllObjectsAndCookedFood() {
			foreach (var objectData in GetAllObjects())
				yield return objectData;

			var allIngredients = GetAllObjects()
				.Where(objectData => objectData.variation == 0 && PugDatabase.HasComponent<CookingIngredientCD>(objectData))
				.ToList();

			foreach (var ingredientA in allIngredients) {
				foreach (var ingredientB in allIngredients) {
					var ingredientARarity = PugDatabase.GetObjectInfo(ingredientA.objectID).rarity;
					var ingredientBRarity = PugDatabase.GetObjectInfo(ingredientB.objectID).rarity;
					
					var primaryIngredient = CookedFoodCD.GetPrimaryIngredient(ingredientA.objectID, ingredientB.objectID);

					var turnsIntoFood = PugDatabase.GetComponent<CookingIngredientCD>(primaryIngredient).turnsIntoFood;
					var turnsIntoFoodVariation = CookedFoodCD.GetFoodVariation(ingredientA.objectID, ingredientB.objectID);
					var turnsIntoFoodCD = PugDatabase.GetComponent<CookedFoodCD>(turnsIntoFood);
					
					var canBeEpic = ingredientARarity == Rarity.Rare && PugDatabase.HasComponent<FlowerCD>(ingredientA.objectID)
					                || ingredientBRarity == Rarity.Rare && PugDatabase.HasComponent<FlowerCD>(ingredientB.objectID)
					                || ingredientARarity == Rarity.Legendary
					                || ingredientBRarity == Rarity.Legendary;

					yield return new ObjectDataCD {
						objectID = turnsIntoFood,
						variation = turnsIntoFoodVariation
					};

					if (canBeEpic) {
						yield return new ObjectDataCD {
							objectID = turnsIntoFoodCD.epicVersion,
							variation = turnsIntoFoodVariation
						};
					}
				}
			}
		}
		
		public static IEnumerable<ObjectDataCD> GetAllObjectsWithTag(ObjectCategoryTag tag) {
			if (tag == ObjectCategoryTag.None)
				return Array.Empty<ObjectDataCD>();
			
			return GetAllObjects().Where(objectData => objectData.variation == 0 && ObjectCategoryTagsCD.HasTag(PugDatabase.GetComponent<ObjectCategoryTagsCD>(objectData).tagsBitMask, tag));
		}

		public static int GetDamage(ObjectDataCD objectData) {
			if (PugDatabase.TryGetComponent<HasWeaponDamageCD>(objectData, out var hasWeaponDamageCD)) {
				if (hasWeaponDamageCD.isMagic)
					return GetDamage(objectData, DamageCategory.Magic);
				
				if (hasWeaponDamageCD.isRange)
					return GetDamage(objectData, DamageCategory.PhysicalRange);

				return math.max(GetDamage(objectData, DamageCategory.PhysicalMelee), GetDamage(objectData, DamageCategory.Explosive));
			}

			return math.max(GetDamage(objectData, DamageCategory.Summon), GetDamage(objectData, DamageCategory.Explosive));
		}
		
		public static int GetDamage(ObjectID id, int variation = 0) {
			return GetDamage(new ObjectData { objectID = id, variation = variation });
		}

		private static int GetDamageFromLevelEntity(ObjectDataCD objectData) {
			var levelEntity = EntityUtility.GetLevelEntity(objectData);
			if (levelEntity != Entity.Null) {
				if (EntityUtility.TryGetComponentData<WeaponDamageCD>(levelEntity, API.Client.World, out var weaponDamageCD))
					return weaponDamageCD.GetDamage(false);
				
				if (EntityUtility.TryGetComponentData<AttackContinuouslyCD>(levelEntity, API.Client.World, out var attackContinuouslyCD))
					return attackContinuouslyCD.damage;
			}

			return 0;
		}

		public enum DamageCategory {
			PhysicalMelee,
			PhysicalRange,
			Magic,
			Summon,
			Explosive,
			Trap
		}
		
		public static int GetDamage(ObjectDataCD objectData, DamageCategory category) {
			switch (category) {
				case DamageCategory.PhysicalMelee:
				case DamageCategory.PhysicalRange:
				case DamageCategory.Magic:
					if (!PugDatabase.TryGetComponent<HasWeaponDamageCD>(objectData, out var hasWeaponDamageCD) || PugDatabase.HasComponent<StateInfoCD>(objectData))
						return 0;

					if (category == DamageCategory.PhysicalMelee && (hasWeaponDamageCD.isRange || hasWeaponDamageCD.isMagic))
						return 0;

					if (category == DamageCategory.PhysicalRange && (!hasWeaponDamageCD.isRange || hasWeaponDamageCD.isMagic))
						return 0;
					
					if (category == DamageCategory.Magic && !hasWeaponDamageCD.isMagic)
						return 0;
					
					if (StatsUIUtility.HasAreaDamage(objectData, API.Client.World, out var attackContinuouslyCD, out var destroyTimerCD, out var areaDamageObjectID)) {
						var areaDamage = GetDamageFromLevelEntity(new ObjectDataCD { objectID = areaDamageObjectID, variation = objectData.variation });
						return areaDamage;
					}
			
					return GetDamageFromLevelEntity(objectData);
				case DamageCategory.Summon:
					if (!PugDatabase.TryGetComponent<SecondaryUseCD>(objectData, out var secondaryUseCD) || !secondaryUseCD.summonsMinion)
						return 0;

					if (!PugDatabase.TryGetComponent<LevelCD>(objectData, out var levelCD) || !PugDatabase.TryGetComponent<MinionCD>(secondaryUseCD.minionToSpawn, out var minionCD))
						return 0;
					
					return MinionExtensions.GetMinionBaseDamage(minionCD, levelCD.level);
				case DamageCategory.Explosive:
					return StatsUIUtility.HasExplosiveWeapon(objectData, out var isExplosiveCD, API.Client.World) ? isExplosiveCD.damage : 0;
			}

			return 0;
		}

		public static int GetDamage(ObjectID id, int variation, DamageCategory category) {
			return GetDamage(new ObjectDataCD { objectID = id, variation = variation }, category);
		}

		public static int GetBaseLevel(ObjectDataCD objectData) {
			return PugDatabase.TryGetComponent<LevelCD>(objectData, out var levelCD) ? levelCD.level : 0;
		}
		
		public static int GetBaseLevel(ObjectID id, int variation = 0) {
			return GetBaseLevel(new ObjectData { objectID = id, variation = variation });
		}

		public static float GetArmor(ObjectDataCD objectData) {
			return ArmorValues.GetValueOrDefault(objectData);
		}

		public static float GetArmor(ObjectID id, int variation = 0) {
			return GetArmor(new ObjectData { objectID = id, variation = variation });
		}

		// from InventoryUtility.GetRaritySellValue
		public static int GetValue(ObjectDataCD objectData, bool buy = false) {
			var objectInfo = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation);
			if (objectData.objectID == ObjectID.None || PugDatabase.HasComponent<CantBeSoldAuthoring>(objectData) || objectInfo.rarity == Rarity.Legendary)
				return 0;

			var sellValue = objectInfo.sellValue;
			if (sellValue < 0) {
				sellValue = GetRaritySellValue(objectInfo.rarity);
				
				if (PugDatabase.HasComponent<CookedFoodCD>(objectData)) {
					var primaryIngredient = CookedFoodCD.GetPrimaryIngredientFromVariation(objectData.variation);
					var secondaryIngredient = CookedFoodCD.GetSecondaryIngredientFromVariation(objectData.variation);
					sellValue = GetValue(primaryIngredient, 0, buy) + GetValue(secondaryIngredient, 0, buy);
				} else {
					var extraSellFromIngredients = 0;
					var requiredObjectsToCraft = objectInfo.requiredObjectsToCraft;

					foreach (var craftingObject in requiredObjectsToCraft) {
						var ingredientObjectInfo = PugDatabase.GetObjectInfo(craftingObject.objectID);
						if (ingredientObjectInfo.sellValue != 0)
							extraSellFromIngredients += GetRaritySellValue(ingredientObjectInfo.rarity) * craftingObject.amount;
					}

					if (extraSellFromIngredients > 0)
						sellValue = (int) math.round(math.max(1f, sellValue * 0.3f) + extraSellFromIngredients);
				}

				var randomization = Unity.Mathematics.Random.CreateFromIndex((uint)objectData.objectID).NextFloat(-0.1f, 0.1f);
				sellValue = math.max(1, sellValue + (int) math.round(sellValue * randomization));
			}

			if (buy) {
				sellValue = math.max(1, sellValue);
				var buyValueMultiplier = objectInfo.buyValueMultiplier;
				return (int) math.round(sellValue * 5f * buyValueMultiplier);
			}

			return sellValue;
		}
		
		public static int GetValue(ObjectID id, int variation = 0, bool buy = false) {
			return GetValue(new ObjectData { objectID = id, variation = variation }, buy);
		}

		// from InventoryUtility.GetRaritySellValue
		private static int GetRaritySellValue(Rarity rarity) {
			return 1 + math.max(0, (int) rarity) * 5;
		}
		
		public static int GetInteractSoundId(ObjectDataCD objectData) {
			return InteractSounds.GetValueOrDefault(objectData.objectID, 0);
		}
		
		public static int GetInteractSoundId(ObjectID id, int variation) {
			return GetInteractSoundId(new ObjectDataCD { objectID = id, variation = variation });
		}
		
		public static bool TryGetPlacementOrientations(ObjectDataCD objectData, out List<int2> orientations) {
			return PlacementOrientations.TryGetValue(objectData, out orientations);
		}
		
		public static bool TryGetPlacementOrientations(ObjectID id, int variation, out List<int2> orientations) {
			return TryGetPlacementOrientations(new ObjectDataCD { objectID = id, variation = variation }, out orientations);
		}

		public static IEnumerable<(int2 Orientation, HashSet<ObjectDataCD> AssociatedObjects)> GetAllUniquePlacementOrientations() {
			var map = new Dictionary<int2, HashSet<ObjectDataCD>>();

			foreach (var (objectData, orientations) in PlacementOrientations) {
				foreach (var orientation in orientations) {
					if (!map.ContainsKey(orientation))
						map[orientation] = new HashSet<ObjectDataCD>();

					map[orientation].Add(objectData);
				}
			}
			
			return map.OrderBy(entry => entry.Key.x * 1000 + entry.Key.y).Select(entry => (entry.Key, entry.Value));
		}

		public static bool TryGetEntityMono(ObjectDataCD objectData, out EntityMonoBehaviour entityMono) {
			entityMono = null;
			
			var objectInfo = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation);
			var graphicalObject = objectInfo.prefabInfo?.GetGraphical();
			
			return graphicalObject != null && graphicalObject.TryGetComponent(out entityMono);
		}
		
		public static List<(ObjectID Id, List<Biome> Biomes, List<Tileset> Tilesets)> GetAllCritterSpawnAreas(List<(ObjectData ObjectData, GameObject Authoring)> allObjects) {
			var spawnAreas = allObjects
				.Where(entry => PugDatabase.TryGetComponent<ObjectPropertiesCD>(entry.ObjectData, out var propertiesCD) && propertiesCD.Has(PropertyID.Critter.spawnContinuously))
				.GroupBy(entry => entry.ObjectData.objectID)
				.Select(group => {
					var objectData = group.First().ObjectData;
					var propertiesCD = PugDatabase.GetComponent<ObjectPropertiesCD>(objectData);

					var biomesToSpawnIn = propertiesCD.GetManagedList<Biome>(PropertyID.Critter.biomesToSpawnIn);
					var tilesetsToSpawnIn = propertiesCD.Has(PropertyID.Critter.tilesetsToSpawnIn)
						? propertiesCD.GetManagedList<Tileset>(PropertyID.Critter.tilesetsToSpawnIn)
						: new List<Tileset>();

					biomesToSpawnIn.Remove(Biome.None);
					
					return (
						objectData.objectID,
						biomesToSpawnIn,
						tilesetsToSpawnIn
					);
				})
				.ToList();

			// Hardcoded case for blackbugs in passage TODO
			foreach (var spawnArea in spawnAreas) {
				if (spawnArea.biomesToSpawnIn.Count == 0 && spawnArea.tilesetsToSpawnIn.Count == 0)
					spawnArea.biomesToSpawnIn.Add(Biome.Passage);
			}
			
			return spawnAreas;
		}
		
		private static readonly HashSet<EquipmentSlotType> CarriedEquipmentSlotTypes = new() {
			EquipmentSlotType.MeleeWeaponSlot,
			EquipmentSlotType.RangeWeaponSlot,
			EquipmentSlotType.ShovelSlot,
			EquipmentSlotType.HoeSlot,
			EquipmentSlotType.BugNet,
			EquipmentSlotType.SeederSlot,
			EquipmentSlotType.Shield,
			EquipmentSlotType.InstrumentSlot,
			EquipmentSlotType.FishingRodSlot
		};
		
		public static bool IsCarriedObject(ObjectType objectType) {
			var equipmentSlotType = PlayerController.GetEquippedSlotTypeForObjectType(objectType, default, default, default, default, default);
			return objectType != ObjectType.ThrowingWeapon && CarriedEquipmentSlotTypes.Contains(equipmentSlotType);
		}
	}
}