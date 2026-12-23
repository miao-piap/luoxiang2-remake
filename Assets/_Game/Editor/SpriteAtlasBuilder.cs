using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace Luo2.Editor
{
    /// <summary>
    /// v51 (batch 4): sprite atlases for the sprites that actually share
    /// the screen in numbers — UI icons/panels and street props/weapons —
    /// so uGUI/SpriteRenderer batching can merge draw calls.
    ///
    /// Character animation frames are deliberately NOT atlased: each
    /// character shows one frame at a time, different forms/enemies would
    /// need different atlases anyway, and per-form atlases (512px frames,
    /// 22-53 per form) would only add padding pages to resident memory
    /// (all frames are already resident in the single scene; ASTC 6x6
    /// from v50 keeps that bounded). Backgrounds/CG/tachie are single
    /// large images with nothing to batch with.
    ///
    /// Atlases pack at build time (includeInBuild) with the same Android
    /// ASTC 6x6 settings as the source sprites (v50), so packaging does
    /// not regress to uncompressed atlas pages.
    /// </summary>
    public static class SpriteAtlasBuilder
    {
        private const string AtlasDir = "Assets/_Game/Art/Atlases";

        [MenuItem("LuoXiang2/5. Build Sprite Atlases (UI + Props)")]
        public static void BuildAtlases()
        {
            if (!AssetDatabase.IsValidFolder(AtlasDir))
                AssetDatabase.CreateFolder("Assets/_Game/Art", "Atlases");

            var ui = CreateOrUpdate("UIAtlas",
                "Assets/_Game/Art/UI");
            var props = CreateOrUpdate("PropsWeaponsAtlas",
                "Assets/_Game/Art/Props", "Assets/_Game/Art/Weapons");

            AssetDatabase.SaveAssets();
            SpriteAtlasUtility.PackAtlases(
                new[] { ui, props }, EditorUserBuildSettings.activeBuildTarget);
            Debug.Log("[SpriteAtlasBuilder] UI + PropsWeapons atlases built " +
                      "(Android ASTC 6x6, includeInBuild).");
        }

        private static SpriteAtlas CreateOrUpdate(string name, params string[] folders)
        {
            string path = $"{AtlasDir}/{name}.spriteatlas";
            var atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(path);
            bool isNew = atlas == null;
            if (isNew)
                atlas = new SpriteAtlas();

            // Rebuild membership from scratch so removed folders/sprites
            // never linger in the atlas.
            var existing = atlas.GetPackables();
            if (existing != null && existing.Length > 0)
                atlas.Remove(existing);

            foreach (string folder in folders)
            {
                var folderAsset = AssetDatabase.LoadAssetAtPath<Object>(folder);
                if (folderAsset == null)
                {
                    Debug.LogError($"[SpriteAtlasBuilder] Folder not found: {folder}");
                    continue;
                }
                atlas.Add(new[] { folderAsset });
            }

            atlas.SetPackingSettings(new SpriteAtlasPackingSettings
            {
                blockOffset = 1,
                enableRotation = false,
                enableTightPacking = false,
                padding = 4,
            });
            atlas.SetTextureSettings(new SpriteAtlasTextureSettings
            {
                filterMode = FilterMode.Bilinear,
                generateMipMaps = false,
                readable = false,
                sRGB = true,
            });
            atlas.SetPlatformSettings(new TextureImporterPlatformSettings
            {
                name = "Android",
                overridden = true,
                maxTextureSize = 2048,
                format = TextureImporterFormat.ASTC_6x6,
                textureCompression = TextureImporterCompression.Compressed,
            });
            atlas.SetPlatformSettings(new TextureImporterPlatformSettings
            {
                name = "Standalone",
                overridden = true,
                maxTextureSize = 2048,
                format = TextureImporterFormat.DXT5,
                textureCompression = TextureImporterCompression.Compressed,
            });

            if (isNew)
                AssetDatabase.CreateAsset(atlas, path);
            EditorUtility.SetDirty(atlas);
            return atlas;
        }
    }
}
