# Pixel hints

Branch: feature/hints. Three hints per new puzzle session; no advertising SDK or advertising button yet.

- `PixelHints` owns remaining count and active pixel. Search order is top-left row-first; only painted exact RGB mismatches qualify. Current active mismatch repeats free, no result costs nothing, correction clears the marker.
- `RgbCanvasModel` keeps an ever-painted bitset. Painting black and erasing count as painting; no untouched pixel is suggested. The bitset adds 125,000 bytes before compression at 1000x1000.
- Session format v4 appends count, active index and bitset after the v3 palette block. Puzzle format and Continue pointer stay v2. v1/v2/v3 sessions remain readable; historical non-black pixels imply painting, historical erased black pixels cannot be inferred. Legacy sessions receive three hints.
- Controller saves budget changes immediately using existing error reporting and retry. UI is a scene-wired uGUI button under the reference column plus non-raycast corner strokes under canvas content. TAB/modal/pan hides marker and prevents hint requests. Existing hover RGB tooltip is unchanged.
- Future rewarded-ad integration should grant only after verified reward completion; not implemented. Current validation intentionally caps count at three until that format/contract is introduced.

Verification: EditMode rules and repository round-trip/migration tests in `PixelHintTests`. `VerifyHints.Verify` uses the isolated session setup/cleanup in `VerifyEyedropper`; never run against user progress. Runtime check covers TAB/modal blocking, repeated requests, immediate persistence and correction. UI screenshot: `Temp/UIReview/hints-pass2.png` (temporary).

Verified 2026-12-11: 78 EditMode tests passed; runtime checks passed; final Editor console has zero errors/warnings and no new buffered errors after fixing scene teardown. Test sessions removed and original Continue pointer restored. Play Mode stopped, auto tick disabled. UI pass 1 caught inherited narrow label bounds; pass 2 verified full-width single-line text and dark backing. Local uGUI docs consulted: Basic Layout, Rect Transform, Event System, TextMesh Pro; Pipeline scripts/testing/capture/lifecycle command references used. No new packages.
