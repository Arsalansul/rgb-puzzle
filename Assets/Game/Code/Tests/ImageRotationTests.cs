using NUnit.Framework;
using RGBPixelCanvas.Painting;
using UnityEngine;

namespace RGBPixelCanvas.Tests
{
    public sealed class ImageRotationTests
    {
        private static Color32[] Pixels() => new[] { new Color32(1,2,3,4), new Color32(5,6,7,8), new Color32(9,10,11,12), new Color32(13,14,15,16), new Color32(17,18,19,20), new Color32(21,22,23,24) };
        [Test] public void ClockwiseUsesBottomLeftCoordinates()
        {
            var p=Pixels(); var r=ImageRotation.QuarterTurn(p,2,3,true);
            CollectionAssert.AreEqual(new[]{p[1],p[3],p[5],p[0],p[2],p[4]},r);
        }
        [Test] public void OppositeTurnsRestoreAllChannels()
        {
            var p=Pixels();
            CollectionAssert.AreEqual(p,ImageRotation.QuarterTurn(ImageRotation.QuarterTurn(p,2,3,true),3,2,false));
        }
        [Test] public void FourTurnsRestoreRectangularImage()
        {
            var p=Pixels(); var r=p; int w=2,h=3;
            for(int i=0;i<4;i++){r=ImageRotation.QuarterTurn(r,w,h,true);(w,h)=(h,w);}
            CollectionAssert.AreEqual(p,r);
        }
        [Test] public void InvalidDimensionsAreRejected() => Assert.Throws<System.ArgumentException>(()=>ImageRotation.QuarterTurn(Pixels(),3,3,true));
    }
}
