# Gallery

MainMenu uses authored uGUI objects, not a runtime-generated canvas. `GalleryCatalog` contains four point-filtered targets: heart 20×20, penguin 32×32, duck 40×40, reindeer 48×48. Art and source references are committed in `f19eff5`.

`GalleryView` presents the built-in collection and personal imported puzzles, four cards per page. Each puzzle resumes its newest valid session. Completed puzzles open a result view; restarting requires confirmation and creates a separate session without deleting the old one. Main-menu Continue still resumes the latest saved session globally. Personal Continue resumes the newest personal puzzle.

`ProgressRepository.ListSessions` reads existing v2 session headers without a new index or migration. `TryLoadSession` loads an explicit session without changing the Continue pointer. Backup recovery is retained. Importing identical pixels resumes existing progress rather than silently resetting it.

`PuzzleCompletion` counts exact RGB matches in the shared 0–100 scale. Correct black background is excluded from the denominator, so an untouched black canvas gets no free progress. Incorrectly painted black pixels prevent completion.

UI labels use the existing RU/EN localization tables. Modals block the buttons below them. Preview textures are capped at 128 pixels per axis and released when the gallery closes or pages change.

## Verification

- EditMode suite: 51 tests, including independent progress, backup recovery, restart preservation, invalid IDs and completion rules.
- `AgentScripts/VerifyGallery.cs`, entry `VerifyGallery.Run`: MainMenu Play Mode checks completed results, confirmation, personal pagination and import modal interaction against temporary isolated saves. It does not modify player saves.
- `AgentScripts/BuildGallery.cs` builds the scene once; `PolishGallery.Apply` and `PolishGallery.SecondPass` configure presentation in saved MainMenu Edit Mode.
- Visual capture: `Temp/UIReview/gallery-final.png` (not a shipped asset).
- A standalone build and full scene-transition end-to-end automation have not been run for this change.
