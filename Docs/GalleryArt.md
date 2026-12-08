# Gallery targets

Approved concepts were generated with built-in image_gen. Heart background was replaced with opaque black, preserving the heart and its highlight. The source concepts and prompts are in Docs/Art/Gallery.

Runtime PNGs in Assets/Game/Art/Gallery: heart 20x20 (5 colors), penguin 32x32 (11), duck 40x40 (11), reindeer 48x48 (11). All backgrounds are exactly RGB 0,0,0. PNG colors use 0-255 and PuzzleDefinition quantizes to the shared gameplay scale 0-100 on loading. One PNG pixel is one puzzle cell.

AgentScripts/PrepareGalleryArt.cs reproduces the reduction using cell-centre sampling and fixed palettes, with no interpolation or dithering. Unity imports are uncompressed, readable, Point-filtered, with mipmaps disabled and NPOT dimensions preserved. Large concepts are documentation only, not runtime textures.

Heart edit prompt: Replace all cream background outside the heart with pure black RGB 0,0,0. Preserve silhouette, size, position, dark outline, red fill, crimson shadow and ivory highlight. No floor, table, pedestal, shadow, glow or scene.
