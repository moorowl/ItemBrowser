using System.Linq;
using ItemBrowser.Utilities;
using ItemBrowser.Common.Api;
using ItemBrowser.Common.Options;
using ItemBrowser.Content.VanillaData;
using PinyinNet;
using PugMod;
using UnityEngine;
using Logger = ItemBrowser.Logger;
using Object = UnityEngine.Object;

// ReSharper disable InconsistentNaming

public class Main : IMod {
	public static string Version { get; private set; }
	public static string InternalName { get; private set; }
	public static string DisplayName { get; private set; }

	internal static AssetBundle AssetBundle { get; private set; }
	
	public void EarlyInit() {
		var loadedMod = API.ModLoader.LoadedMods.First(modInfo => modInfo.Handlers.Contains(this));
		var loadedModMetadata = loadedMod.Metadata;
		
		Version = loadedModMetadata.version;
		InternalName = loadedModMetadata.name;
		DisplayName = loadedModMetadata.displayName;
		if (string.IsNullOrWhiteSpace(DisplayName)) DisplayName = InternalName;

		AssetBundle = loadedMod.AssetBundles[0];
		
		Logger.LogInfo($"Mod version: {Version}");
	}

	public void Init() {
		OptionsManager.Instance.Init();
		PinyinConvert.Load();

		ItemBrowserAPI.AddPlugin(new VanillaPlugin(), this);

		ModUtility.Bake();
	}

	public void Shutdown() { }

	public void Update() {
		OptionsManager.Instance.Update();
	}

	public void ModObjectLoaded(Object obj) { }
}