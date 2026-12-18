using System.IO;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

// Tileable height fields packed together to keep material switches and samples low.
public static class GarageRelief
{
    private const string Path = "Assets/Resources/GarageTextures/Relief.png";

    private static float Noise(float u, float v, int w, int h)
    {
        float x = u*w, y = v*h;
        float a = Lerp(PerlinNoise(x,y),PerlinNoise(x-w,y),SmoothStep(0,1,u));
        float b = Lerp(PerlinNoise(x,y-h),PerlinNoise(x-w,y-h),SmoothStep(0,1,u));
        return Lerp(a,b,SmoothStep(0,1,v));
    }

    [MenuItem("Tools/Garage/Bake relief")]
    public static void Bake()
    {
        const int size = 1024;
        var texture = new Texture2D(size,size,TextureFormat.RGBA32,false,true);
        var pixels = new Color32[size*size];
        var random = new System.Random(42);
        for (int y=0; y<size; y++)
        for (int x=0; x<size; x++)
        {
            float u = x/(float)size, v = y/(float)size;
            float fine = (float)random.NextDouble()-.5f;
            float cloud = Noise(u,v,6,6)-.5f;
            float medium = Noise(u,v,36,36)-.5f;
            float grit = Noise(u,v,168,168)-.5f;
            float warp = (Noise(u,v,7,3)-.5f)*.045f + medium*.002f;
            float rings = Sin((u+warp)*2*PI*48);
            float timber = .48f + .12f*rings + .53f*(Noise(u,v,92,5)-.5f)
                + .21f*(Noise(u,v,330,12)-.5f) + .13f*fine + .28f*cloud;
            float cement = .53f + .52f*cloud + .36f*medium + .29f*grit + .18f*fine;
            float row = v*16;
            float joint = Min(Abs(Repeat(row+.5f,1)-.5f),
                2*Abs(Repeat(u*8+.5f*Floor(row)+.5f,1)-.5f));
            float brick = .21f + .4f*SmoothStep(0,1,joint*12) + .19f*medium + .08f*fine;
            pixels[y*size+x] = new Color(timber,cement,brick,.5f+.29f*grit+.6f*fine);
        }
        texture.SetPixels32(pixels);
        File.WriteAllBytes(Path,texture.EncodeToPNG());
        Object.DestroyImmediate(texture);
        AssetDatabase.ImportAsset(Path);
        var importer = (TextureImporter)AssetImporter.GetAtPath(Path);
        importer.sRGBTexture = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.wrapMode = TextureWrapMode.Repeat;
        importer.SaveAndReimport();
    }
}
