using NUnit.Framework;
using RGBPixelCanvas.UI;
using UnityEditor;
using UnityEngine;

namespace RGBPixelCanvas.Tests
{
    public sealed class VictoryViewTests
    {
        [Test]
        public void Prefab_ImmediateShowAndHide_ExposeStablePublicState()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Prefabs/UI/VictoryWindow.prefab");
            Assert.That(prefab, Is.Not.Null);
            var instance = Object.Instantiate(prefab);
            try
            {
                var view = instance.GetComponent<VictoryView>();
                view.Configure(null, null, null, false);
                view.ShowImmediate();
                Assert.That(view.State, Is.EqualTo(VictoryRevealState.Open));
                Assert.That(view.IsRevealComplete, Is.True);
                view.HideImmediate();
                Assert.That(view.State, Is.EqualTo(VictoryRevealState.Hidden));
                Assert.That(view.IsOpen, Is.False);
            }
            finally { Object.DestroyImmediate(instance); }
        }
    }
}
