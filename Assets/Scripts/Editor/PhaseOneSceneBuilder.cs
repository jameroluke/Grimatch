using System;
using Grimatch;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GrimatchEditor
{
    /// <summary>
    /// Rebuilds the Phase 1 data assets, tile prefab, and GameScene wiring.
    /// </summary>
    public static class PhaseOneSceneBuilder
    {
        private const string ScenePath = "Assets/Scenes/GameScene.unity";
        private const string TileArtFolder = "Assets/Art/Tiles";
        private const string TilePrefabFolder = "Assets/Prefabs/Tiles";
        private const string TileDataFolder = "Assets/ScriptableObjects/Tiles";

        [MenuItem("Grimatch/Rebuild Phase 1 Prototype")]
        public static void BuildFromMenu()
        {
            Debug.Log(Build());
        }

        public static string Build()
        {
            EnsureFolder(TileArtFolder);
            EnsureFolder(TilePrefabFolder);
            EnsureFolder(TileDataFolder);

            AnimationClip matchClip = BuildMatchAnimation();
            TileDefinition[] definitions = BuildTileDefinitions(matchClip);
            TileButton tilePrefab = BuildTilePrefab();
            WireGameScene(definitions, tilePrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return "Created five tile definitions, five icons, the tile prefab, and the Phase 1 GameScene setup.";
        }

        private static AnimationClip BuildMatchAnimation()
        {
            string path = $"{TileArtFolder}/TileMatchPulse.anim";
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
            if (clip == null)
            {
                clip = new AnimationClip
                {
                    name = "TileMatchPulse",
                    legacy = true
                };
                AssetDatabase.CreateAsset(clip, path);
            }

            AnimationCurve pulse = new AnimationCurve(
                new Keyframe(0f, 1f),
                new Keyframe(0.08f, 1.12f),
                new Keyframe(0.18f, 1f));
            clip.SetCurve(string.Empty, typeof(Transform), "localScale.x", pulse);
            clip.SetCurve(string.Empty, typeof(Transform), "localScale.y", pulse);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static TileDefinition[] BuildTileDefinitions(AnimationClip matchClip)
        {
            TileCategory[] categories =
            {
                TileCategory.Sword,
                TileCategory.Shield,
                TileCategory.Magic,
                TileCategory.Food,
                TileCategory.Gold
            };
            string[] ids = { "sword", "shield", "magic", "food", "gold" };
            string[] names = { "Sword", "Shield", "Magic", "Food", "Gold" };
            string[] labels = { "SWORD", "SHIELD", "MAGIC", "FOOD", "GOLD" };
            string[] effects =
            {
                "Deals physical damage to the enemy.",
                "Grants armor that absorbs incoming damage.",
                "Deals magical damage to the enemy.",
                "Restores player health.",
                "Collects expedition currency."
            };
            int[,] values = { { 12, 20, 32 }, { 8, 14, 24 }, { 10, 18, 28 }, { 8, 15, 25 }, { 5, 10, 18 } };
            Color[] colors =
            {
                new Color(0.62f, 0.16f, 0.19f, 1f),
                new Color(0.13f, 0.38f, 0.63f, 1f),
                new Color(0.43f, 0.18f, 0.62f, 1f),
                new Color(0.2f, 0.53f, 0.29f, 1f),
                new Color(0.68f, 0.47f, 0.08f, 1f)
            };

            TileDefinition[] definitions = new TileDefinition[categories.Length];
            for (int index = 0; index < categories.Length; index++)
            {
                Sprite icon = BuildIcon($"{TileArtFolder}/{names[index]}Icon.asset", categories[index]);
                string definitionPath = $"{TileDataFolder}/{names[index]}.asset";
                TileDefinition definition = AssetDatabase.LoadAssetAtPath<TileDefinition>(definitionPath);
                if (definition == null)
                {
                    definition = ScriptableObject.CreateInstance<TileDefinition>();
                    definition.name = names[index];
                    AssetDatabase.CreateAsset(definition, definitionPath);
                }

                definition.ConfigurePrototype(
                    ids[index],
                    categories[index],
                    names[index],
                    labels[index],
                    icon,
                    colors[index],
                    matchClip,
                    effects[index],
                    values[index, 0],
                    values[index, 1],
                    values[index, 2]);
                EditorUtility.SetDirty(definition);
                definitions[index] = definition;
            }

            return definitions;
        }

        private static Sprite BuildIcon(string path, TileCategory category)
        {
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (texture == null)
            {
                texture = new Texture2D(64, 64, TextureFormat.RGBA32, false)
                {
                    name = $"{category} Icon Texture",
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp
                };
                AssetDatabase.CreateAsset(texture, path);
            }

            for (int y = 0; y < 64; y++)
            {
                for (int x = 0; x < 64; x++)
                {
                    texture.SetPixel(x, y, ShouldDrawIconPixel(category, x, y) ? Color.white : Color.clear);
                }
            }

            texture.Apply();
            EditorUtility.SetDirty(texture);

            Sprite sprite = null;
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(path);
            for (int index = 0; index < subAssets.Length; index++)
            {
                sprite = subAssets[index] as Sprite;
                if (sprite != null)
                {
                    break;
                }
            }

            if (sprite == null)
            {
                sprite = Sprite.Create(texture, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 64f);
                sprite.name = $"{category} Icon";
                AssetDatabase.AddObjectToAsset(sprite, texture);
            }

            EditorUtility.SetDirty(sprite);
            return sprite;
        }

        private static bool ShouldDrawIconPixel(TileCategory category, int x, int y)
        {
            int dx = x - 32;
            int dy = y - 32;

            switch (category)
            {
                case TileCategory.Sword:
                    return x >= 16 && x <= 49 && Math.Abs(x - y) <= 2
                        || x >= 13 && x <= 28 && Math.Abs(x + y - 43) <= 2
                        || x >= 11 && x <= 19 && y >= 8 && y <= 16;
                case TileCategory.Shield:
                    bool shieldBody = y >= 15 && y <= 52 && Math.Abs(dx) <= (y < 30 ? 20 : 24 - (y - 30) / 2);
                    bool shieldCut = y > 44 && Math.Abs(dx) > 12;
                    return shieldBody && !shieldCut;
                case TileCategory.Magic:
                    return Math.Abs(dx) <= 2 && Math.Abs(dy) <= 23
                        || Math.Abs(dy) <= 2 && Math.Abs(dx) <= 23
                        || Math.Abs(dx - dy) <= 2 && Math.Abs(dx) <= 17
                        || Math.Abs(dx + dy) <= 2 && Math.Abs(dx) <= 17;
                case TileCategory.Food:
                    bool apple = (x - 24) * (x - 24) + (y - 31) * (y - 31) <= 17 * 17
                        || (x - 40) * (x - 40) + (y - 31) * (y - 31) <= 17 * 17;
                    bool stem = x >= 31 && x <= 35 && y >= 45 && y <= 57;
                    bool leaf = x >= 36 && x <= 48 && y >= 48 && y <= 54;
                    return apple || stem || leaf;
                case TileCategory.Gold:
                    int radiusSquared = dx * dx + dy * dy;
                    return radiusSquared <= 24 * 24 && radiusSquared >= 17 * 17
                        || Math.Abs(dx) <= 2 && Math.Abs(dy) <= 14
                        || Math.Abs(dy - 9) <= 2 && Math.Abs(dx) <= 9
                        || Math.Abs(dy + 9) <= 2 && Math.Abs(dx) <= 9;
                default:
                    return false;
            }
        }

        private static TileButton BuildTilePrefab()
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            GameObject tileRoot = new GameObject(
                "Tile",
                typeof(RectTransform),
                typeof(CanvasRenderer),
                typeof(Image),
                typeof(Button),
                typeof(Outline),
                typeof(Animation),
                typeof(TileButton));
            tileRoot.layer = LayerMask.NameToLayer("UI");

            Image background = tileRoot.GetComponent<Image>();
            background.color = Color.white;
            Button button = tileRoot.GetComponent<Button>();
            button.targetGraphic = background;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            ColorBlock colors = button.colors;
            colors.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            colors.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
            colors.disabledColor = new Color(0.38f, 0.38f, 0.38f, 0.65f);
            button.colors = colors;
            tileRoot.GetComponent<Outline>().enabled = false;
            tileRoot.GetComponent<Animation>().playAutomatically = false;

            GameObject iconObject = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconObject.layer = tileRoot.layer;
            iconObject.transform.SetParent(tileRoot.transform, false);
            RectTransform iconRect = iconObject.GetComponent<RectTransform>();
            iconRect.anchorMin = iconRect.anchorMax = iconRect.pivot = new Vector2(0.5f, 0.5f);
            iconRect.anchoredPosition = new Vector2(0f, 10f);
            iconRect.sizeDelta = new Vector2(54f, 54f);
            Image iconImage = iconObject.GetComponent<Image>();
            iconImage.preserveAspect = true;
            iconImage.raycastTarget = false;

            GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            labelObject.layer = tileRoot.layer;
            labelObject.transform.SetParent(tileRoot.transform, false);
            RectTransform labelRect = labelObject.GetComponent<RectTransform>();
            labelRect.anchorMin = labelRect.anchorMax = labelRect.pivot = new Vector2(0.5f, 0.5f);
            labelRect.anchoredPosition = new Vector2(0f, -37f);
            labelRect.sizeDelta = new Vector2(94f, 22f);
            Text label = labelObject.GetComponent<Text>();
            label.font = font;
            label.fontSize = 13;
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = Color.white;
            label.raycastTarget = false;

            string prefabPath = $"{TilePrefabFolder}/Tile.prefab";
            GameObject prefabAsset = PrefabUtility.SaveAsPrefabAsset(tileRoot, prefabPath);
            TileButton prefabComponent = prefabAsset != null ? prefabAsset.GetComponent<TileButton>() : null;
            Object.DestroyImmediate(tileRoot);
            return prefabComponent;
        }

        private static void WireGameScene(TileDefinition[] definitions, TileButton tilePrefab)
        {
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameObject canvasObject = GameObject.Find("Canvas");
            if (canvasObject == null)
            {
                throw new InvalidOperationException("GameScene is missing its Canvas.");
            }

            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Transform existingRoot = canvasObject.transform.Find("Phase One Prototype");
            if (existingRoot != null)
            {
                Object.DestroyImmediate(existingRoot.gameObject);
            }

            GameObject prototypeRoot = new GameObject("Phase One Prototype", typeof(RectTransform), typeof(GrimatchPrototype));
            prototypeRoot.layer = LayerMask.NameToLayer("UI");
            prototypeRoot.transform.SetParent(canvasObject.transform, false);
            RectTransform prototypeRect = prototypeRoot.GetComponent<RectTransform>();
            prototypeRect.anchorMin = Vector2.zero;
            prototypeRect.anchorMax = Vector2.one;
            prototypeRect.offsetMin = Vector2.zero;
            prototypeRect.offsetMax = Vector2.zero;
            prototypeRect.localScale = Vector3.one;

            GrimatchPrototype prototype = prototypeRoot.GetComponent<GrimatchPrototype>();
            SerializedObject serializedPrototype = new SerializedObject(prototype);
            SerializedProperty definitionsProperty = serializedPrototype.FindProperty("tileDefinitions");
            definitionsProperty.arraySize = definitions.Length;
            for (int index = 0; index < definitions.Length; index++)
            {
                definitionsProperty.GetArrayElementAtIndex(index).objectReferenceValue = definitions[index];
            }

            serializedPrototype.FindProperty("tilePrefab").objectReferenceValue = tilePrefab;
            serializedPrototype.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(canvasObject);
            EditorUtility.SetDirty(prototypeRoot);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            int slash = path.LastIndexOf('/');
            string parent = path.Substring(0, slash);
            string name = path.Substring(slash + 1);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, name);
        }
    }
}
