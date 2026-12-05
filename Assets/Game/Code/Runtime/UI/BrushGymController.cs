using RGBPixelCanvas.Canvas;
using RGBPixelCanvas.Painting;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RGBPixelCanvas.UI
{
    public sealed class BrushGymController : MonoBehaviour
    {
        private const int CanvasSize = 1000;
        private RgbCanvasModel model;
        private Texture2D texture;
        private Rect canvasRect;
        private Vector2Int previousPixel;
        private bool painting;
        private PaintChannel channel = PaintChannel.Red;
        private GUIStyle titleStyle;
        private GUIStyle hintStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsurePresent()
        {
            if (FindFirstObjectByType<BrushGymController>() == null)
                new GameObject("Brush Gym").AddComponent<BrushGymController>();
        }

        private void Awake()
        {
            model = new RgbCanvasModel(CanvasSize, CanvasSize);
            texture = new Texture2D(CanvasSize, CanvasSize, TextureFormat.RGBA32, false, true)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "RGB Canvas Runtime" };
            FlushTexture();
        }

        private void Update()
        {
            var pointer = ReadPointer(out var pressed, out var held);
            if (!held) { painting = false; return; }
            if (!canvasRect.Contains(new Vector2(pointer.x, Screen.height - pointer.y))) return;

            var pixel = ScreenToPixel(pointer);
            if (pressed || !painting) previousPixel = pixel;
            new PaintStrokeCommand(previousPixel, pixel, 20, channel, 10).Execute(model);
            previousPixel = pixel;
            painting = true;
            FlushTexture();
        }

        private Vector2 ReadPointer(out bool pressed, out bool held)
        {
            if (Touchscreen.current?.primaryTouch.press.isPressed == true)
            {
                pressed = Touchscreen.current.primaryTouch.press.wasPressedThisFrame;
                held = true;
                return Touchscreen.current.primaryTouch.position.ReadValue();
            }
            pressed = Mouse.current?.leftButton.wasPressedThisFrame == true;
            held = Mouse.current?.leftButton.isPressed == true;
            return Mouse.current?.position.ReadValue() ?? Vector2.zero;
        }

        private Vector2Int ScreenToPixel(Vector2 screen)
        {
            var guiY = Screen.height - screen.y;
            var u = Mathf.InverseLerp(canvasRect.xMin, canvasRect.xMax, screen.x);
            var v = 1f - Mathf.InverseLerp(canvasRect.yMin, canvasRect.yMax, guiY);
            return new Vector2Int(Mathf.Clamp(Mathf.FloorToInt(u * CanvasSize), 0, CanvasSize - 1),
                Mathf.Clamp(Mathf.FloorToInt(v * CanvasSize), 0, CanvasSize - 1));
        }

        private void FlushTexture()
        {
            if (!model.TryConsumeDirty(out var region)) return;
            texture.SetPixels32(region.x, region.y, region.width, region.height, model.CopyRegion(region));
            texture.Apply(false, false);
        }

        private void OnGUI()
        {
            BuildStyles();
            GUI.color = new Color(0.035f, 0.04f, 0.07f);
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            var sidebar = Mathf.Clamp(Screen.width * .28f, 96f, 220f);
            var side = Mathf.Min(Screen.height * .82f, Screen.width - sidebar - 24f);
            canvasRect = new Rect(sidebar + 12f, (Screen.height - side) * .5f, side, side);
            GUI.color = new Color(0.45f, 0.31f, 0.16f);
            GUI.DrawTexture(new Rect(canvasRect.x - 12, canvasRect.y - 12, side + 24, side + 24), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.DrawTexture(canvasRect, texture, ScaleMode.StretchToFill, false);

            var pad = sidebar * .09f;
            GUI.Label(new Rect(pad, Screen.height * .07f, sidebar - pad * 1.3f, Screen.height * .16f), "МАСТЕРСКАЯ\nЦВЕТА", titleStyle);
            GUI.Label(new Rect(pad, Screen.height * .25f, sidebar - pad * 1.3f, Screen.height * .16f), "Проявляйте картину светом. Смешивайте каналы прямо на холсте.", hintStyle);
            var buttonWidth = sidebar - pad * 1.5f;
            var buttonHeight = Screen.height * .115f;
            DrawChannelButton(new Rect(pad, Screen.height * .46f, buttonWidth, buttonHeight), PaintChannel.Red, "R  КРАСНЫЙ", new Color(.92f, .20f, .22f));
            DrawChannelButton(new Rect(pad, Screen.height * .60f, buttonWidth, buttonHeight), PaintChannel.Green, "G  ЗЕЛЁНЫЙ", new Color(.20f, .85f, .47f));
            DrawChannelButton(new Rect(pad, Screen.height * .74f, buttonWidth, buttonHeight), PaintChannel.Blue, "B  СИНИЙ", new Color(.24f, .48f, 1f));
            GUI.Label(new Rect(pad, Screen.height * .90f, buttonWidth, Screen.height * .07f), "ЛКМ / касание — рисовать", hintStyle);
        }

        private void DrawChannelButton(Rect rect, PaintChannel value, string label, Color color)
        {
            var selected = channel == value;
            GUI.color = selected ? color : Color.Lerp(color, new Color(.1f, .1f, .13f), .62f);
            if (GUI.Button(rect, label)) channel = value;
            GUI.color = Color.white;
        }

        private void BuildStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, wordWrap = true };
            titleStyle.normal.textColor = new Color(.93f, .82f, .58f);
            hintStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, wordWrap = true };
            hintStyle.normal.textColor = new Color(.67f, .69f, .78f);
        }
    }
}
