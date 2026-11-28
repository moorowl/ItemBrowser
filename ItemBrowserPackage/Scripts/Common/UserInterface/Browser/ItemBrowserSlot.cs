using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using ItemBrowser.Common.Api;
using ItemBrowser.Common.Api.Entries;
using ItemBrowser.Common.Input;
using ItemBrowser.Common.Options;
using ItemBrowser.Common.UserInterface.SlotIcons;
using ItemBrowser.Utilities;
using ItemBrowser.Utilities.DataStructures;
using Pug.UnityExtensions;
using PugMod;
using UnityEngine;
// ReSharper disable InconsistentNaming

namespace ItemBrowser.Common.UserInterface.Browser {
	[HarmonyPatch]
	public class ItemBrowserSlot : SlotUIBase, IScrollItem {
		private static SlotIcon EmptyIcon => new BasicSlotIcon(new ObjectDataCD());
		
		public ColorReplacer colorReplacer;
		public Sprite[] rarityBorders;
		public GameObject favoritedBorder;
		public SpriteRenderer missingIcon;
		public bool preferSmallIcons;
		public bool linksSource;
		public bool linksUsage;
		public bool showAmountInTitle;
		public bool alwaysShowAmount;
		public bool alwaysDiscovered;

		private SlotIcon _icon = EmptyIcon;
		public SlotIcon Icon {
			get => _icon;
			set {
				_icon = value ?? EmptyIcon;
				UpdateVisuals();
			}
		}
		
		public bool IsSelected => hoverBorder.gameObject.activeSelf;
		public bool IsFavorited => OptionsManager.Instance.HasTag(FavoritedKey, ObjectTagType.Favorited);
		public bool CanBeFavorited => FavoritedKey.objectID != ObjectID.None && HasBeenDiscovered && !HasBeenDiscoveredTemporarily;
		public bool HasBeenDiscovered => alwaysDiscovered || _icon.HasBeenDiscovered(this, out _);
		public bool HasBeenDiscoveredTemporarily => _icon.HasBeenDiscovered(this, out var temporaryTimeRemaining) && temporaryTimeRemaining > 0f;
		private ObjectDataCD FavoritedKey => new() {
			objectID = Icon.ContainedObject.objectID,
			variation = Icon.ContainedObject.variation
		};

		private float _height;
		private UIScrollWindow _scrollWindow;
		private bool _wasDiscovered;
		
		public override float localScrollPosition => _scrollWindow != null ? -Mathf.Abs(_scrollWindow.scrollingContent.position.y - transform.position.y) + _scrollWindow.scrollingContent.GetChild(0).localPosition.y : 0f;
		private bool ShowHoverWindow => _scrollWindow == null || _scrollWindow.IsShowingPosition(localScrollPosition);
		public override bool isVisibleOnScreen => ShowHoverWindow && base.isVisibleOnScreen;
		public override UIScrollWindow uiScrollWindow => _scrollWindow;
		
		public static bool CanCheatInObjects => ClientWorldStateSystem.IsCreativeMode || (OptionsManager.Instance.CheatMode && ClientWorldStateSystem.IsAdmin);
		
		protected override void Awake() {
			base.Awake();
			
			_scrollWindow = GetComponentInParent<UIScrollWindow>();
			
			var boxCollider = GetComponent<BoxCollider>();
			if (boxCollider != null)
				_height = boxCollider.size.y;

			icon.sharedMaterial = UserInterfaceUtility.GetSharedUISpriteColorReplaceMaterial();
			UpdateVisuals();
		}

		private void OnEnable() {
			UpdateVisuals();
		}

		public void OnScrollWindowChanged(UIScrollWindow scrollWindow) {
			_scrollWindow = scrollWindow;
		}

