using System;
using System.Collections.Generic;
using ItemBrowser.Common.Api.Entries;
using ItemBrowser.Common.Api.Pooling;
using ItemBrowser.Common.Api.SortingAndFiltering;
using PugMod;
using UnityEngine;

namespace ItemBrowser.Common.Api {
	public class ItemBrowserRegistry {
		internal readonly HashSet<ObjectDataCD> Items = new();
		internal readonly HashSet<ObjectDataCD> Creatures = new();
		internal readonly HashSet<ObjectDataCD> TechnicalObjects = new();
		internal readonly HashSet<ObjectDataCD> DeprecatedObjects = new();
		internal readonly HashSet<ObjectDataCD> ChecklistObjects = new();
		internal readonly HashSet<ObjectDataCD> CookingObjects = new();
		
		internal readonly List<(string Group, Filter Filter)> ItemFilters = new();
		internal readonly List<(string Group, Filter Filter)> CreatureFilters = new();
		internal readonly List<(string Group, Filter Filter)> ChecklistFilters = new();
		internal readonly List<(string Group, Filter Filter)> CookingFilters = new();

		internal readonly List<Sorter> ItemSorters = new();
		internal readonly List<Sorter> CreatureSorters = new();
		internal readonly List<Sorter> ChecklistSorters = new();
		internal readonly List<Sorter> CookingSorters = new();
		
		internal readonly List<CategoryFilter> ItemCategoryFilters = new();
		internal readonly List<CategoryFilter> CreatureCategoryFilters = new();
		internal readonly List<CategoryFilter> ChecklistCategoryFilters = new();
		internal readonly List<CategoryFilter> CookingCategoryFilters = new();

		internal readonly List<ObjectEntryProvider> EntryProviders = new();
		internal readonly Dictionary<Type, ObjectEntryDisplayBase> EntryToDisplayComponent = new();

		internal readonly Dictionary<Type, PoolSystem> ElementPools = new();

		public void AddItem(ObjectDataCD item) {
			Items.Add(item);
		}

		public void RemoveItem(ObjectDataCD item) {
			Items.Remove(item);
		}
		
		public void AddCreature(ObjectDataCD creature) {
			Creatures.Add(creature);
		}
		
		public void RemoveCreature(ObjectDataCD creature) {
			Creatures.Remove(creature);
		}
		
		public void AddToChecklist(ObjectDataCD objectData) {
			ChecklistObjects.Add(objectData);
		}
		
		public void RemoveFromChecklist(ObjectDataCD objectData) {
			ChecklistObjects.Remove(objectData);
		}
		
		public void AddToCooking(ObjectDataCD objectData) {
			CookingObjects.Add(objectData);
		}
		
		public void RemoveFromCooking(ObjectDataCD objectData) {
			CookingObjects.Remove(objectData);
		}
		
		public void AddTechnicalObject(ObjectDataCD objectData) {
			TechnicalObjects.Add(objectData);
		}

		public void RemoveTechnicalObject(ObjectDataCD objectData) {
			TechnicalObjects.Remove(objectData);
		}
		
		public void AddDeprecatedObject(ObjectDataCD objectData) {
			DeprecatedObjects.Add(objectData);
		}
		
		public void RemoveDeprecatedObject(ObjectDataCD objectData) {
			DeprecatedObjects.Remove(objectData);
		}
		
		public void AddEntryProvider(ObjectEntryProvider provider) {
			EntryProviders.Add(provider);
		}

		public void AddEntryDisplay(ObjectEntryDisplayBase component) {
			if (component == null)
				return;

			var gameObject = component.gameObject;
			foreach (var sr in gameObject.GetComponentsInChildren<SpriteRenderer>())
				sr.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
			foreach (var pugText in gameObject.GetComponentsInChildren<PugText>())
				pugText.style.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;

			foreach (var type in API.Reflection.GetTypes(0)) {
				if (component.AssociatedEntry.IsAssignableFrom(type)) {
					EntryToDisplayComponent.TryAdd(type, component);
					// Logger.LogInfo($"{type.GetNameChecked()} -> {component.gameObject.name} display");
				}
			}
		}
		
		public void AddFilter(string group, Filter filter) {
			if (filter.Scope.HasFlag(FilterAndSorterScope.Items))
				ItemFilters.Add((group, filter));
			
			if (filter.Scope.HasFlag(FilterAndSorterScope.Creatures))
				CreatureFilters.Add((group, filter));
			
			if (filter.Scope.HasFlag(FilterAndSorterScope.Checklist))
				ChecklistFilters.Add((group, filter));
			
			if (filter.Scope.HasFlag(FilterAndSorterScope.Cooking))
				CookingFilters.Add((group, filter));
		}
		
		public void AddSorter(Sorter sorter) {
			if (sorter.Scope.HasFlag(FilterAndSorterScope.Items))
				ItemSorters.Add(sorter);
			
			if (sorter.Scope.HasFlag(FilterAndSorterScope.Creatures))
				CreatureSorters.Add(sorter);
			
			if (sorter.Scope.HasFlag(FilterAndSorterScope.Checklist))
				ChecklistSorters.Add(sorter);
			
			if (sorter.Scope.HasFlag(FilterAndSorterScope.Cooking))
				CookingSorters.Add(sorter);
		}
		
		public void AddCategoryFilter(CategoryFilter grouping) {
			if (grouping.Scope.HasFlag(FilterAndSorterScope.Items))
				ItemCategoryFilters.Add(grouping);
			
			if (grouping.Scope.HasFlag(FilterAndSorterScope.Creatures))
				CreatureCategoryFilters.Add(grouping);
			
			if (grouping.Scope.HasFlag(FilterAndSorterScope.Checklist))
				ChecklistCategoryFilters.Add(grouping);
			
			if (grouping.Scope.HasFlag(FilterAndSorterScope.Cooking))
				CookingCategoryFilters.Add(grouping);
		}
		
		public void AddPooledElement(PooledElement element) {
			if (!element.gameObject.TryGetComponent<UIelement>(out var attachedUIElement))
				return;

			var attachedUIElementType = attachedUIElement.GetType();
			if (ElementPools.ContainsKey(attachedUIElementType))
				return;
				
			if (element.overrideMaskInteractionAtRuntime) {
				foreach (var text in attachedUIElement.gameObject.GetComponentsInChildren<PugText>(true))
					text.style.maskInteraction = element.maskInteraction;
					
				foreach (var sr in attachedUIElement.gameObject.GetComponentsInChildren<SpriteRenderer>(true))
					sr.maskInteraction = element.maskInteraction;
			}

			var parent = new GameObject($"ElementPool {attachedUIElementType.GetNameChecked()}");
			UnityEngine.Object.DontDestroyOnLoad(parent);
			
			var poolSystem = new PoolSystem(attachedUIElement.gameObject, attachedUIElementType, parent.transform, autoEnable: true, element.initialSize, element.maxSize, element.maxFreeSize);
			ElementPools[attachedUIElementType] = poolSystem;
		}
	}
}