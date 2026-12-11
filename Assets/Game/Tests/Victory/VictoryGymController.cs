#if UNITY_EDITOR
using RGBPixelCanvas.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RGBPixelCanvas.Tests
{
    public sealed class VictoryGymController : MonoBehaviour
    {
        [SerializeField] private VictoryView victoryView;

        private void Start()
        {
            victoryView.Configure(null, null, null, false);
            victoryView.GalleryRequested += Replay;
            victoryView.MenuRequested += Replay;
            victoryView.Show();
        }

        private void Update()
        {
            if (Keyboard.current == null) return;
            if (Keyboard.current.spaceKey.wasPressedThisFrame || Keyboard.current.rKey.wasPressedThisFrame) Replay();
            if (Keyboard.current.digit2Key.wasPressedThisFrame) { victoryView.HideImmediate(); victoryView.ShowImmediate(); }
            if (Keyboard.current.digit3Key.wasPressedThisFrame) victoryView.PreviewAt(.78f);
        }

        public void Replay() { victoryView.HideImmediate(); victoryView.Show(); }

        private void OnDestroy()
        {
            if (!victoryView) return;
            victoryView.GalleryRequested -= Replay;
            victoryView.MenuRequested -= Replay;
        }
    }
}
#endif
