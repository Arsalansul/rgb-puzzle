using System;
using RGBPixelCanvas.Canvas;
namespace RGBPixelCanvas.Painting
{
    public interface IPaintCommandProcessor
    {
        event Action<PixelRegion> Changed;
        bool CanUndo { get; }
        void BeginStroke();
        void Execute(in PaintStrokeCommand command);
        void EndStroke();
        bool Undo();
    }
}
