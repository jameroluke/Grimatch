# Lessons

- When assigning a prefab component to a serialized scene field, load the prefab as a `GameObject` and call `GetComponent<T>()`; `AssetDatabase.LoadAssetAtPath<TComponent>()` can return null because the prefab's main asset is the GameObject.
- Verify generated scene references in Play Mode and inspect the Unity Console before treating asset creation as successful. A successful prefab save does not prove the scene reference was assigned.
- When creating and immediately assigning a prefab in one editor operation, use the `GameObject` returned by `PrefabUtility.SaveAsPrefabAsset` instead of reloading the asset before the AssetDatabase has settled.
- Treat 9:16 portrait mobile as the primary target for this project. Author and validate the complete gameplay and menu composition at 1080×1920 with mobile-safe touch targets and safe-area margins; landscape is only a fallback and must not drive the main layout.
- Author gameplay UI objects in Unity scenes or prefabs. Runtime gameplay scripts must reference serialized components and must not build the interface with `new GameObject` or `Instantiate`.
- Use TextMesh Pro components for all project UI text instead of legacy `UnityEngine.UI.Text`.
- Store UI positions, sizes, anchors, and responsive scaling in the Unity scene and layout components. Runtime scripts must not reposition or resize UI RectTransforms.
- A Unity UI `Image` using `Filled` mode needs a source sprite for `fillAmount` to change the rendered mesh. Verify visual output, not only the numeric `fillAmount` property.
- When the user supplies a visual reference, translate its palette, line weight, environmental storytelling, and information hierarchy into the game’s actual genre and target orientation. Do not keep a flat prototype-panel style when the requested reference uses illustrated environments and compact translucent HUD elements.
- Keep Grimatch art consistently stylized across the environment, characters, tiles, and interface. Favor expressive silhouettes, simplified painted shapes, and selective texture before importing assets, and check the result at portrait phone scale.
- Center the tile icon and shadow on the visible tile face. Reserve space above and below for badges and captions, then check long HUD strings and simultaneous combat notifications against their rendered bounds.
- Verify the title screen against the Unity product name and current design document. Use Grimatch as the main logo and keep The Last Lantern as its subtitle.
- For browser UI references, carry over the layout and feedback patterns. Verify the focal board, companion panels, and motion on wide and portrait viewports while preserving Grimatch’s art and controls.
- Connect each rewarded ad directly to its promised outcome. Verify that a revive resumes the same expedition and that skipping leaves the defeat screen available.
- Use the requested Shop label consistently in the browser menu, pause menu, dialog title, and expedition message. When the user requests release-style copy, check the Shop, checkout, ad titles, and confirmation messages for test wording.
- Explain survival resources at their HUD meters. Show when they drain, what happens at zero, and how players can refill them.
- Put usable expedition consumables on the game screen. Keep combat items near the board and make recovery supplies accessible during exploration.
- Group healing supplies with Health in every phase. Reserve the board controls for items that target tiles.
