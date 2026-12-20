using UnityEngine;
using System.Collections.Generic;

namespace KoiRush
{
    // Built-in pipeline. No scene wiring or prefabs required.
    [RequireComponent(typeof(Camera))]
    public sealed class KoiRushGame : MonoBehaviour
    {
        readonly Session game = new Session();
        readonly Pond pond = new Pond();
        readonly Color32[] pixels = new Color32[Pond.Width * Pond.Height];
        Texture2D texture;
        readonly AudioClip[] clips = new AudioClip[5];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            var camera = Camera.main;
            if (camera == null)
                camera = new GameObject("KoiRush").AddComponent<Camera>();
            if (!camera.GetComponent<KoiRushGame>())
                camera.gameObject.AddComponent<KoiRushGame>();
        }

        void Awake()
        {
            game.Japanese = Application.systemLanguage == SystemLanguage.Japanese;
            Application.runInBackground = true;
            if (!FindAnyObjectByType<AudioListener>())
                gameObject.AddComponent<AudioListener>();
            var audioSource = gameObject.AddComponent<AudioSource>();
            for (int i = 0; i < clips.Length; i++)
            {
                float[] data = Chimes.Render((Cue)i);
                clips[i] = AudioClip.Create(((Cue)i).ToString(), data.Length, 1, Chimes.Rate, false);
                clips[i].SetData(data, 0);
            }
            game.Play = cue => audioSource.PlayOneShot(clips[(int)cue]);
            var camera = GetComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.cullingMask = 0;
            texture =
                new Texture2D(Pond.Width, Pond.Height, TextureFormat.RGBA32,
                              false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        }
        void OnDestroy()
        {
            game.Dispose();
            foreach (var clip in clips)
                if (clip)
                    Destroy(clip);
            if (texture)
                Destroy(texture);
        }
        void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
                game.Press((char)27);
            else if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
                game.Press((char)13);
            else if (game.Editing)
            {
                foreach (char c in Input.inputString)
                    if (c != 13)
                        game.Press(c);
            }
            else
            {
                if (Input.GetKeyDown(KeyCode.B))
                    game.Press('b');
                if (Input.GetKeyDown(KeyCode.Tab))
                    game.Press((char)9);
                if (Input.GetKeyDown(KeyCode.H))
                    game.Press('h');
                if (Input.GetKeyDown(KeyCode.J))
                    game.Press('j');
                if (Input.GetKeyDown(KeyCode.G))
                    game.Press('g');
                if (Input.GetKeyDown(KeyCode.L))
                    game.Press('l');
                if (Input.GetKeyDown(KeyCode.P))
                    game.Press('p');
                if (Input.GetKeyDown(KeyCode.Space))
                    game.Press(' ');
            }
            Keys held = 0;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow))
                held |= Keys.Left;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow))
                held |= Keys.Right;
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow))
                held |= Keys.Up;
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow))
                held |= Keys.Down;
            game.Advance(Time.unscaledDeltaTime, held);
        }
        void OnGUI()
        {
            if (Event.current.type != EventType.Repaint)
                return;
            pond.Draw(game);
            for (int y = 0; y < Pond.Height; y++)
                for (int x = 0; x < Pond.Width; x++)
                {
                    int c = pond.Pixels[y * Pond.Width + x];
                    pixels[(Pond.Height - 1 - y) * Pond.Width + x] =
                        new Color32((byte)(c >> 16), (byte)(c >> 8), (byte)c, 255);
                }
            texture.SetPixels32(pixels);
            texture.Apply(false, false);
            float scale = Mathf.Min(Screen.width / (float)Pond.Width, Screen.height / (float)Pond.Height);
            float w = Pond.Width * scale, h = Pond.Height * scale;
            GUI.DrawTexture(new Rect((Screen.width - w) / 2, (Screen.height - h) / 2, w, h), texture);
        }
    }
}