		protected override void LateUpdate() {
			base.LateUpdate();

			_icon.Update(this);
			
			if (favoritedBorder != null) {
				UpdateFavoriting();
				favoritedBorder.gameObject.SetActive(IsFavorited);
			}

			var isDiscovered = HasBeenDiscovered;
			if (isDiscovered != _wasDiscovered) {
				UpdateVisuals();
				_wasDiscovered = isDiscovered;
			}

			if (IsSelected) {
				UpdateCheatObjectIn();

				/*if (InputHelper.IsCopyPressed) {
					ItemBrowserAPI.ItemBrowserUI.contextView.ShowWithOptions(new List<ContextOption> {
						new("Name", () => { }),
						new("Description", () => { }),
						new("Internal index", () => { }),
						new("Internal name", () => { }),
						new("Authoring prefab", () => { }),
						new("Graphical prefab", () => { }),
					});
				}*/
				
				var containedObjectData = Icon.ContainedObject.objectData;
				if (isDiscovered) {
					if (containedObjectData.objectID != ObjectID.None) {
						var hasSources = ItemBrowserAPI.ObjectEntryRegistry.GetAllEntries(ObjectEntryType.Source, containedObjectData).Any();
						var hasUsages = ItemBrowserAPI.ObjectEntryRegistry.GetAllEntries(ObjectEntryType.Usage, containedObjectData).Any();
				
						if (linksSource && hasSources)
							TryShowButtonHint(ButtonHint.ViewSource);

						if (linksUsage && hasUsages) {
							if (!hasSources && !UserInterfaceUtility.IsUsingMouseAndKeyboard)
								TryShowButtonHint(ButtonHint.ViewUsagePrimary);

							TryShowButtonHint(ButtonHint.ViewUsageSecondary);
						}

						if (CanCheatInObjects)
							TryShowButtonHint(ButtonHint.Give, GetAmountToPickUp(containedObjectData));

						if (CanBeFavorited)
							TryShowButtonHint(IsFavorited ? ButtonHint.RemoveFavorite : ButtonHint.AddFavorite);	
					}
				} else {
					TryShowButtonHint(ButtonHint.DiscoverTemporarily);
				}
			}
		}

		private void UpdateFavoriting() {
			if (IsSelected && CanBeFavorited && InputHelper.IsToggleFavoritePressed) {
				/*ItemBrowserAPI.ItemBrowserUI.contextView.ShowWithOptions(new List<ContextOption> {
					new("Add to: Favorites", () => {
						if (IsFavorited) {
							ItemBrowserSounds.PlayUnfavorited(this);
							OptionsManager.Instance.RemoveTag(FavoritedKey, ObjectTagType.Favorited);
						} else {
							ItemBrowserSounds.PlayFavorited(this);
							OptionsManager.Instance.AddTag(FavoritedKey, ObjectTagType.Favorited);
						}
					}),
					new("Add to: Collected", () => { })
				});*/
				if (IsFavorited) {
					ItemBrowserSounds.PlayUnfavorited(this);
					OptionsManager.Instance.RemoveTag(FavoritedKey, ObjectTagType.Favorited);
				} else {
					ItemBrowserSounds.PlayFavorited(this);
					OptionsManager.Instance.AddTag(FavoritedKey, ObjectTagType.Favorited);
				}
			}
		}

		private void UpdateCheatObjectIn() {
			var containedObjectData = _icon.ContainedObject.objectData;
			if (containedObjectData.objectID == ObjectID.None || !InputHelper.IsSpawnItemPressed || !CanCheatInObjects)
				return;

			var player = Manager.main.player;
			player.playerCommandSystem.CreateAndDropEntity(containedObjectData.objectID, player.WorldPosition, GetAmountToPickUp(containedObjectData), player.entity, containedObjectData.variation);
			ItemBrowserSounds.PlayAddObjectToInventory(this);
			PlayBumpAnimation();
		}

		protected void PlayBumpAnimation() {
			Manager.main.StartCoroutine(PlayBumpAnimationWhenShowing());
		}

		private IEnumerator PlayBumpAnimationWhenShowing() {
			yield return new WaitUntil(() => gameObject.activeInHierarchy);
			SetAnimationTrigger(AnimID.scaleUp);
		}
		
		protected void TryShowButtonHint(ButtonHint hint, params object[] formatFields) {
			if (IsSelected)
				ItemBrowserAPI.ItemBrowserUI.ShowButtonHint(hint, formatFields);
		}
		
		public override void OnSelected() {
			_scrollWindow?.MoveScrollToIncludePosition(localScrollPosition, _height * 1.25f);
			OnSelectSlot();
		}

		public override void OnDeselected(bool playEffect = true) {
			OnDeselectSlot();
		}

		public override void OnLeftClicked(bool mod1, bool mod2) {
			base.OnLeftClicked(mod1, mod2);

			if (!HasBeenDiscovered) {
				SetDiscoveredTemporarily();
				return;
			}

			if (linksSource && !(_icon.ShowDetails(this, DetailsTab.Sources) || (!UserInterfaceUtility.IsUsingMouseAndKeyboard && _icon.ShowDetails(this, DetailsTab.Usages))))
				ItemBrowserSounds.PlayError();
		}

