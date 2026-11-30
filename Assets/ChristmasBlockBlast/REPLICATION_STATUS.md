# Christmas replica evidence and acceptance

Status: PARTIAL — native playable scene implemented and verified in Unity. No pixel-perfect or WebGL/Luna release claim.

## Effects correction following reference screenshots

Confirmed against reference bundle `Xe.showPreview/buildCellSSkins`, `ce` (clear hint), `se` (guide), `Xe.clearFullLines/playComboEffect`, and the existing Spine renderer source:

- Removed the per-cell FlowLight substitution. Preview now replaces visible cells with **S[x] for a full row, S[y] for a full column**, with rows taking precedence at intersections. Newly previewed cells retain alpha .5; the drag proxy uses the same coordinate skin. Moving out restores the actual board sprites/items without changing the model.
- `BoardOutlineGeometry.cs` ports grid boundary midpoints, mask edge cancellation, connected loops, offsets and rounded corners. `ClearHintGraphic.cs` draws the combined clear region with the source 4px pink/2px white outline, 700ms breath, 850ms/18px outward halo, and 36 source-parameter particles. Internal cell borders are excluded.
- `GuideOutlineGraphic.cs` restores the independent 5px black base/white moving dash target, ~24px period and 60px/s travel, with the source rounded target shape. A translucent tutorial piece now accompanies the hand.
- `VFXController.PlayCombo` composes original Spine + `combo_txt_material_4054` + individual original 150×150 numeric atlas frames, with the source 300ms entrance, 550ms hold and 300ms exit. Both original row/column diffusion animations are now triggered. All-clear follows the original special animation and subsequent 630ms fill/clear transition instead of overlapping generic praise.
- **Fixed a 100× Spine rendering bug**: all four imported SkeletonDataAssets now use scale **0.01**, because `SkeletonGraphic` multiplies vertices by `Canvas.referencePixelsPerUnit` (100), confirmed at `Assets/Spine/Runtime/spine-unity/Components/SkeletonGraphic.cs:606`. Builder defaults now match. Original PNG/atlas/skel bytes are unchanged.
- **Fixed Spine alpha interpretation**: the extracted PNGs contain straight RGB at partial alpha (for example, RGB components exceed alpha in the word atlas). The five generated Spine materials now enable `_STRAIGHT_ALPHA_INPUT`, as required by the existing Spine shader. This removes colored texture rectangles, dirty edges and excessive opaque glow without changing the original PNG data.

Verification: **14/14 passed**, including a Play Mode rendering-size assertion, coordinate-gradient preview, connected cross outline, separated row outlines, cancellation restoration, guide and Combo artwork. Seven timed visual captures are produced by the Editor-only `ChristmasEffectsCapture` through actual pointer event handlers and the real placement flow. Review files are in `deliverables/christmas-reference/effects-review/`; the controlled fixture resets the game after capturing and never writes its board into the scene or config. `effects-tests-final.json` contains the latest test result.

Scope: only this isolated scene's presentation code and its four generated Spine data assets are changed. No external JSON rules, existing scene files, shared runtime or publishing settings are changed. No new third-party package or replacement art is introduced. Frame-exact comparison and WebGL/Luna acceptance remain unrun.

Workspace note from this effects pass: a transient `luna.json` diff (`applicationID: 35874 → 0`) appeared while the Editor was running. No task command writes that field. At the final check after restoring the test settings, that diff had disappeared and the file again matched HEAD (`35874`); no direct edit or reset of the applicationID was performed. Its transient origin has not been established.

## Final verification, 2026-11-30

