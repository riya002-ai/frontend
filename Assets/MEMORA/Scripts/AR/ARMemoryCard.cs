using System;
using System.IO;
using UnityEngine;
using UnityEngine.Video;

namespace Memora
{
    public class ARMemoryCard : MonoBehaviour
    {
        // Called when a photo or video can't be shown, so the app can display the reason on screen
        public Action<string> OnError;

        float baseY;
        RenderTexture rt;
        VideoPlayer player;
        Material frameMat;

        static readonly Color FrameNormal = new Color(0.96f, 0.95f, 0.92f);
        static readonly Color FrameSelected = new Color(0.55f, 0.85f, 0.80f);

        public float Size { get { return transform.localScale.x; } }

        public void SetSize(float s)
        {
            transform.localScale = Vector3.one * Mathf.Clamp(s, 0.4f, 4f);
        }

        public void MoveTo(Vector3 p)
        {
            transform.position = p;
            baseY = p.y;
        }

        // Tap on a video card to play or pause it
        public void TogglePlay()
        {
            if (player == null || !player.isPrepared) return;
            if (player.isPlaying) player.Pause(); else player.Play();
        }

        public void SetSelected(bool on)
        {
            if (frameMat != null) frameMat.color = on ? FrameSelected : FrameNormal;
        }

        void Report(string msg)
        {
            Debug.LogError("Memora: " + msg);
            if (OnError != null) OnError(msg);
        }

        static Material MakeMat(string shaderName, Color? color = null)
        {
            var sh = Shader.Find(shaderName);
            if (sh == null) sh = Shader.Find("Sprites/Default");
            var mat = new Material(sh);
            if (color.HasValue) mat.color = color.Value;
            return mat;
        }

        static void Fit(Transform t, float aspect)
        {
            float w = aspect >= 1f ? 0.30f : 0.30f * aspect;
            float h = aspect >= 1f ? 0.30f / aspect : 0.30f;
            t.localScale = new Vector3(w, h, 1f);
        }

        // Decide photo or video: use the saved kind, and fall back to the file extension
        static bool IsVideo(MemoryRecord m)
        {
            if (string.Equals(m.kind, "video", StringComparison.OrdinalIgnoreCase)) return true;
            if (string.Equals(m.kind, "photo", StringComparison.OrdinalIgnoreCase)) return false;
            string ext = string.IsNullOrEmpty(m.mediaPath) ? "" : Path.GetExtension(m.mediaPath).ToLowerInvariant();
            return ext == ".mp4" || ext == ".mov" || ext == ".3gp" || ext == ".webm" || ext == ".mkv" || ext == ".m4v";
        }

        public void Build(MemoryRecord m)
        {
            var frame = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(frame.GetComponent<Collider>());
            frame.transform.SetParent(transform, false);
            frame.transform.localScale = new Vector3(0.34f, 0.40f, 1f);
            frameMat = MakeMat("Unlit/Color", FrameNormal);
            frame.GetComponent<Renderer>().material = frameMat;

            var photo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(photo.GetComponent<Collider>());
            photo.transform.SetParent(transform, false);
            photo.transform.localPosition = new Vector3(0f, 0.03f, -0.002f);
            var mat = MakeMat("Unlit/Texture");
            photo.GetComponent<Renderer>().material = mat;
            Fit(photo.transform, 1f);

            // invisible box so the card can be tapped and selected
            var box = gameObject.AddComponent<BoxCollider>();
            box.size = new Vector3(0.34f, 0.40f, 0.05f);

            baseY = transform.position.y;

            if (m == null) { Report("this memory is empty"); return; }

            if (string.IsNullOrEmpty(m.mediaPath) || !File.Exists(m.mediaPath))
            {
                Report("file not found: " + m.mediaPath);
                return;
            }

            if (IsVideo(m))
            {
                BuildVideo(m, photo, mat);
            }
            else
            {
                var tex = PhotoUtil.LoadTexture(m.mediaPath);
                if (tex != null)
                {
                    mat.mainTexture = tex;
                    Fit(photo.transform, tex.width / (float)tex.height);
                }
                else Report("could not read photo " + m.mediaPath);
            }
        }

        // How many degrees a phone recorded the video turned (0, 90, 180, 270). Vertical videos are 90 or 270.
        static int VideoRotation(string path)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                var props = NativeGallery.GetVideoProperties(path);
                int r = (int)Mathf.Round((float)props.rotation);
                return ((r % 360) + 360) % 360;
            }
            catch (Exception e) { Debug.LogWarning("Memora: could not read video rotation: " + e.Message); }
#endif
            return 0;
        }

        void BuildVideo(MemoryRecord m, GameObject photo, Material mat)
        {
            int rotation = VideoRotation(m.mediaPath);

            var vp = photo.AddComponent<VideoPlayer>();
            player = vp;
            vp.playOnAwake = false;
            vp.source = VideoSource.Url;
            vp.url = "file://" + m.mediaPath;
            vp.isLooping = true;
            vp.skipOnDrop = true;
            vp.audioOutputMode = VideoAudioOutputMode.Direct;
            vp.renderMode = VideoRenderMode.RenderTexture;

            // placeholder target so the player always has somewhere to draw; resized when the real size is known
            rt = new RenderTexture(1280, 720, 0);
            vp.targetTexture = rt;

            vp.errorReceived += (p, msg) => Report("video: " + msg);
            vp.prepareCompleted += p =>
            {
                if (photo == null) return; // card was removed while the video was loading

                int w = (int)p.width, h = (int)p.height;
                if (w <= 0 || h <= 0) { w = 1280; h = 720; }

                if (rt == null || rt.width != w || rt.height != h)
                {
                    var old = rt;
                    rt = new RenderTexture(w, h, 0);
                    p.targetTexture = rt;
                    if (old != null) old.Release();
                }
                mat.mainTexture = rt;

                // Phones store vertical videos as sideways frames plus a "turn me" note. Unity ignores the note, so we turn it ourselves.
                bool quarterTurn = rotation == 90 || rotation == 270;
                bool alreadyUpright = quarterTurn && h > w;
                bool turn = rotation != 0 && !alreadyUpright;

                float shownAspect = (turn && quarterTurn) ? h / (float)w : w / (float)h;
                Fit(photo.transform, shownAspect);
                if (turn)
                {
                    if (quarterTurn)
                    {
                        var sc = photo.transform.localScale;
                        photo.transform.localScale = new Vector3(sc.y, sc.x, 1f);
                    }
                    // if the video appears upside down, change -rotation to rotation
                    photo.transform.localRotation = Quaternion.Euler(0f, 0f, -rotation);
                }

                // Start paused on the first frame; the user taps the card to play
                p.sendFrameReadyEvents = true;
                VideoPlayer.FrameReadyEventHandler first = null;
                first = (pl, frame) =>
                {
                    pl.Pause();
                    pl.frameReady -= first;
                    pl.sendFrameReadyEvents = false;
                };
                p.frameReady += first;
                p.SetDirectAudioVolume(0, 1f);
                p.Play();
            };
            vp.Prepare();
        }

        void Update()
        {
            var p = transform.position;
            p.y = baseY + Mathf.Sin(Time.time * 1.5f) * 0.01f;
            transform.position = p;
        }

        void OnDestroy()
        {
            if (rt != null) rt.Release();
        }
    }
}
