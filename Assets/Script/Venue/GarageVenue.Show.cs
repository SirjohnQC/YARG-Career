using System.IO;
using System.Linq;
using UnityEngine;
using YARG.Gameplay;
using YARG.Helpers;
using YARG.Venue.Characters;
using static UnityEngine.Mathf;

namespace YARG.Venue
{
    public sealed partial class GarageVenue
    {
        private static readonly Vector4[] Audience =
        {
            new(-1.51f,-2.6f), new(-2.30f,-3.04f), new(-2.94f,-3.77f),
            new(1.51f,-2.6f), new(2.30f,-3.04f), new(3.21f,-3.10f),
            new(-1.49f,-4.61f), new(-.43f,-5.43f), new(.51f,-5.31f), new(2.11f,-4.48f)
        };

        private readonly (MeshRenderer renderer, MaterialPropertyBlock block, float frames)[] _fans = new (MeshRenderer, MaterialPropertyBlock, float)[Audience.Length];
        private readonly Transform[] _arms = new Transform[Audience.Length];
        private readonly Transform[] _standIns = new Transform[4];
        private readonly Light[] _lights = new Light[4];
        private Transform _dust;

        public static string FindBand(string directory) => Directory.Exists(directory)
            ? Directory.EnumerateFiles(directory, "AXL_FestivalV6.yarground", PathHelper.SafeSearchOptions).FirstOrDefault()
            : null;

        public Camera Build(GameManager game, string path)
        {
            _game = game;
            gameObject.layer = LayerMask.NameToLayer("Venue");
            transform.position = new Vector3(-80,0,-80);
            _material = new Material(Resources.Load<Shader>("Garage"));
            _material.SetVector("_Origin",transform.position);
            foreach (string map in new[]{"Rug","Interior","Relief","Banner"})
                _material.SetTexture("_"+map,Resources.Load<Texture2D>("GarageTextures/"+map));
            Room();
            Glows();
            Cast(path);
            for (int i=0; i<4; i++)
            {
                var light = new GameObject("Work light").AddComponent<Light>();
                light.transform.SetParent(transform,false);
                light.transform.localPosition = new((i-1)*3,i==1?2.85f:1.7f,i==1?-1.8f:-.88f);
                light.color = i==0 ? new Color(.02f,.62f,1) : i==1 ? new Color(1,.74f,.5f) : new Color(1,.035f,.36f);
                if (i==3)
                {
                    light.transform.localPosition = new(-.6f,2.51f,1.07f);
                    light.color = new Color(1,.6f,.31f);
                    light.intensity = 8f;
                }
                light.range = 7;
                light.cullingMask = 1 << gameObject.layer;
                _lights[i] = light;
            }
            var rng = new System.Random(82);
            for (int i=0; i<94; i++)
                Box((float)rng.NextDouble()*7-3.5f,(float)rng.NextDouble()*3,
                    (float)rng.NextDouble()*4-1,.009f,.009f,.009f,Gold,45,.65f);
            _dust = Finish("Dust",Vector3.zero);
            _camera = new GameObject("Garage camera").AddComponent<Camera>();
            _camera.transform.SetParent(transform,false);
            _camera.cullingMask = 1 << gameObject.layer;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.backgroundColor = new Color(.55f,.24f,.65f);
            _camera.nearClipPlane = .055f;
            _camera.farClipPlane = 35;
            Sample(0);
            return _camera;
        }

        private void Cast(string path)
        {
            var bundle = path == null ? null : AssetBundle.LoadFromFile(path);
            var prefab = bundle ? bundle.LoadAsset<GameObject>(BundleBackgroundManager.BACKGROUND_PREFAB_PATH) : null;
            var band = prefab ? prefab.transform.Find("Stage/Band") : null;
            var crowd = prefab ? prefab.transform.Find("Stage/Crowd") : null;
            string[] slots = { "basspos","singpos","guitarpos","drumpos" };
            Vector3[] marks = { new(-1.92f,0,.06f),new(.78f,0,-.34f),new(1.98f,0,.25f),new(-.82f,.02f,2.13f) };
            if (band && slots.All(s => band.Find(s) && band.Find(s).GetComponentInChildren<VenueCharacter>()) && band.GetComponentsInChildren<VenueCharacter>().Length == 4)
            {
                GetComponent<BundleBackgroundManager>().Bundle = bundle;
                var performers = Instantiate(band,transform,false);
                for (int i=0; i<4; i++)
                {
                    var slot = performers.Find(slots[i]);
                    var actor = slot.GetComponentInChildren<VenueCharacter>();
                    slot.position += transform.TransformPoint(marks[i]) - actor.transform.position;
                }
            }
            else
            {
                if (bundle) bundle.Unload(true);
                crowd = null;
                for (int i=0; i<4; i++) _standIns[i] = Figure(i,marks[i]);
            }

            // The festival crowd uses OpenVAT. A separate block keeps the crowd
            // timelines independent without duplicating materials or GPU textures.
            _material.SetVectorArray("_Audience",Audience);
            var male = crowd ? crowd.Find("CrowdM") : null;
            var female = crowd ? crowd.Find("CrowdF") : null;
            for (int i=0; i<_fans.Length; i++)
            {
                var at = new Vector3(Audience[i].x,0,Audience[i].y);
                var source = i%2==0 ? female : male;
                if (!source || !source.TryGetComponent<MeshRenderer>(out var original)
                    || !original.sharedMaterial.HasProperty("_openVAT_main"))
                {
                    Figure(4+i,at);
                    continue;
                }

                var fan = Instantiate(original,transform,false);
                if (fan.TryGetComponent<UnityEngine.Animations.LookAtConstraint>(out var aim))
                    aim.enabled = false;
                fan.transform.localPosition = at;
                // Preserve the asset's axis conversion, replacing its festival facing angle.
                var angles = source.rotation.eulerAngles;
                fan.transform.localRotation = Quaternion.Euler(angles.x, -at.x*10, angles.z);
                fan.transform.localScale = source.lossyScale*(.97f+.024f*(i%3));
                fan.gameObject.layer = gameObject.layer;
                fan.gameObject.SetActive(true);
                fan.enabled = true;
                var block = new MaterialPropertyBlock();
                fan.GetPropertyBlock(block);
                block.SetFloat("_UseTIme",0);
                block.SetFloat("_UseTIme_1",0);
                block.SetFloat("_UseTIme_2",0);
                _fans[i] = (fan,block,fan.sharedMaterial.GetFloat("_frames"));
            }
        }