- Branch: `feature/christmas-blockblast-replica`. No commit or push.
- Scene: `Assets/Scenes/ChristmasBlockBlast.unity`; reusable root: `Prefabs/ChristmasBlockBlast.prefab`.
- Inspector: select `Config/ChristmasBlockBlastConfig.asset`. Set `First Target Required Count`, `Second Target Required Count`, and `Success Logo`. Defaults are 15/15; minimum is 1. Success has no reference-brand fallback when the logo is unassigned.
- Initial native suite: **11/11 passed**, including 3 Editor-hosted coroutine tests that enter and exit actual Play Mode. The later effects suite above supersedes this count. They exercise the real `PieceDragController` through EventSystem pointer handlers, invalid return, valid placement, row/column intersection, unique item collection, win, no-move loss, actual TRY AGAIN button, configuration reread, and layout changes without model loss. These are not a separate PlayMode-assembly test run or physical-device touch tests.
- External preview regression: 24/25 passed. `MechanicNormalVisual_UsesPaletteColorInsteadOfRegistryVisualIdColor` fails independently with expected green `(0,1,0)` versus authored `(0.2,0.78,0.3)`. Existing source/assets were not changed to force this test to pass. Version 1/5/999/missing and isCheckDie coverage ran in that suite.
- All four Spine skeletons parse using the existing 3.8 runtime. All three native shader ports compile. The preview now uses native contour geometry as the reference does; the earlier FlowLight substitution was removed. Dissolve/RippleDissolve source helpers have no gameplay call sites in the reference bundle, so no new gameplay use is invented.
- 51 PNGs have metadata/GUIDs; all 24 original URL_MAP files retain identical bytes. Sprite, MP3, Spine and shader dependencies are serialized in `Config/OriginalAssets.asset`. See `deliverables/christmas-reference/asset-audit.json` and `unity-dependencies.json`.
- Final screenshots: `deliverables/christmas-reference/portrait-checked.png` (400×719) and `landscape-checked.png` (1000×629). Actual Simulator was also rotated to 2778×1284 and returned to portrait. Board state remained at 16 occupied cells across resize checks. No new Console errors at final inspection.
- Both original scene files and `luna.json` match HEAD ignoring line endings. The user-added MCP package registration is preserved. The test runner's temporary PlayerSettings.runInBackground change is restored to false.

## Remaining differences and unrun acceptance

- Own success brand is intentionally unassigned because its correct identity was not confirmed. Assign the `Success Logo` field to complete brand acceptance.
- Exact font metrics, stroke/shadow, contour antialiasing, Combo clock details and animation timing have not been established as pixel-identical. Native uGUI text uses the built-in font; embedded numeric artwork is original. The corrected contour, guide, Combo and all-clear effects follow the extracted source, but still require frame-for-frame comparison before claiming 1:1.
- The source prefab hides ScoreBox/HighestScore, while the task asks to show both. The replica shows both, and adjusts their placement and the landscape left column to keep them readable. This is a known visual difference from the raw prefab.
- The native 44-shape generator ports the hole-rescue/slot/clear-bias rules and original item distribution. Random streams are not bit-for-bit identical between JavaScript and C#.
- No HTML was opened in a browser. Consequently there is no screenshot-diff comparison against a running reference or audio capture comparison. Audio files and source volumes were preserved, but hardware listening/touch acceptance was not performed.
- No WebGL/Luna build or middle-platform end-to-end run was performed: the task expressly prohibits HTML export, and existing publishing settings were preserved. New scene is not added to existing build settings. Do not label this a completed publishing migration.

## Scope and player flow

Open `Assets/Scenes/ChristmasBlockBlast.unity`, see the original opening board and two distinct random item targets, drag one of three tray pieces onto the 8×8 board, clear rows/columns, collect only cleared items, complete both targets or run out of moves, and restart. Support portrait/landscape without changing model state. Success brand is an Inspector reference; target counts default to 15 each and clamp to 1.

The user explicitly requests an isolated native scene. The original scenes and existing external JSON preview pipeline are outside this change. No build settings, renderer, original configs or analytics integration are to be changed. The HTML is reference data; its SDK calls are not executed or ported.

## Confirmed paths and reuse decisions

