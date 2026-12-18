using UnityEngine;
using static UnityEngine.Mathf;

namespace YARG.Venue
{
    public sealed partial class GarageVenue
    {
        private enum Surface { Painted, Timber, Concrete, Rug, House, Fabric }

        private static void SetSurface(Renderer renderer, Surface surface)
        {
            var properties = new MaterialPropertyBlock();
            properties.SetFloat("_Surface",(float)surface);
            renderer.SetPropertyBlock(properties);
        }

        private void FinishSurface(Surface surface)
        {
            SetSurface(Finish(surface.ToString(),Vector3.zero).GetComponent<Renderer>(),surface);
        }

        private void Cloth(Surface surface, Vector3 origin, Vector3 width, Vector3 height)
        {
            _vertices.AddRange(new[]{ origin, origin+height, origin+height+width, origin+width });
            var normal = Vector3.Cross(height,width).normalized;
            for (int i=0; i<4; ++i)
            {
                _normals.Add(normal);
                _colors.Add(new Color(1,1,1,0));
            }
            _indices.AddRange(new[]{0,1,2,0,2,3});
            FinishSurface(surface);
            _meshes[_meshes.Count-1].uv = new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
        }

        private void Model(string name, Vector3 at, float yaw = 0, float scale = 1)
        {
            var model = Instantiate(Resources.Load<GameObject>("GarageModels/" + name), transform, false);
            model.transform.localPosition = at;
            model.transform.localRotation = Quaternion.Euler(0,yaw+180,0);
            model.transform.localScale *= scale;
            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.gameObject.layer = gameObject.layer;
                renderer.sharedMaterial = _material;
                if (name is "Brick" or "Bungalow" or "Blue") SetSurface(renderer,Surface.House);
            }
        }

        private void Room()
        {
            const int wood = 0x9d6449;
            Box(0,-.09f,-3, 22,.17f,18,0x777189);
            FinishSurface(Surface.Concrete);
            Cloth(Surface.Rug,new(-1.725f,.006f,-.645f),Vector3.right*3.45f,Vector3.forward*3.65f);
            for (int i = -4; i <= 4; ++i)
            {
                Box(i,1.8f,3.57f,.99f,3.6f,.1f,wood);
                Box(i+.5f,1.8f,3.46f,.09f,3.6f,.16f,0x653827);
                Box(i,3.48f,1,.12f,.22f,5,wood);
            }
            Box(0,3.65f,1,9,.12f,5,0x573133);
            Box(0,3.26f,-1.44f,9,.28f,.21f,wood);
            Box(0,3.05f,-1,8,.08f,1.2f,0x665360);
            for (int side = -1; side <= 1; side += 2)
            {
                Box(side*4,1.8f,1,.18f,3.6f,5,wood);
                Box(side*4,1.6f,-1.52f,.32f,3.2f,.2f,0xc3a993);
            }
            FinishSurface(Surface.Timber);
            Cloth(Surface.Fabric,new(-1.25f,.76f,3.29f),Vector3.right*2.5f,Vector3.up*2.48f);
            for (int side = -1; side <= 1; side += 2)
            {
                Model("Amp",new(side*2.28f,0,2.68f));
                float x = side*3.27f;
                Rod(new(x,0,-.88f),new(x,1.68f,-.88f),.045f,Ink);
                for (int j=-1; j<=1; j++)
                    Rod(new(x,.4f,-.88f),new(x+j*.29f,0,j==0?-.56f:-1.03f),.04f,Ink);
                Box(x,1.7f,-.88f,.43f,.36f,.18f,Ink,side*15);
                Box(x,1.7f,-.98f,.34f,.27f,.03f,side<0?0x42eaff:0xff439c,side*15,2);
            }

            Model("ToolChest",new(-3.43f,0,.87f),-76);
            Model("Storage",new(3.43f,0,1.12f),76);
            Model("Storage",new(3.45f,0,2.3f),90,.92f);

            foreach (float z in new[]{-.36f,2.96f})
            {
                Vector3 prev = default;
                for (int i=-16; i<=16; ++i)
                {
                    float x = i*.24f, y = 3.24f-.49f*Abs(Sin(x*.818f));
                    var at = new Vector3(x,y,z);
                    if (i>-16) Rod(prev,at,.016f,Ink);
                    if (i%2==0) Oval(x,y-.06f,z,.09f,.13f,.09f,0xffbc54,2);
                    prev = at;
                }
            }
            foreach (int side in new[]{-1,1})
            {
                Vector3 last = new(side*2.3f,.12f,2.36f);
                for (int k=0; k<=42; k++)
                {
                    float t = k/42f;
                    float a = t*PI*3;
                    Vector3 next = new(side*(2.35f+.46f*Sin(a)),.016f,2.1f-3*t+.53f*Cos(a));
                    Rod(last,next,.018f,Ink);
                    last = next;
                }
            }
            Box(0,-.07f,-8,42,.14f,4.8f,0x343245);
            Box(0,-.06f,-15,42,.13f,9.2f,0x385c47);
            Box(0,.07f,-10.95f,42,.13f,1.22f,0x928a92);
            Box(0,.01f,-5.32f,42,.04f,.51f,0x938792);
            Box(0,8,-24,82,32,.12f,0xff8855);
            for (int j=-2; j<=2; j++)
            {
                float x = j*8.55f;
                Model(j==0?"Bungalow":j%2==0?"Blue":"Brick",new(x,0,-15.5f),180);
                Model("Maple",new(x+4.18f,0,-12.52f),j*53,.88f+.07f*j);
                Box(x-1.88f,.081f,-12.36f,3.24f,.17f,4.04f,0x827987);
            }
            Finish("Garage and street",Vector3.zero);
        }
    }
}
