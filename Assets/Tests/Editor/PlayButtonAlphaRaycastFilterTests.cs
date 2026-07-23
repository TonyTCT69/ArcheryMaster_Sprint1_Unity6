using NUnit.Framework;
using System;
using System.Reflection;
using UnityEngine;

public sealed class PlayButtonAlphaRaycastFilterTests
{
    [Test]
    public void RaycastAcceptsVisiblePixelsAndRejectsTransparentOrOutsidePixels()
    {
        Type filterType = Type.GetType(
            "PlayButtonAlphaRaycastFilter, Assembly-CSharp");
        Assert.IsNotNull(filterType);
        MethodInfo method = filterType.GetMethod(
            "IsOpaqueAtNormalizedPosition",
            BindingFlags.Public | BindingFlags.Static);

        Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        try
        {
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.SetPixels(new[]
            {
                Color.clear, Color.white,
                Color.white, Color.white
            });
            texture.Apply();

            Assert.IsFalse(Invoke(method, texture, new Vector2(0f, 0f)));
            Assert.IsTrue(Invoke(method, texture, new Vector2(1f, 0f)));
            Assert.IsTrue(Invoke(method, texture, new Vector2(0f, 1f)));
            Assert.IsFalse(Invoke(method, texture, new Vector2(-0.01f, 0.5f)));
            Assert.IsFalse(Invoke(method, texture, new Vector2(1.01f, 0.5f)));
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }

    private static bool Invoke(
        MethodInfo method,
        Texture2D texture,
        Vector2 normalized)
    {
        return (bool)method.Invoke(
            null,
            new object[] { texture, new Rect(0f, 0f, 1f, 1f), normalized });
    }
}
