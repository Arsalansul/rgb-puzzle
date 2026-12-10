using NUnit.Framework;
using RGBPixelCanvas.UI;
using UnityEngine;

namespace RGBPixelCanvas.Tests
{
    public sealed class ReferenceGuideTests
    {
        [Test] public void BlackCanvasShowsFaintTarget()
        {
            var result=CanvasTextureView.ComposeWithGuide(Color.black,new Color(1,.5f,.25f),.12f);
            Assert.That(result.r,Is.EqualTo(.12f).Within(.00001));
            Assert.That(result.g,Is.EqualTo(.06f).Within(.00001));
            Assert.That(result.b,Is.EqualTo(.03f).Within(.00001));
            Assert.That(result.a,Is.EqualTo(1));
        }
        [Test] public void EvenOnePaintStepRemainsUnmodified()
        {
            var paint=new Color(.01f,0,0);
            Assert.That(CanvasTextureView.ComposeWithGuide(paint,Color.white,.12f),Is.EqualTo(paint));
        }
        [Test] public void BlackReferenceStaysBlack()
        { Assert.That(CanvasTextureView.ComposeWithGuide(Color.black,Color.black,.12f),Is.EqualTo(Color.black)); }
        [Test] public void GuideCanBeDisabled()
        { Assert.That(CanvasTextureView.ComposeWithGuide(Color.black,Color.white,0),Is.EqualTo(Color.black)); }
    }
}
