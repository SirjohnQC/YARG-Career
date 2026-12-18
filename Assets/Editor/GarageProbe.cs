using UnityEngine;
using YARG.Venue;
using System.IO;

public static class GarageProbe
{
    public static void Inspect()
    {
        Directory.CreateDirectory("../image");
        var root = new GameObject("Preview");
        var owner = root.AddComponent<BundleBackgroundManager>();
        var show = root.AddComponent<GarageVenue>();
        var path = GarageVenue.FindBand(Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),"YARC","Venues"));
        var camera = show.Build(null,path);
        Debug.Log("Garage cast: "+owner.Bundle);
        var target = new RenderTexture(960,540,24);
        var tex = new Texture2D(960,540,TextureFormat.RGB24,false);
        camera.targetTexture = target;
        for (int i=0; i<13; i++)
        {
            show.Sample(i<5 ? 16*i+8 : i==5 ? 4.35f : 12.35f);
            if (i==7 || i==8)
            {
                // Check the same ground-floor window from opposite sides of the driveway.
                camera.transform.localPosition = new Vector3(i==7 ? 1.85f : 3.31f,1.55f,-13.51f);
                camera.transform.localRotation = Quaternion.LookRotation(new Vector3(2.59f,1.39f,-15.25f)-camera.transform.localPosition);
                camera.fieldOfView = 47;
            }
            if (i==12) show.Sample(0);
            if (i>=9 && i<=11)
            {
                show.Sample(i==10 ? 41.32f : 40);
                camera.transform.localPosition = new Vector3(0,1.28f,-.64f);
                camera.transform.localRotation = Quaternion.Euler(4,180,0);
                camera.fieldOfView=80;
            }
            camera.Render();
            RenderTexture.active = target;
            tex.ReadPixels(new Rect(0,0,960,540),0,0);
            tex.Apply();
            File.WriteAllBytes("../image/garage-shot"+i+".png",tex.EncodeToPNG());
        }
        RenderTexture.active = null;
        camera.targetTexture = null;
        Object.DestroyImmediate(target);
        Object.DestroyImmediate(tex);
        var bundle = owner.Bundle;
        Object.DestroyImmediate(root);
        if (bundle) bundle.Unload(true);
    }
}
