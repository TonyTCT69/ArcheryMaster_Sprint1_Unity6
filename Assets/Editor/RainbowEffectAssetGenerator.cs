#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class RainbowEffectAssetGenerator
{
    private const string Root = "Assets/Resources/VFX/Effects/Rainbow";

    static RainbowEffectAssetGenerator()
    {
        if (!File.Exists(Root + "/RainbowTrail.prefab"))
            EditorApplication.delayCall += Generate;
    }

    [MenuItem("Archery Master/VFX/Generate Rainbow Effect")]
    public static void Generate()
    {
        EnsureFolder("Assets/Resources/VFX/Effects/Rainbow");
        EnsureFolder("Assets/Resources/Textures/Armory/Effects/Icons");
        EnsureFolder("Assets/Resources/Audio");
        Texture2D star = Texture("RainbowStar.png", 16, DrawStar);
        Texture2D ring = Texture("RainbowRing.png", 32, DrawRing);
        Texture2D ribbon = Texture("RainbowRibbon.png", 32, DrawRibbon);
        Material starMat = Material("RainbowStar.mat", star);
        Material ringMat = Material("RainbowRing.mat", ring);
        Material ribbonMat = Material("RainbowRibbon.mat", ribbon);
        CreateTrail(ribbonMat, starMat);
        CreateLaunch(starMat);
        CreateImpact(starMat, ringMat);
        CreateIcon();
        WriteWav("Assets/Resources/Audio/sfx_rainbow_launch.wav", .28f, false);
        WriteWav("Assets/Resources/Audio/sfx_rainbow_impact.wav", .18f, true);
        AssetDatabase.Refresh();
        AssetDatabase.SaveAssets();
    }

    private static void CreateTrail(Material ribbonMat, Material starMat)
    {
        GameObject root = new GameObject("RainbowTrail");
        TrailRenderer trail = root.AddComponent<TrailRenderer>();
        trail.sharedMaterial = ribbonMat; trail.time = .28f;
        trail.minVertexDistance = .025f; trail.widthMultiplier = .105f;
        trail.widthCurve = new AnimationCurve(new Keyframe(0,.15f),
            new Keyframe(.08f,1f), new Keyframe(.78f,.75f), new Keyframe(1,0));
        trail.colorGradient = RainbowGradient(.92f); trail.textureMode = LineTextureMode.Stretch;
        trail.numCornerVertices = 2; trail.numCapVertices = 2; trail.sortingOrder = 10;
        ParticleSystem stars = CreateParticleSystem(root.transform, "FlightStars", starMat, 3, .34f, .055f, 11);
        var emission = stars.emission; emission.rateOverTime = 0; emission.rateOverDistance = 1.8f;
        var shape = stars.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = .075f;
        var rotation = stars.rotationOverLifetime; rotation.enabled = true;
        rotation.z = new ParticleSystem.MinMaxCurve(-1.3f, 1.3f);
        RainbowTrail controller = root.AddComponent<RainbowTrail>();
        SerializedObject so = new SerializedObject(controller);
        so.FindProperty("ribbon").objectReferenceValue = trail;
        so.FindProperty("stars").objectReferenceValue = stars; so.ApplyModifiedProperties();
        PrefabUtility.SaveAsPrefabAsset(root, Root + "/RainbowTrail.prefab");
        UnityEngine.Object.DestroyImmediate(root);
    }

    private static void CreateLaunch(Material starMat)
    {
        GameObject root = new GameObject("RainbowLaunch");
        ParticleSystem stars = CreateParticleSystem(root.transform, "LaunchSparkles", starMat, 2, .22f, .065f, 12);
        Burst(stars, 2, .28f); ConfigureOneShot(root, .30f, stars);
        PrefabUtility.SaveAsPrefabAsset(root, Root + "/RainbowLaunch.prefab");
        UnityEngine.Object.DestroyImmediate(root);
    }

    private static void CreateImpact(Material starMat, Material ringMat)
    {
        GameObject root = new GameObject("RainbowImpact");
        ParticleSystem flash = CreateParticleSystem(root.transform, "WhiteFlash", starMat, 1, .09f, .16f, 30);
        var flashColor = flash.main; flashColor.startColor = Color.white; Burst(flash, 1, 0);
        ParticleSystem ring = CreateParticleSystem(root.transform, "RainbowRing", ringMat, 1, .34f, .10f, 29);
        var ringSize = ring.sizeOverLifetime; ringSize.enabled = true;
        ringSize.size = new ParticleSystem.MinMaxCurve(1f,
            new AnimationCurve(new Keyframe(0,.15f), new Keyframe(1,1.15f)));
        Burst(ring, 1, 0);
        ParticleSystem stars = CreateParticleSystem(root.transform, "ImpactStars", starMat, 5, .42f, .075f, 31);
        var shape = stars.shape; shape.shapeType = ParticleSystemShapeType.Circle; shape.radius = .04f;
        var main = stars.main; main.startSpeed = new ParticleSystem.MinMaxCurve(.35f, .75f);
        Burst(stars, 4, .35f);
        ParticleSystem dust = CreateParticleSystem(root.transform, "FallingDust", starMat, 5, .48f, .025f, 28);
        var dustMain = dust.main; dustMain.startSpeed = new ParticleSystem.MinMaxCurve(.08f,.22f);
        dustMain.gravityModifier = .08f; var dustShape = dust.shape; dustShape.position = new Vector3(0,-.04f,0);
        Burst(dust, 4, .18f); ConfigureOneShot(root, .62f, flash, ring, stars, dust);
        PrefabUtility.SaveAsPrefabAsset(root, Root + "/RainbowImpact.prefab");
        UnityEngine.Object.DestroyImmediate(root);
    }

    private static ParticleSystem CreateParticleSystem(Transform parent, string name, Material mat,
        int max, float life, float size, int order)
    {
        GameObject go = new GameObject(name); go.transform.SetParent(parent, false);
        ParticleSystem ps = go.AddComponent<ParticleSystem>(); var main = ps.main;
        main.playOnAwake = false; main.loop = false; main.maxParticles = max;
        main.startLifetime = life; main.startSize = size; main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = ps.emission; emission.enabled = true; emission.rateOverTime = 0;
        var color = ps.colorOverLifetime; color.enabled = true;
        Gradient fade = new Gradient(); fade.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},
            new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.12f),new GradientAlphaKey(0,1)}); color.color = fade;
        ParticleSystemRenderer renderer = go.GetComponent<ParticleSystemRenderer>(); renderer.sharedMaterial = mat;
        renderer.sortingOrder = order; return ps;
    }

    private static void Burst(ParticleSystem ps, short count, float probability)
    { var emission = ps.emission; var burst = new ParticleSystem.Burst(0,count,count,1,.01f);
      burst.probability = probability <= 0 ? 1 : probability; emission.SetBursts(new[]{burst}); }
    private static void ConfigureOneShot(GameObject root, float duration, params ParticleSystem[] systems)
    { var c=root.AddComponent<RainbowOneShot>(); var so=new SerializedObject(c); var p=so.FindProperty("systems"); p.arraySize=systems.Length;
      for(int i=0;i<systems.Length;i++)p.GetArrayElementAtIndex(i).objectReferenceValue=systems[i]; so.FindProperty("duration").floatValue=duration; so.ApplyModifiedProperties(); }

    private static Gradient RainbowGradient(float alpha)
    { Gradient g=new Gradient(); g.SetKeys(new[]{new GradientColorKey(new Color(1,.22f,.32f),0),new GradientColorKey(new Color(1,.72f,.18f),.2f),new GradientColorKey(new Color(.35f,1,.42f),.4f),new GradientColorKey(new Color(.2f,.75f,1),.6f),new GradientColorKey(new Color(.58f,.32f,1),.8f),new GradientColorKey(new Color(1,.3f,.75f),1)},new[]{new GradientAlphaKey(alpha,0),new GradientAlphaKey(alpha,.7f),new GradientAlphaKey(0,1)}); return g; }
    private static Texture2D Texture(string file,int size,Action<Texture2D> draw){string path=Root+"/"+file; Texture2D t=new Texture2D(size,size,TextureFormat.RGBA32,false); draw(t); t.Apply(); File.WriteAllBytes(path,t.EncodeToPNG()); AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceUpdate); return AssetDatabase.LoadAssetAtPath<Texture2D>(path);}
    private static Material Material(string file,Texture2D texture){string p=Root+"/"+file; AssetDatabase.DeleteAsset(p); Material m=new Material(Shader.Find("Sprites/Default"));m.mainTexture=texture;AssetDatabase.CreateAsset(m,p);return m;}
    private static void DrawStar(Texture2D t){Clear(t);float c=(t.width-1)/2f;for(int y=0;y<t.height;y++)for(int x=0;x<t.width;x++){float dx=x-c,dy=y-c,a=Mathf.Atan2(dy,dx),r=Mathf.Sqrt(dx*dx+dy*dy),edge=3.0f+3.6f*Mathf.Pow(Mathf.Abs(Mathf.Cos(2.5f*a)),7);if(r<edge)t.SetPixel(x,y,Color.white);}}
    private static void DrawRing(Texture2D t){Clear(t);float c=(t.width-1)/2f;for(int y=0;y<t.height;y++)for(int x=0;x<t.width;x++){float dx=x-c,dy=y-c,r=Mathf.Sqrt(dx*dx+dy*dy);if(r>11&&r<14){Color col=Color.HSVToRGB((Mathf.Atan2(dy,dx)/6.283f+1)%1, .75f,1);col.a=1;t.SetPixel(x,y,col);}}}
    private static void DrawRibbon(Texture2D t){for(int y=0;y<t.height;y++)for(int x=0;x<t.width;x++){Color c=Color.HSVToRGB(x/(float)(t.width-1),.72f,1);c.a=Mathf.Sin(y/(float)(t.height-1)*Mathf.PI);t.SetPixel(x,y,c);}}
    private static void Clear(Texture2D t){Color[] p=new Color[t.width*t.height];for(int i=0;i<p.Length;i++)p[i]=Color.clear;t.SetPixels(p);}
    private static void CreateIcon(){Texture2D t=new Texture2D(64,64,TextureFormat.RGBA32,false);Clear(t);for(int y=12;y<52;y++)for(int x=7;x<57;x++){float d=Mathf.Abs(Mathf.Sqrt((x-32)*(x-32)+(y-35)*(y-35))-20);if(d<4&&y>=30){Color c=Color.HSVToRGB((x-7)/50f,.7f,1);c.a=1;t.SetPixel(x,y,c);}}t.Apply();File.WriteAllBytes("Assets/Resources/Textures/Armory/Effects/Icons/effect_rainbow_icon.png",t.EncodeToPNG());UnityEngine.Object.DestroyImmediate(t);}
    private static void WriteWav(string path,float seconds,bool impact){const int rate=22050;int n=(int)(rate*seconds);byte[] b=new byte[44+n*2];System.Text.Encoding.ASCII.GetBytes("RIFF").CopyTo(b,0);BitConverter.GetBytes(36+n*2).CopyTo(b,4);System.Text.Encoding.ASCII.GetBytes("WAVEfmt ").CopyTo(b,8);BitConverter.GetBytes(16).CopyTo(b,16);BitConverter.GetBytes((short)1).CopyTo(b,20);BitConverter.GetBytes((short)1).CopyTo(b,22);BitConverter.GetBytes(rate).CopyTo(b,24);BitConverter.GetBytes(rate*2).CopyTo(b,28);BitConverter.GetBytes((short)2).CopyTo(b,32);BitConverter.GetBytes((short)16).CopyTo(b,34);System.Text.Encoding.ASCII.GetBytes("data").CopyTo(b,36);BitConverter.GetBytes(n*2).CopyTo(b,40);for(int i=0;i<n;i++){float time=i/(float)rate,env=Mathf.Pow(1-i/(float)n,impact?5:2);float f=impact?1050:1350+450*Mathf.Sin(time*18);float s=Mathf.Sin(6.283f*f*time)*env*.28f;if(!impact)s+=Mathf.Sin(6.283f*(f*1.5f)*time)*env*.10f;BitConverter.GetBytes((short)(Mathf.Clamp(s,-1,1)*32767)).CopyTo(b,44+i*2);}File.WriteAllBytes(path,b);}
    private static void EnsureFolder(string path){string[] parts=path.Split('/');string current=parts[0];for(int i=1;i<parts.Length;i++){string next=current+"/"+parts[i];if(!AssetDatabase.IsValidFolder(next))AssetDatabase.CreateFolder(current,parts[i]);current=next;}}
}
#endif