        private void SampleCrowd(float beat)
        {
            for (int i=0; i<_fans.Length; i++)
            {
                var (fan,block,frames) = _fans[i];
                if (!fan)
                {
                    if (_arms[i])
                        _arms[i].localRotation = Quaternion.Euler(-20+19*Sin(beat*PI+i),0,15*Sin(beat*PI*.5f+i));
                    continue;
                }

                // Four beats per clip, with alternate fans moving at half tempo.
                float frame = Repeat(beat*(i%3==2 ? .125f : .25f) + i*.317f,1)*frames;
                block.SetFloat("_frame",frame);
                block.SetFloat("_frame_1",frame);
                block.SetFloat("_frame_2",frame);
                fan.SetPropertyBlock(block);
            }
        }


        private Transform Figure(int i, Vector3 at)
        {
            int shirt = i%2==0 ? 0x367693 : Red;
            foreach (int side in new[]{-1,1})
            {
                Rod(new(side*.22f,.05f,0),new(side*.1f,.88f,0),.19f,Ink);
                if (side==1 && i>=4) continue;
                Rod(new(side*.22f,1.35f,0),new(side*.36f,i<4?1:1.78f,-.2f),.13f,shirt);
            }
            Oval(0,1.12f,0,.57f,.8f,.36f,shirt);
            Oval(0,1.64f,0,.35f,.44f,.36f,0xb87555);
            Oval(0,1.78f,.04f,.42f,.28f,.43f,Ink);
            if (i==0 || i==2)
            {
                Oval(-.16f,.96f,-.25f,.59f,.42f,.11f,Gold);
                Box(.36f,1.16f,-.26f,1.1f,.09f,.06f,Ink,21);
            }
            if (i==3) Rod(new(0,.45f,-.88f),new(0,.45f,-.35f),.86f,Red);
            var figure = Finish("Stand-in",at);
            if (i>=4)
            {
                figure.localRotation = Quaternion.Euler(0,180,0);
                Rod(Vector3.zero,new(.14f,.43f,-.2f),.13f,shirt);
                _arms[i-4] = Finish("Cheering arm",new(.22f,1.35f,0),figure);
            }
            return figure;
        }

        private void Update()
        {
            if (_game && _game.IsSongStarted)
                Sample((float)_game.Chart.SyncTrack.GetQuarterNotePosition(System.Math.Max(0,_game.SongTime)));
        }

        public void Sample(float beat)
        {
            float pulse = Pow(1-Repeat(beat,1),3);
            _material.SetFloat("_Pulse",pulse);
            float sweep = Sin(beat*PI/8);
            _material.SetFloat("_Sweep",sweep);
            _lights[0].intensity = 4.6f + 2*sweep + 3*pulse;
            _lights[1].intensity = 6.2f + 1.1f*pulse;
            _lights[2].intensity = 4.6f - 2*sweep + 3*pulse;
            _lights[3].intensity = 7 + 2*pulse;
            _glow.SetFloat("_Pulse",pulse);
            _dust.localPosition = new(.18f*Sin(beat*.31f),.16f*Sin(beat*.19f),0);
            SampleCrowd(beat);
            foreach (var person in _standIns)
                if (person) person.localRotation = Quaternion.Euler(0,0,4*Sin(beat*PI+person.localPosition.x));

            float t = SmoothStep(0,1,Repeat(beat,16)/16);
            var (from,to,aim,fov) = (FloorToInt(beat/16)%5) switch
            {
                1 => (new Vector3(-2.92f,1,-2.22f),new Vector3(-2.6f,1.62f,-1.97f),new Vector3(.1f,1.1f,.71f),48f),
                2 => (new Vector3(1.3f,1.68f,2.93f),new Vector3(.62f,1.54f,2.96f),new Vector3(0,1.34f,-1.6f),55f),
                3 => (new Vector3(2.96f,1.65f,-2.12f),new Vector3(2.45f,.92f,-2.22f),new Vector3(0,1,.6f),49f),
                4 => (new Vector3(-1.28f,1.69f,-1.1f),new Vector3(-.52f,1.85f,-.97f),new Vector3(.08f,.94f,1.89f),46f),
                _ => (new Vector3(-.37f,1.35f,-5.02f),new Vector3(.35f,1.08f,-4.12f),new Vector3(0,1.23f,.6f),43f)
            };
            _camera.transform.localPosition = Vector3.Lerp(from,to,t);
            _camera.transform.localRotation = Quaternion.LookRotation(aim-_camera.transform.localPosition);
            _camera.fieldOfView = fov;
        }
    }
}