		public override void OnRightClicked(bool mod1, bool mod2) {
			base.OnRightClicked(mod1, mod2);

			if (!HasBeenDiscovered) {
				SetDiscoveredTemporarily();
				return;
			}

			if (linksUsage && !_icon.ShowDetails(this, DetailsTab.Usages))
				ItemBrowserSounds.PlayError();
		}

		private void SetDiscoveredTemporarily() {
			_icon.SetTemporarilyDiscovered(this, 15f);
		}

		public override TextAndFormatFields GetHoverTitle() {
			var title = _icon.GetHoverTitle(this);
			var visualObject = _icon.VisualObject;
			var amount = _icon.Amount;

			if (visualObject.objectID != ObjectID.None && HasBeenDiscovered && showAmountInTitle && (amount.Max > 1 || alwaysShowAmount)) {
				title = new TextAndFormatFields {
					text = "ItemBrowser-General/NameAndAmountFormat",
					formatFields = new[] {
						title.dontLocalize ? title.text : API.Localization.GetLocalizedTerm(title.text) ?? title.text,
						amount.Min != amount.Max ? $"{amount.Min}-{amount.Max}" : amount.Min.ToString()
					},
					dontLocalizeFormatFields = true,
					color = title.color
				};
			}

			return title;
		}
		
		public override List<TextAndFormatFields> GetHoverDescription() {
			var lines = _icon.GetHoverDescription(this) ?? new List<TextAndFormatFields>();

			if (!HasBeenDiscovered)
				return lines;

			var containedObjectData = _icon.ContainedObject.objectData;
			if (containedObjectData.objectID != ObjectID.None) {
				if (IsFavorited) {
					lines.Add(new TextAndFormatFields {
						text = "ItemBrowser-General/Favorited",
						color = Color.yellow
					});
				}
			}
			
			if (_icon.HasBeenDiscovered(this, out var temporaryTimeRemaining) && temporaryTimeRemaining > 0f) {
				if (temporaryTimeRemaining <= 99f) {
					lines.Add(new TextAndFormatFields {
						text = "ItemBrowser-General/DiscoveredTemporarilySeconds",
						formatFields = new[] {
							Mathf.CeilToInt(temporaryTimeRemaining).ToString()
						},
						dontLocalizeFormatFields = true,
						color = ItemBrowserAPI.ItemBrowserUI.GetTemporarilyDiscoveredColor()
					});
				} else {
					lines.Add(new TextAndFormatFields {
						text = "ItemBrowser-General/DiscoveredTemporarily",
						color = ItemBrowserAPI.ItemBrowserUI.GetTemporarilyDiscoveredColor()
					});
				}
			}
			
			return lines;
		}
		
		public override List<TextAndFormatFields> GetHoverStats(bool previewReinforced) {
			return _icon.GetHoverStats(this, previewReinforced);
		}
		
		public override bool GetDurabilityOrFullnessOrXp(out int durability, out int maxDurability, out AmountType amountType) {
			durability = 0;
			maxDurability = 0;
			amountType = AmountType.Durability;
			
			var slotObject = GetSlotObject();
			if (slotObject.objectID == ObjectID.None)
				return false;

			if (PugDatabase.HasComponent<DurabilityCD>(slotObject.objectData)) {
				maxDurability = PugDatabase.GetComponent<DurabilityCD>(slotObject.objectData).maxDurability;
				durability = maxDurability;
				return true;
			}
			
			if (PugDatabase.HasComponent<FullnessCD>(slotObject.objectData)) {
				amountType = AmountType.Fullness;
				maxDurability = PugDatabase.GetComponent<FullnessCD>(slotObject.objectData).maxFullness;
				durability = maxDurability;
				return true;
			}
			
			if (PugDatabase.HasComponent<PetCD>(slotObject.objectData)) {
				if (PetExtensions.IsAtMaxLevel(slotObject.amount))
					return false;

				amountType = AmountType.Experience;
				maxDurability = PetExtensions.GetTotalXpNeededToLevelUp(slotObject.amount);
				durability = 0;
				return true;
			}
			
			return false;
		}
		
		public override HoverWindowAlignment GetHoverWindowAlignment() {
			return UserInterfaceUtility.IsUsingMouseAndKeyboard ? HoverWindowAlignment.BOTTOM_RIGHT_OF_CURSOR : HoverWindowAlignment.BOTTOM_RIGHT_OF_SCREEN;
		}