| Entry/resource | Real path / source identity | Assessment |
|---|---|---|
| Original scenes | `Assets/Scenes/1004.unity`, `1014.unity` | 已存在可复用; preserved, not used as the new scene |
| Unity version | `ProjectSettings/ProjectVersion.txt`: 2022.3.62f2 | 已存在可复用 |
| Built-in renderer | `ProjectSettings/GraphicsSettings.asset`: pipeline fileID 0 | 已存在可复用 |
| Spine runtime | `Assets/Spine/version.txt`: 3.8.xx, package 2021-11-10 | 已存在可复用 |
| uGUI, input | `Packages/manifest.json`, `UnityEngine.EventSystems.StandaloneInputModule` | 已存在可复用 |
| Unity MCP | Existing local server `http://127.0.0.1:8080/mcp`, pinned instance `puzzleTemplete@53e463930b02fadc` | 已存在可复用; restored by user during task |
| Reference rules | `deliverables/christmas-reference/SCRIPT_DATA/js/bundle.js`, B/F/oe/Xe/he | 已存在可复用 as evidence; native port required |
| Reference layout | `deliverables/christmas-reference/TEXT_DATA/resources/prefab/game/BlockBlast.lh`, `prefab/ui/UI_Base.lh` | 已存在可复用 as evidence |
| Artwork and audio | `Assets/ChristmasBlockBlast/Art`, `Audio`; embedded URL_MAP | 需要新建 Unity imports; byte-preserving originals plus atlas reconstruction |
| Atlas slice map | `Art/Atlas_base.atlas.txt`, 41 frames | 已存在可复用; retain frame/sourceSize/spriteSourceSize offsets |
| Spine animations | `Animations/*`, embedded BIN_DATA/TEXT_DATA/URL_MAP | 已存在可复用; 4 skeletons to validate at import |
| Laya shaders | `Materials/*.shader.txt` | 存在但不足; source preserved, native equivalents require separate verification |
| Own success logo | Existing icon files have no confirmed brand consumer | 未知; explicit `ChristmasBlockBlastConfig.SuccessLogo` reference, no invented brand |
| New config | `Config/ChristmasBlockBlastConfig.asset`, fields `FirstTargetRequiredCount`, `SecondTargetRequiredCount`, `SuccessLogo` | 需要新建 |
| Native model | `Scripts/BoardController.cs`, `ShapeLibrary.cs`, `PieceGenerator.cs`, `CollectTargetController.cs` | 需要新建; no original runtime edits |
| Native view/input | `Scripts/GameFlowController.cs`, `GameUIController.cs`, `PieceDragController.cs`, `ResponsiveLayoutController.cs`, `AudioController.cs`, `VFXController.cs` | 需要新建 |
| Scene/prefab creation | `Editor/ChristmasSceneBuilder.cs`, invoked explicitly through MCP execute_code | 需要新建; refuses existing scene overwrite |
| Luna resource/export scope | Existing `luna.json`; new assets use serialized catalog references outside Resources | 未知 until dedicated export; no existing export settings modified |

## Verified reference behavior

- 44 defined shapes. Normal random pool excludes Single and four L7 shapes; fixed first three trays include L7 and Square4. Do not enable excluded shapes based on the prose list alone.
- Prefill D has 16 cells; all use H index 7 (M8). Board size 660; artwork 79; board stride 78.5; offset (16,15); tray scale .6.
- Eight item identities follow `h.blockIcons` order and the corresponding M1–M8 skin indices. Item chance .5, target-skin bias .7, count weights [3,3,2,2]; guarantee at least one item-bearing piece per tray.
- Placement adds cell count. Clear score is 100 × number of lines, doubled for two or more lines. Intersection cells and their items occur once.
- Combo adds 100 × (clear streak − 2) starting on the third clear. Timeout 10 seconds. Non-clearing placements do not immediately reset it.
- HTML initial highest score is 30,280,000. ScoreBox and HighestScore prefab nodes are marked invisible in the source; visibility parity needs checking against initialization.
- Targets are two distinct shuffled item identities. Reference count is 15. The new config is the only intentional count change.
- Original text fonts are named Arial and ComicSansMS-Bold; only digit textures are embedded, no TTF/OTF. Unity text/font parity is not yet established.

## Acceptance and current limits

Required: Unity compile and Console; model EditMode tests; original Normal/Jewel, version, isCheckDie and fail-closed regression; original scene hashes; actual pointer drag/invalid return/horizontal and vertical clear/cross clear; target progress/win/loss/restart; both orientations and safe areas; original Sprite/Spine/audio reference checks; final end-to-end WebGL/Luna if publishing is later requested.

Do not report model-only checks as PlayMode interaction checks. Do not report imported files as visual parity. Missing/failed verification remains PARTIAL. No original HTML is executed, embedded as WebView, or exported.
