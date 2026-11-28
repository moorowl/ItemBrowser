using System;
using System.Collections.Generic;
using ItemBrowser.Common.Options;
using ItemBrowser.Utilities;
using ItemBrowser.Utilities.DataStructures;
using ItemBrowser.Utilities.Extensions;
using Pug.UnityExtensions;
using Unity.Mathematics;
using UnityEngine;

namespace ItemBrowser.Common.UserInterface.Browser {
	public class VirtualObjectList : UIelement, IScrollable {
		public Vector2Int size = Vector2Int.one;
		public SlotUIBase listLayoutItemPrefab;
		public SlotUIBase gridLayoutItemPrefab;
		public float spread;
		public GameObject itemSlotsRoot;
		public bool keepSlotsEnabledAfterInit;
		public bool autoPositionSlots = true;

		private Dictionary<VirtualObjectListLayout, List<SlotUIBase>> _listSlots;
		private float _currentScroll;
		private int _prevStartIndex;
		private int _prevSelectedSlot;
		private readonly List<Entry> _listEntries = new();
		private readonly Dictionary<int, int> _slotToEntryIndex = new();
		private VirtualObjectListLayout _layout;
		private int _filteredOutCount;

		public override bool isShowing => gameObject.activeInHierarchy;
		public override UIScrollWindow uiScrollWindow => GetComponent<UIScrollWindow>();

		private void Awake() {
			TryInstantiateListSlots();
			SetLayout(OptionsManager.Instance.ListLayout);
		}

		private void OnEnable() {
			LateUpdate();
		}

		protected override void LateUpdate() {
			base.LateUpdate();

			if (_layout != OptionsManager.Instance.ListLayout)
				SetLayout(OptionsManager.Instance.ListLayout);
		}

		private void TryInstantiateListSlots() {
			if (_listSlots != null)
				return;
			
			itemSlotsRoot.SetActive(keepSlotsEnabledAfterInit);
			_listSlots = new Dictionary<VirtualObjectListLayout, List<SlotUIBase>>();

			foreach (VirtualObjectListLayout layout in Enum.GetValues(typeof(VirtualObjectListLayout))) {
				_listSlots[layout] = new List<SlotUIBase>();

				GetLayoutInfo(layout, out var rows, out var columns, out _, out var prefab);
				
				var slotIndex = 0;
				for (var y = 0; y < rows; y++) {
					for (var x = 0; x < columns; x++) {
						var listItem = Instantiate(prefab, itemSlotsRoot.transform);
						listItem.uiSlotXPosition = x;
						listItem.uiSlotYPosition = y;
						listItem.visibleSlotIndex = slotIndex;
						listItem.gameObject.SetActive(false);

						_listSlots[layout].Add(listItem);
					
						slotIndex++;
					}
				}
			}
		}
		
		public void SetEntries(List<ObjectDataCD> objects, int filteredOutCount, bool preserveScrollPosition) {
			_prevStartIndex = 0;

			var previousScrollPosition = uiScrollWindow.GetScrollPosition();
			
			_listEntries.Clear();
			foreach (var objectData in objects)
				_listEntries.Add(Entry.Object(objectData));

			if (filteredOutCount > 0)
				_listEntries.Add(Entry.ExtraAmount(filteredOutCount));

			UpdateList();
			
			if (!preserveScrollPosition)
				uiScrollWindow.SetScrollValueImmediately(1f, this);
			else
				uiScrollWindow.ScrollToPosition(previousScrollPosition);
		}

		public void SetLayout(VirtualObjectListLayout layout) {
			GetLayoutInfo(_layout, out _, out _, out var previousListItems, out _);
			GetLayoutInfo(layout, out _, out _, out var currentListItems, out _);
			
			_layout = layout;
			_prevStartIndex = 0;
			
			foreach (var listItem in previousListItems)
				listItem.gameObject.SetActive(false);
			
			foreach (var listItem in currentListItems)
				listItem.gameObject.SetActive(true);
			
			UpdateList();
			uiScrollWindow.ResetScrollValueImmediately(this);
		}

		public void TrySelectListItem(int slotIndex) {
			GetLayoutInfo(_layout, out _, out _, out _, out _);
			
			if (_listEntries.Count == 0 || UserInterfaceUtility.IsUsingMouseAndKeyboard)
				return;

			GetLayoutInfo(_layout, out _, out _, out var listItems, out _);
			
			foreach (var listItem in listItems) {
				if (listItem.visibleSlotIndex == slotIndex)
					UserInterfaceUtility.SelectAndMoveMouseTo(listItem);
			}
		}
		
		public void UpdateContainingElements(float scroll) {
			var previousScroll = _currentScroll;
			_currentScroll = scroll;
			
			if (!Mathf.Approximately(previousScroll, _currentScroll))
				UpdateList();
		}

		public bool IsBottomElementSelected() {
			if (Manager.ui.currentSelectedUIElement == null)
				return false;

			var indexOfElement = GetIndexOfElement(Manager.ui.currentSelectedUIElement);
			if (indexOfElement == -1)
				return false;
			
			GetLayoutInfo(_layout, out _, out var columns, out _, out _);

			return indexOfElement >= _listEntries.Count - _listEntries.Count % columns;
		}

		public bool IsTopElementSelected() {
			if (Manager.ui.currentSelectedUIElement == null)
				return false;

			var indexOfElement = GetIndexOfElement(Manager.ui.currentSelectedUIElement);
			if (indexOfElement == -1)
				return false;
			
			GetLayoutInfo(_layout, out _, out var columns, out _, out _);

			return indexOfElement < columns;
		}

