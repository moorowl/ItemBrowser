using System.Collections.Generic;
using Inventory;
using ItemBrowser.Common.Api;
using PugMod;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace ItemBrowser.Utilities {
	public static class MaterialInfoUtility {
		public static List<PugDatabase.MaterialInfo> GetMaterialInfos(params ObjectWithAmount[] materials) {
			var results = new List<PugDatabase.MaterialInfo>();

			var querySystem = API.Client.World.GetExistingSystemManaged<PugQuerySystem>();
			var nearbyChests = ClientWorldStateSystem.NearbyChests;

			using var cookingIngredientsRequired = new NativeList<ObjectWithAmount>(Allocator.Temp);
			using var inventories = new NativeList<Entity>(Allocator.Temp);
			inventories.Add(Manager.main.player.entity);
			
			foreach (var nearbyChest in nearbyChests)
				inventories.Add(nearbyChest);
			
			using var objectsRequired = new NativeList<ObjectWithAmount>(1, Allocator.Temp);
			foreach (var material in materials)
				objectsRequired.Add(material);
			
			using var materialInfos = InventoryUtility.GetMaterialInfos(
				querySystem.GetBufferLookup<ContainedObjectsBuffer>(),
				querySystem.GetBufferLookup<InventoryBuffer>(),
				ClientWorldStateSystem.PugDatabaseBank,
				objectsRequired,
				1f,
				inventories,
				1,
				Allocator.Temp
			);

			for (var i = 0; i < materialInfos.Length; i++) {
				GetNearestMatchingChest(nearbyChests, materialInfos[i].nearbyChestWithMaterial, out var nearestChest, out var nearestChestIcon);

				results.Add(new PugDatabase.MaterialInfo(
					materialInfos[i].objectID,
					materialInfos[i].amountNeeded,
					materialInfos[i].amountAvailable,
					nearestChest,
					nearestChestIcon
				));
			}

			return results;
		}
		
		public static List<PugDatabase.MaterialInfo> GetMaterialInfosForRecipe(ObjectDataCD objectToCraft) {
			var results = new List<PugDatabase.MaterialInfo>();
			
			var objectInfo = PugDatabase.GetObjectInfo(objectToCraft.objectID, objectToCraft.variation);
			if (objectInfo == null)
				return results;

			var querySystem = API.Client.World.GetExistingSystemManaged<PugQuerySystem>();
			var nearbyChests = ClientWorldStateSystem.NearbyChests;
			
			using var inventories = new NativeList<Entity>(Allocator.Temp);
			inventories.Add(Manager.main.player.entity);
				
			foreach (var nearbyChest in nearbyChests)
				inventories.Add(nearbyChest);
			
			using var cookingIngredientsRequired = new NativeList<ObjectWithAmount>(Allocator.Temp);
			if (PugDatabase.HasComponent<CookedFoodCD>(objectToCraft)) {
				cookingIngredientsRequired.Add(new ObjectWithAmount {
					objectID = CookedFoodCD.GetPrimaryIngredientFromVariation(objectToCraft.variation)
				});
				cookingIngredientsRequired.Add(new ObjectWithAmount {
					objectID = CookedFoodCD.GetSecondaryIngredientFromVariation(objectToCraft.variation)
				});
			}
				
			using var materialInfos = InventoryUtility.GetCraftingMaterialInfosForRecipe(
				ClientWorldStateSystem.PugDatabaseBank,
				querySystem.GetBufferLookup<ContainedObjectsBuffer>(),
				querySystem.GetBufferLookup<InventoryBuffer>(),
				querySystem.GetComponentLookup<AnvilCD>(),
				querySystem.GetComponentLookup<ObjectDataCD>(),
				querySystem.GetBufferLookup<SummarizedConditionsBuffer>(),
				querySystem.GetComponentLookup<DurabilityCD>(),
				querySystem.GetComponentLookup<PrioritizedRepairMaterialCD>(),
				querySystem.GetComponentLookup<LevelCD>(),
				new ObjectWithAmount { objectID = objectToCraft.objectID, amount = 1 },
				cookingIngredientsRequired,
				inventories,
				1,
				false,
				false,
				Manager.main.player.entity,
				Manager.main.player.entity,
				Allocator.Temp
			);

			for (var i = 0; i < materialInfos.Length; i++) {
				GetNearestMatchingChest(nearbyChests, materialInfos[i].nearbyChestWithMaterial, out var nearestChest, out var nearestChestIcon);

				results.Add(new PugDatabase.MaterialInfo(
					materialInfos[i].objectID,
					materialInfos[i].amountNeeded,
					materialInfos[i].amountAvailable,
					nearestChest,
					nearestChestIcon
				));
			}

			return results;
		}
		
		private static void GetNearestMatchingChest(List<Entity> allNearbyChests, Entity chestInMaterialInfo, out Entity nearestChest, out Sprite nearestChestIcon) {
			nearestChest = Entity.Null;
			nearestChestIcon = null;

			foreach (var nearbyChest in allNearbyChests) {
				if (nearbyChest != chestInMaterialInfo)
					continue;

				nearestChest = nearbyChest;
				break;
			}
			
			if (EntityUtility.TryGetComponentData<ObjectDataCD>(nearestChest, API.Client.World, out var nearestChestObjectData))
				nearestChestIcon = PugDatabase.GetObjectInfo(nearestChestObjectData.objectID, nearestChestObjectData.variation)?.smallIcon;
		}
		
		public static void GetTotalAmountInInventoryAndNearbyChests(PlayerController player, ObjectDataCD objectData, out int inInventory, out int inNearbyChests) {
			objectData = new ObjectDataCD {
				objectID = objectData.objectID,
				variation = ObjectUtility.GetPrimaryVariation(objectData.objectID, objectData.variation)
			};
			inInventory = 0;
			inNearbyChests = 0;
			
			var querySystem = player.querySystem;
			if (querySystem == null)
				return;

			var inventoryBufferLookup = querySystem.GetBufferLookup<InventoryBuffer>();
			var containedObjectsBufferLookup = querySystem.GetBufferLookup<ContainedObjectsBuffer>();
			
			inInventory = GetTotalAmountInEntity(player.entity, objectData, inventoryBufferLookup, containedObjectsBufferLookup);
			foreach (var chest in player.playerCraftingHandler.GetNearbyChests())
				inNearbyChests += GetTotalAmountInEntity(chest, objectData, inventoryBufferLookup, containedObjectsBufferLookup);
		}
		
		private static int GetTotalAmountInEntity(Entity entity, ObjectDataCD objectData, BufferLookup<InventoryBuffer> inventoryBufferLookup, BufferLookup<ContainedObjectsBuffer> containedObjectsBufferLookup) {
			var isStackable = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation).isStackable;
			var amount = 0;
			
			var containedObjectsBuffer = containedObjectsBufferLookup[entity];
			foreach (var item in inventoryBufferLookup[entity]) {
				for (var i = item.startIndex; i < item.startIndex + item.size; i++)  {
					if (containedObjectsBuffer[i].objectID == objectData.objectID && containedObjectsBuffer[i].variation == objectData.variation)
						amount = isStackable ? amount + containedObjectsBuffer[i].amount : amount + 1;
				}
			}
			
			return amount;
		}
		
		public static void GetTotalAmountInInventoryAndNearbyChests(PlayerController player, ObjectCategoryTag tag, out int inInventory, out int inNearbyChests) {
			inInventory = 0;
			inNearbyChests = 0;
			
			var querySystem = player.querySystem;
			if (querySystem == null)
				return;

			var inventoryBufferLookup = querySystem.GetBufferLookup<InventoryBuffer>();
			var containedObjectsBufferLookup = querySystem.GetBufferLookup<ContainedObjectsBuffer>();
			
			inInventory = GetTotalAmountInEntity(player.entity, tag, inventoryBufferLookup, containedObjectsBufferLookup);
			foreach (var chest in player.playerCraftingHandler.GetNearbyChests())
				inNearbyChests += GetTotalAmountInEntity(chest, tag, inventoryBufferLookup, containedObjectsBufferLookup);
		}
		
		private static int GetTotalAmountInEntity(Entity entity, ObjectCategoryTag tag, BufferLookup<InventoryBuffer> inventoryBufferLookup, BufferLookup<ContainedObjectsBuffer> containedObjectsBufferLookup) {
			var amount = 0;
			
			var containedObjectsBuffer = containedObjectsBufferLookup[entity];
			foreach (var item in inventoryBufferLookup[entity]) {
				for (var i = item.startIndex; i < item.startIndex + item.size; i++) {
					var objectInfo = PugDatabase.GetObjectInfo(containedObjectsBuffer[i].objectID);
					if (objectInfo != null && objectInfo.tags.Contains(tag))
						amount = objectInfo.isStackable ? amount + containedObjectsBuffer[i].amount : amount + 1;
				}
			}
			
			return amount;
		}

		public static bool HasMaterialsInInventoryAndNearbyChestsToCraft(PlayerController player, ObjectDataCD objectToCraft) {
			var objects = GetObjectsInInventoryAndNearbyChests(player);

			if (objectToCraft.variation != 0 && PugDatabase.HasComponent<CookedFoodCD>(objectToCraft)) {
				var primaryIngredient = CookedFoodCD.GetPrimaryIngredientFromVariation(objectToCraft.variation);
				var secondaryIngredient = CookedFoodCD.GetSecondaryIngredientFromVariation(objectToCraft.variation);

				if (primaryIngredient == secondaryIngredient)
					return objects.GetValueOrDefault(primaryIngredient) >= 2;

				return objects.GetValueOrDefault(primaryIngredient) >= 1 && objects.GetValueOrDefault(secondaryIngredient) >= 1;
			}
			
			var recipeInfo = PugDatabase.GetObjectInfo(objectToCraft.objectID, objectToCraft.variation);
			if (recipeInfo.craftingSettings.canOnlyUseAnyMaterialsWithTag != ObjectCategoryTag.None && ObjectUtility.TagLookup.TryGetValue(recipeInfo.craftingSettings.canOnlyUseAnyMaterialsWithTag, out var objectsWithTag)) {
				foreach (var objectData in objectsWithTag) {
					if (objects.TryGetValue(objectData.objectID, out var amount) && amount >= 1)
						return true;
				}

				return false;
			}
			
			foreach (var craftingObject in recipeInfo.requiredObjectsToCraft) {
				if (!objects.TryGetValue(craftingObject.objectID, out var amountInInventory))
					return false;

				if (craftingObject.amount > amountInInventory)
					return false;
			}	

			return true;
		}

		private static Dictionary<ObjectID, int> _cachedObjectsInInventoryAndNearbyChests;
		private static int _lastUpdateObjectsInInventoryAndNearbyChests;
		
		public static Dictionary<ObjectID, int> GetObjectsInInventoryAndNearbyChests(PlayerController player) {
			if (Time.frameCount == _lastUpdateObjectsInInventoryAndNearbyChests)
				return _cachedObjectsInInventoryAndNearbyChests;
			
			var objects = new Dictionary<ObjectID, int>();
			
			var querySystem = player.querySystem;
			if (querySystem == null) {
				_cachedObjectsInInventoryAndNearbyChests = objects;
				_lastUpdateObjectsInInventoryAndNearbyChests = Time.frameCount;

				return objects;
			}

			var inventoryBufferLookup = querySystem.GetBufferLookup<InventoryBuffer>();
			var containedObjectsBufferLookup = querySystem.GetBufferLookup<ContainedObjectsBuffer>();
			
			AddObjectsInEntity(player.entity, objects, ClientWorldStateSystem.PugDatabaseBank.databaseBankBlob, inventoryBufferLookup, containedObjectsBufferLookup);
			foreach (var chest in ClientWorldStateSystem.NearbyChests)
				AddObjectsInEntity(chest, objects, ClientWorldStateSystem.PugDatabaseBank.databaseBankBlob, inventoryBufferLookup, containedObjectsBufferLookup);

			_cachedObjectsInInventoryAndNearbyChests = objects;
			_lastUpdateObjectsInInventoryAndNearbyChests = Time.frameCount;
			
			return objects;
		}
		
		private static void AddObjectsInEntity(Entity entity, Dictionary<ObjectID, int> objects, BlobAssetReference<PugDatabase.PugDatabaseBank> pugDatabaseBlob, BufferLookup<InventoryBuffer> inventoryBufferLookup, BufferLookup<ContainedObjectsBuffer> containedObjectsBufferLookup) {
			var containedObjectsBuffer = containedObjectsBufferLookup[entity];
			foreach (var inventory in inventoryBufferLookup[entity]) {
				for (var i = inventory.startIndex; i < inventory.startIndex + inventory.size; i++) {
					var objectData = containedObjectsBuffer[i];
					var amount = PugDatabase.GetEntityObjectInfo(objectData.objectID, pugDatabaseBlob).isStackable ? objectData.amount : 1;

					if (!objects.TryAdd(objectData.objectID, amount))
						objects[objectData.objectID] += amount;
				}
			}
		}
	}
}