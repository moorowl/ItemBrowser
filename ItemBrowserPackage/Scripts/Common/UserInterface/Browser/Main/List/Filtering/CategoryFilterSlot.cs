using System.Collections.Generic;
using ItemBrowser.Common.Api.SortingAndFiltering;
using ItemBrowser.Common.UserInterface.SlotIcons;
using UnityEngine;

namespace ItemBrowser.Common.UserInterface.Browser {
	public class CategoryFilterSlot : ItemBrowserSlot {
		public PugText symbolText;
		public GameObject optionalToggledBorder;
		public ObjectListView objectListView;
		
		private CategoryFilter.PrimaryCategory _optionalPrimaryCategory;
		private CategoryFilter.SecondaryCategory _optionalSecondaryCategory;
		private int _index;

		public void SetPrimaryCategory(CategoryFilter.PrimaryCategory category, int index) {
			_optionalPrimaryCategory = category;
			_optionalSecondaryCategory = null;
			_index = index;
			
			ApplyIcon();
		}

		public void SetSecondaryCategory(CategoryFilter.SecondaryCategory category, int index) {
			_optionalSecondaryCategory = category;
			_optionalPrimaryCategory = null;
			_index = index;

			ApplyIcon();
		}

		private void ApplyIcon() {
			if (_optionalPrimaryCategory == null && _optionalSecondaryCategory == null)
				return;

			var objectToShow = _optionalPrimaryCategory?.IconFromObject ?? _optionalSecondaryCategory.IconFromObject;
			var iconToShow = _optionalPrimaryCategory?.IconFromSprite ?? _optionalSecondaryCategory.IconFromSprite;
			var symbolToShow = _optionalPrimaryCategory?.Symbol ?? _optionalSecondaryCategory.Symbol;
			
			if (iconToShow != null) {
				icon.gameObject.SetActive(true);
				symbolText.gameObject.SetActive(false);
				
				icon.sprite = iconToShow;
				icon.transform.localPosition = Vector3.zero;

				Icon = new BasicSlotIcon();
			} else if (objectToShow != ObjectID.None) {
				icon.gameObject.SetActive(true);
				symbolText.gameObject.SetActive(false);

				Icon = new BasicSlotIcon(new ObjectDataCD {
					objectID = objectToShow
				});
			} else if (!string.IsNullOrWhiteSpace(symbolToShow)) {
				icon.gameObject.SetActive(false);
				symbolText.gameObject.SetActive(true);
				
				symbolText.Render(symbolToShow);
				// Offset 1px left because single letters don't center nicely
				symbolText.transform.localPosition = new Vector3(symbolText.displayedTextString.Length == 1 ? -1f / 16f : 0f, symbolText.transform.localPosition.y, symbolText.transform.localPosition.z);
				
				Icon = new BasicSlotIcon();
			}
		}

		public override void UpdateVisuals() {
			if (Icon.ContainedObject.objectID == ObjectID.None)
				return;
			
			base.UpdateVisuals();
		}

		protected override void LateUpdate() {
			base.LateUpdate();

			if (optionalToggledBorder != null) {
				if (_optionalPrimaryCategory != null)
					optionalToggledBorder.gameObject.SetActive(objectListView.CurrentCategoryFilterPrimaryCategory == _index);
				
				if (_optionalSecondaryCategory != null)
					optionalToggledBorder.gameObject.SetActive(objectListView.CurrentCategoryFilterSecondaryCategory == _index);
			}
		}

		public override void OnLeftClicked(bool mod1, bool mod2) {
			base.OnLeftClicked(mod1, mod2);
			
			if (_optionalPrimaryCategory != null)
				objectListView.TogglePrimaryCategoryFilter(_index);
			
			if (_optionalSecondaryCategory != null)
				objectListView.ToggleSecondaryCategoryFilter(_index);

			ItemBrowserSounds.PlayChangeTabOrCategory(this);
		}

		public override TextAndFormatFields GetHoverTitle() {
			if (_optionalPrimaryCategory != null) {
				return new TextAndFormatFields {
					text = _optionalPrimaryCategory.Name,
					formatFields = _optionalPrimaryCategory.NameFormatFields,
					dontLocalizeFormatFields = !_optionalPrimaryCategory.LocalizeNameFormatFields
				};
			}

			if (_optionalSecondaryCategory != null) {
				return new TextAndFormatFields {
					text = _optionalSecondaryCategory.Name,
					formatFields = _optionalSecondaryCategory.NameFormatFields,
					dontLocalizeFormatFields = !_optionalSecondaryCategory.LocalizeNameFormatFields
				};
			}

			return base.GetHoverTitle();
		}

		public override List<TextAndFormatFields> GetHoverDescription() {
			return new List<TextAndFormatFields>();
		}
	}
}