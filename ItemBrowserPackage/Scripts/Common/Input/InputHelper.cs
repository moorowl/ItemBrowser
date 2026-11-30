using HarmonyLib;
using ItemBrowser.Common.Api;
using ItemBrowser.Common.Options;
using ItemBrowser.Common.UserInterface.Browser;
using PlayerState;
using Rewired;
using UnityEngine;

// ReSharper disable InconsistentNaming

namespace ItemBrowser.Common.Input {
	[HarmonyPatch]
	internal static class InputHelper {
		private const PlayerInput.InputType ToggleBrowserInput = (PlayerInput.InputType) 39000;
		private const PlayerInput.InputType ShowSourcesInput = (PlayerInput.InputType) 39001;
		private const PlayerInput.InputType ShowUsagesInput = (PlayerInput.InputType) 39002;
		private const PlayerInput.InputType SpawnItemInput = (PlayerInput.InputType) 39004;
		private const PlayerInput.InputType ShowTechnicalInfoInput = (PlayerInput.InputType) 39006;

		public static bool IsShowTechnicalInfoHeld => OptionsManager.Instance.AlwaysShowTechnicalInfo || Manager.input.singleplayerInputModule.IsButtonCurrentlyDown(ShowTechnicalInfoInput);
		public static bool IsSpawnItemPressed => Manager.input.singleplayerInputModule.WasButtonPressedDownThisFrame(SpawnItemInput);
		public static bool IsPickUpTenHeld => Manager.input.singleplayerInputModule.IsButtonCurrentlyDown(PlayerInput.InputType.PICK_UP_10);
		public static bool IsPickUpStackHeld => Manager.input.singleplayerInputModule.IsButtonCurrentlyDown(PlayerInput.InputType.PICK_UP_HALF);
		public static bool IsToggleFavoritePressed => Manager.input.singleplayerInputModule.WasButtonPressedDownThisFrame(PlayerInput.InputType.LOCKING_TOGGLE);
		public static bool IsCopyPressed => UnityEngine.Input.GetKey(KeyCode.LeftControl) && UnityEngine.Input.GetKeyDown(KeyCode.C);
		public static bool IsCompareHeld => Manager.input.singleplayerInputModule.IsButtonCurrentlyDown(PlayerInput.InputType.COMPARE);
		public static bool IsPreviewPreviousLevelHeld => UnityEngine.Input.GetKeyDown(KeyCode.LeftBracket);
		public static bool IsPreviewNextLevelHeld => UnityEngine.Input.GetKeyDown(KeyCode.RightBracket);
		
		private static bool IsBrowserRelatedInputsDisabled {
			get {
				var player = Manager.main.player;
				return player == null 
				      || ItemBrowserAPI.ItemBrowserUI == null
                      || Time.timeScale == 0f
                      || player.guestMode
                      || player.instrumentHandler.IsPlayingInstrument
                      || EntityUtility.GetComponentData<PlayerStateCD>(player.entity, player.world).isStateLocked
                      || !Manager.main.currentSceneHandler.isSceneHandlerReady
				      || Manager.menu.quantumConsole != null && Manager.menu.quantumConsole.IsActive;
			}
		}
		
		[HarmonyPatch(typeof(InputManager), "LateUpdate")]
		[HarmonyPostfix]
		public static void HandleBrowserRelatedInputs(InputManager __instance) {
			if (IsBrowserRelatedInputsDisabled)
				return;
			
			var input = Manager.input.singleplayerInputModule;
			if (input.WasButtonPressedDownThisFrame(ToggleBrowserInput))
				ItemBrowserAPI.ItemBrowserUI.IsShowing = !ItemBrowserAPI.ItemBrowserUI.IsShowing;

			if (Manager.ui.currentSelectedUIElement is SlotUIBase slot) {
				var containedObjectData = slot.GetContainedObject().objectData;
				if (containedObjectData.objectID != ObjectID.None) {
					if (input.WasButtonPressedDownThisFrame(ShowSourcesInput) && !ItemBrowserAPI.ItemBrowserUI.ShowDetails(containedObjectData, DetailsTab.Sources))
						ItemBrowserSounds.PlayError();

					if (input.WasButtonPressedDownThisFrame(ShowUsagesInput) && !ItemBrowserAPI.ItemBrowserUI.ShowDetails(containedObjectData, DetailsTab.Usages))
						ItemBrowserSounds.PlayError();
				}
			}
		}
		
		[HarmonyPatch(typeof(InputManager), "Init")]
		[HarmonyPrefix]
		public static void InjectCustomKeybinds(InputManager __instance) {
			var inputManagerBase = Resources.Load<InputManager_Base>("Rewired Input Manager");
			var userData = inputManagerBase.userData;
			
			const int gameplayCategoryId = 17;
			const int gameplayInputCategoryId = 13;
			
			InputAdder.AddKeybind(userData, new InputAdder.KeybindConfiguration((int) ToggleBrowserInput, gameplayCategoryId, gameplayInputCategoryId) {
				Name = "ItemBrowser-ToggleBrowser",
				KeyboardKey = KeyboardKeyCode.Z
			});
			InputAdder.AddKeybind(userData, new InputAdder.KeybindConfiguration((int) ShowSourcesInput, gameplayCategoryId, gameplayInputCategoryId) {
				Name = "ItemBrowser-ShowSources",
				KeyboardKey = KeyboardKeyCode.O
			});
			InputAdder.AddKeybind(userData, new InputAdder.KeybindConfiguration((int) ShowUsagesInput, gameplayCategoryId, gameplayInputCategoryId) {
				Name = "ItemBrowser-ShowUsages",
				KeyboardKey = KeyboardKeyCode.U
			});
			InputAdder.AddKeybind(userData, new InputAdder.KeybindConfiguration((int) SpawnItemInput, gameplayCategoryId, gameplayInputCategoryId) {
				Name = "ItemBrowser-SpawnItem",
				MouseElementId = 5,
				JoystickElementId = 15
			});
			InputAdder.AddKeybind(userData, new InputAdder.KeybindConfiguration((int) ShowTechnicalInfoInput, gameplayCategoryId, gameplayInputCategoryId) {
				Name = "ItemBrowser-ShowTechnicalInfo",
				KeyboardKey = KeyboardKeyCode.LeftAlt,
				JoystickElementId = 14
			});
		}
	}
}