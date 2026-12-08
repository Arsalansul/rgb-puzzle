using System;
using System.Collections.Generic;
using UnityEngine;

namespace RGBPixelCanvas.Painting
{
    [CreateAssetMenu(menuName = "RGB Pixel Canvas/Gallery Catalog")]
    public sealed class GalleryCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            [SerializeField] private string titleKey;
            [SerializeField] private Texture2D target;
            public string TitleKey => titleKey;
            public Texture2D Target => target;
            public PuzzleDefinition CreatePuzzle() => PuzzleDefinition.FromColors(target.width, target.height, target.GetPixels32());
        }
        [SerializeField] private Entry[] entries = Array.Empty<Entry>();
        public IReadOnlyList<Entry> Entries => entries;
    }
}
