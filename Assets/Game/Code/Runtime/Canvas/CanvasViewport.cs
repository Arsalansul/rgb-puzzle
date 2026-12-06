using System;

namespace RGBPixelCanvas.Canvas
{
    // Viewport-normalized coordinates: centre is (0,0), edges are +/-0.5.
    // No device, Unity scene or rendering dependency.
    public sealed class CanvasViewport
    {
        public double Zoom { get; private set; } = 1;
        public double X { get; private set; }
        public double Y { get; private set; }
        public double MaximumZoom { get; }

        public CanvasViewport(double maximumZoom)
        {
            if (!Finite(maximumZoom) || maximumZoom < 1) throw new ArgumentOutOfRangeException(nameof(maximumZoom));
            MaximumZoom = maximumZoom;
        }

        public void ZoomAt(double factor, double focusX, double focusY)
        {
            if (!Finite(factor) || factor <= 0 || !Finite(focusX) || !Finite(focusY))
                throw new ArgumentOutOfRangeException(nameof(factor));
            double next = Math.Max(1, Math.Min(MaximumZoom, Zoom * factor));
            double ratio = next / Zoom;
            X = focusX - (focusX - X) * ratio;
            Y = focusY - (focusY - Y) * ratio;
            Zoom = next;
            Clamp();
        }

        public void PanBy(double x, double y)
        {
            if (!Finite(x) || !Finite(y)) throw new ArgumentOutOfRangeException(nameof(x));
            X += x; Y += y; Clamp();
        }

        public bool TryGetPixel(double x, double y, int width, int height, out int px, out int py)
        {
            if (width < 1 || height < 1) throw new ArgumentOutOfRangeException(nameof(width));
            px = py = 0;
            if (!Finite(x) || !Finite(y) || x < -.5 || x >= .5 || y < -.5 || y >= .5) return false;
            double u = (x - X) / Zoom + .5, v = (y - Y) / Zoom + .5;
            if (u < 0 || u >= 1 || v < 0 || v >= 1) return false;
            px = Math.Min(width - 1, (int)(u * width));
            py = Math.Min(height - 1, (int)(v * height));
            return true;
        }

        private void Clamp()
        {
            double limit = (Zoom - 1) * .5;
            X = Math.Max(-limit, Math.Min(limit, X));
            Y = Math.Max(-limit, Math.Min(limit, Y));
        }
        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
