using System;
using System.Collections.Generic;
using ItemBrowser.Common.Api.SortingAndFiltering;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Serialization;

namespace ItemBrowser.Common.UserInterface.Browser {
	public class CategoryFilterList : ItemSlotsUIContainer, IScrollable {
		public Vector2Int size = Vector2Int.one;

		private List<CategoryFilter.PrimaryCategory> _primaryCategories = new();
		private List<CategoryFilter.SecondaryCategory> _secondaryCategories = new();

		private float _currentScroll;
		private int _prevStartIndex;
		private int _prevSelectedIndex;

		public override int MAX_ROWS => size.y;
		public override int MAX_COLUMNS => size.x;

		public override UIScrollWindow uiScrollWindow => GetComponent<UIScrollWindow>();
		
		private bool IsPrimaryCategoryList => _primaryCategories.Count > 0;

		public void SetPrimaryCategories(List<CategoryFilter.PrimaryCategory> primaryCategories) {
			_primaryCategories = primaryCategories;
			_secondaryCategories.Clear();
		}

		public void SetSecondaryCategories(List<CategoryFilter.SecondaryCategory> secondaryCategories) {
			_secondaryCategories = secondaryCategories;
			_primaryCategories.Clear();
		}

		public void ResetScroll() {
			uiScrollWindow.ResetScroll();
		}
		
		protected override void Awake() {
			itemSlots = new List<SlotUIBase>(MAX_ROWS * MAX_COLUMNS);

			for (var i = 0; i < MAX_ROWS * MAX_COLUMNS; i++) {
				var slotUIBase = Instantiate(itemSlotPrefab, itemSlotsRoot.transform);
				itemSlots.Add(slotUIBase);
				slotUIBase.gameObject.SetActive(false);
			}
		}
		
		public void UpdateContainingElements(float scroll) {
			_currentScroll = scroll;
			int num = math.max(0, ((int)math.floor(_currentScroll / spread) - 1) * MAX_COLUMNS);
			int num2 = math.max(0, ((int)math.floor(_currentScroll / spread) + MAX_ROWS) * MAX_COLUMNS);
			float num3 = spread * (float)(num / MAX_COLUMNS);
			float sideStartPosition = GetSideStartPosition(MAX_COLUMNS);
			float num4 = 0f;
			int num5 = 0;
			int num6 = -1;
			if (Manager.ui.currentSelectedUIElement is CategoryFilterSlot categoryFilterSlot)
				num6 = categoryFilterSlot.visibleSlotIndex;

			for (int i = 0; i < itemSlots.Count; i++) {
				int num7 = num + i;
				if (num7 >= num2 || num7 >= (IsPrimaryCategoryList ? _primaryCategories.Count : _secondaryCategories.Count)) {
					itemSlots[i].gameObject.SetActive(false);
					continue;
				}

				var obj = itemSlots[i] as CategoryFilterSlot;
				
				if (IsPrimaryCategoryList)
					obj.SetPrimaryCategory(_primaryCategories[num7], num7);
				else
					obj.SetSecondaryCategory(_secondaryCategories[num7], num7);

				int num8 = i % MAX_COLUMNS;
				int num9 = i / MAX_COLUMNS;
				obj.transform.localPosition = new Vector3(sideStartPosition + (float)num8 * spread, num4 - (float)num9 * spread - num3, 0f);
				obj.gameObject.SetActive(value: true);
				num5++;
			}

			base.visibleRows = num5;
			base.visibleColumns = 1;
			if (_prevStartIndex != num) {
				_prevStartIndex = num;
				if (num6 != -1 && (!Manager.input.SystemPrefersKeyboardAndMouse() || !Manager.input.SystemIsUsingMouse())) {
					for (int j = 0; j < itemSlots.Count; j++) {
						if (itemSlots[j].visibleSlotIndex == _prevSelectedIndex) {
							Manager.ui.DeselectAnySelectedUIElement();
							itemSlots[j].Select();
							Manager.ui.mouse.PlaceMousePositionOnSelectedUIElementWhenControlledByJoystick();
							break;
						}
					}
				}
			}

			_prevSelectedIndex = num6;
		}

		public bool IsBottomElementSelected() {
			if (Manager.ui.currentSelectedUIElement == null)
				return false;

			var indexOfElement = GetIndexOfElement(Manager.ui.currentSelectedUIElement);
			if (indexOfElement == -1)
				return false;

			return indexOfElement + MAX_COLUMNS >= (IsPrimaryCategoryList ? _primaryCategories.Count : _secondaryCategories.Count);
		}

		public bool IsTopElementSelected() {
			if (Manager.ui.currentSelectedUIElement == null) {
				return false;
			}

			int indexOfElement = GetIndexOfElement(Manager.ui.currentSelectedUIElement);
			if (indexOfElement == -1) {
				return false;
			}

			return indexOfElement < MAX_COLUMNS;
		}
		
		private int GetIndexOfElement(UIelement element) {
			for (var i = 0; i < itemSlots.Count && itemSlots[i].gameObject.activeSelf; i++) {
				if (itemSlots[i] == element)
					return i;
			}

			return -1;
		}

		public float GetCurrentWindowHeight() {
			return (IsPrimaryCategoryList ? _primaryCategories.Count : _secondaryCategories.Count) * spread + (1f / 16f);
		}

		private float GetSideStartPosition(int size) {
			return (0f - (size - 1) / 2f) * spread;
		}
	}
}