		private int GetIndexOfElement(UIelement element) {
			GetLayoutInfo(_layout, out _, out _, out var listItems, out _);
			
			for (var i = 0; i < listItems.Count && listItems[i].gameObject.activeSelf; i++) {
				if (listItems[i] == element)
					return _slotToEntryIndex.GetValueOrDefault(i);
			}

			return -1;
		}

		public float GetCurrentWindowHeight() {
			GetLayoutInfo(_layout, out _, out var columns, out var listItems, out _);
			
			if (listItems.Count > columns) {
				var totalRows = math.ceil((float) _listEntries.Count / columns);
				return spread * totalRows - 1f / 16f;
			}

			return 0f;
		}

		public void UpdateList() {
			GetLayoutInfo(_layout, out var rows, out var columns, out var listSlots, out _);
			
			var baseOffset = math.max(0, ((int) math.floor(_currentScroll / spread) - 1) * columns);
			var num2 = math.max(0, ((int) math.floor(_currentScroll / spread) + rows) * columns);
			var num3 = spread * (baseOffset / columns);
			var sideStartPosition = GetSideStartPosition(columns);
			var num4 = 0f;

			var prevSelectedSlot = -1;
			if (Manager.ui.currentSelectedUIElement is VirtualObjectListSlot prevSlot)
				prevSelectedSlot = prevSlot.visibleSlotIndex;

			_slotToEntryIndex.Clear();

			for (var i = 0; i < listSlots.Count; i++) {
				var entryToShowIndex = baseOffset + i;
				if (entryToShowIndex >= num2 || entryToShowIndex >= _listEntries.Count) {
					listSlots[i].gameObject.SetActive(false);
					continue;
				}
				
				var entry = _listEntries[entryToShowIndex];

				if (i >= listSlots.Count || i >= num2)
					continue;

				var listSlot = listSlots[i];
				listSlot.gameObject.SetActive(true);

				switch (entry.Type) {
					case EntryType.Object:
						var objectSlot = (VirtualObjectListSlot) listSlot;
						objectSlot.visibleSlotIndex = i;
						objectSlot.SetObject(entry.ObjectData);

						var objectSlotOffsetInColumn = i % columns;
						var objectSlotRow = i / columns;
						objectSlot.transform.localPosition = new Vector3(
							sideStartPosition + objectSlotOffsetInColumn * spread,
							num4 - objectSlotRow * spread - num3,
							0f
						);
						objectSlot.OnDeselectSlot();

						break;
					case EntryType.ExtraAmount:
						listSlot.gameObject.SetActive(true);
						
						var extraAmountSlot = (VirtualObjectListSlot) listSlot;
						extraAmountSlot.visibleSlotIndex = i;
						extraAmountSlot.SetExtraAmount(entry.Amount);

						var extraAmountSlotOffsetInColumn = i % columns;
						var extraAmountSlotRow = i / columns;
						extraAmountSlot.transform.localPosition = new Vector3(
							sideStartPosition + extraAmountSlotOffsetInColumn * spread,
							num4 - extraAmountSlotRow * spread - num3,
							0f
						);
						extraAmountSlot.OnDeselectSlot();
						
						break;
				}

				_slotToEntryIndex[i] = entryToShowIndex;
			}

			if (_prevStartIndex != baseOffset) {
				_prevStartIndex = baseOffset;
				TrySelectListItem(_prevSelectedSlot);
			}
			
			if (Manager.ui.currentSelectedUIElement is VirtualObjectListSlot currentSlot)
				currentSlot.OnSelectSlot();
			
			_prevSelectedSlot = prevSelectedSlot;
		}

		public override UIelement GetAdjacentUIElement(Direction.Id dir, Vector3 currentPosition) {
			return SnapPoint.TryFindNextSnapPoint(this, dir)?.AttachedElement;
		}

		private float GetSideStartPosition(int size) {
			return (0f - (size - 1) / 2f) * spread;
		}

		private void GetLayoutInfo(VirtualObjectListLayout layout, out int rows, out int columns, out List<SlotUIBase> listItems, out SlotUIBase prefab) {
			switch (layout) {
				case VirtualObjectListLayout.Grid:
					rows = size.y;
					columns = size.x;
					prefab = gridLayoutItemPrefab;
					listItems = _listSlots.GetValueOrDefault(VirtualObjectListLayout.Grid);
					break;
				case VirtualObjectListLayout.List:
					rows = size.y;
					columns = 1;
					prefab = listLayoutItemPrefab;
					listItems = _listSlots.GetValueOrDefault(VirtualObjectListLayout.List);
					break;
				default:
					throw new ArgumentOutOfRangeException(nameof(layout), layout, null);
			}
		}

		public readonly struct Entry {
			public readonly EntryType Type;
			public readonly int Amount;
			public readonly ObjectDataCD ObjectData;

			private Entry(EntryType type, int amount, ObjectDataCD objectData) {
				Type = type;
				Amount = amount;
				ObjectData = objectData;
			}
			
			public static Entry Object(ObjectDataCD objectData) {
				return new Entry(EntryType.Object, 0, objectData);
			}

			public static Entry ExtraAmount(int amount) {
				return new Entry(EntryType.ExtraAmount, amount, default);
			}
		}

		public enum EntryType {
			Object,
			ExtraAmount
		}
	}
}