# Lessons

- When assigning a prefab component to a serialized scene field, load the prefab as a `GameObject` and call `GetComponent<T>()`; `AssetDatabase.LoadAssetAtPath<TComponent>()` can return null because the prefab's main asset is the GameObject.
- Verify generated scene references in Play Mode and inspect the Unity Console before treating asset creation as successful. A successful prefab save does not prove the scene reference was assigned.
- When creating and immediately assigning a prefab in one editor operation, use the `GameObject` returned by `PrefabUtility.SaveAsPrefabAsset` instead of reloading the asset before the AssetDatabase has settled.
- Validate Unity UI at the active Game view aspect ratio. For this project, preserve the 16:9 PC layout and provide a complete portrait layout so mobile-shaped views never clip required controls.
- Author gameplay UI objects in Unity scenes or prefabs. Runtime gameplay scripts must reference serialized components and must not build the interface with `new GameObject` or `Instantiate`.
- Use TextMesh Pro components for all project UI text instead of legacy `UnityEngine.UI.Text`.
- Store UI positions, sizes, anchors, and responsive scaling in the Unity scene and layout components. Runtime scripts must not reposition or resize UI RectTransforms.
- A Unity UI `Image` using `Filled` mode needs a source sprite for `fillAmount` to change the rendered mesh. Verify visual output, not only the numeric `fillAmount` property.