		protected override ContainedObjectsBuffer GetSlotObject() {
			if (IsSelected && InputHelper.IsShowTechnicalInfoHeld)
				return default;
			
			return HasBeenDiscovered ? _icon.ContainedObject : default;
		}
		
		public override UIelement GetAdjacentUIElement(Direction.Id dir, Vector3 currentPosition) {
			return SnapPoint.TryFindNextSnapPoint(this, dir)?.AttachedElement;
		}

		public virtual void UpdateVisuals() {
			if (background != null && rarityBorders is { Length: > 0 })
				background.sprite = rarityBorders[0];

			if (favoritedBorder != null)
				favoritedBorder.gameObject.SetActive(IsFavorited);

			var visualObject = Icon.VisualObject;
			RenderAmountNumberRange(Icon.Amount);

			icon.color = Color.white;
			icon.transform.localScale = Vector3.one;
			colorReplacer.UpdateColorReplacerFromObjectData(visualObject);
			Manager.ui.ApplyAnyIconGradientMap(visualObject, icon);
			
			SetMissingIcon(false);
			
			if (visualObject.objectID == ObjectID.None) {
				SetEmptyIcon();
				return;
			}

			if (!PugDatabase.TryGetObjectInfo(visualObject.objectID, out var objectInfo, visualObject.variation)) {
				SetMissingIcon(true);
				return;
			}
			
			var rarityIndex = (int) objectInfo.rarity;
			if (background != null && rarityIndex >= 0 && rarityIndex < rarityBorders.Length)
				background.sprite = rarityBorders[rarityIndex];

			if (ShouldIconBeHidden())
				icon.color = new Color(0f, 0f, 0f, 0.55f);

			var iconToUse = ObjectUtility.GetIcon(visualObject.objectData, preferSmallIcons);
			if (iconToUse == null) {
				SetMissingIcon(true);
				return;
			}

			icon.sprite = iconToUse;
			UserInterfaceUtility.ApplyObjectIconTransform(icon, objectInfo, 1f);
			colorReplacer.UpdateColorReplacerFromObjectData(visualObject);
			Manager.ui.ApplyAnyIconGradientMap(visualObject, icon);
			UserInterfaceUtility.ApplyPetGradientMapBasedOnVariation(visualObject, icon);
		}
		
		private void SetMissingIcon(bool isVisible) {
			if (missingIcon != null)
				missingIcon.gameObject.SetActive(isVisible);
			icon.gameObject.SetActive(!isVisible);
		}
		
		private bool RenderAmountNumberRange((int Min, int Max) amount) {
			if (amountNumber == null)
				return false;
			
			if ((amount.Max > 1 || alwaysShowAmount) && HasBeenDiscovered) {
				var text = UserInterfaceUtility.FormatRange(amount);
				
				amountNumber.gameObject.SetActive(true);
				amountNumber.Render(text);
				if (amountNumberShadow != null) {
					amountNumberShadow.gameObject.SetActive(true);
					amountNumberShadow.Render(text);
				}

				return true;
			}
			
			amountNumber.gameObject.SetActive(false);
			if (amountNumberShadow != null)
				amountNumberShadow.gameObject.SetActive(false);
			
			return false;
		}

		protected virtual bool ShouldIconBeHidden() {
			return !HasBeenDiscovered;
		}

		private static int GetAmountToPickUp(ObjectDataCD objectData) {
			var isStackable = PugDatabase.GetObjectInfo(objectData.objectID, objectData.variation) is {
				isStackable: true
			};

			if (isStackable && InputHelper.IsPickUpStackHeld)
				return Constants.inventoryMaxAmountPerSlot;

			if (isStackable && InputHelper.IsPickUpTenHeld)
				return 10;

			return 1;
		}

		private static readonly MemberInfo MiRenderCompareToolTip = typeof(UIMouse).GetMembersChecked().First(x => x.GetNameChecked() == "RenderCompareToolTip");
		
		[HarmonyPatch(typeof(UIMouse), "LateUpdate")]
		[HarmonyPostfix]
		private static void HandleItemComparisonManually(UIMouse __instance) {
			if (!__instance.pointer.gameObject.activeInHierarchy || Manager.ui.currentSelectedUIElement is not ItemBrowserSlot slot || !InputHelper.IsCompareHeld)
				return;
			
			var containedObjectData = slot.Icon.ContainedObject.objectData;
			if (containedObjectData.objectID == ObjectID.None)
				return;
			
			__instance.slotCompareTooltip.gameObject.SetActive((bool) API.Reflection.Invoke(MiRenderCompareToolTip, __instance));;
		}
	}
}