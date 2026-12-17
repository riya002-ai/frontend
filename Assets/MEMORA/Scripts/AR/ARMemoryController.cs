using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;

namespace Memora
{
    /// <summary>
    /// Places memories floating in the air in front of the camera. No floor is needed.
    /// Tap = place. Drag = move in any direction. Pinch = size. Twist = rotate. Tap a video = play/pause.
    /// </summary>
    [RequireComponent(typeof(ARRaycastManager))]
    public class ARMemoryController : MonoBehaviour
    {
        public ARPlaneManager planes;   // kept so the existing scene setup still works; no longer needed
        public Camera arCamera;
        public bool paused;

        struct Tch { public Vector2 pos; public bool began; }

        readonly List<ARMemoryCard> cards = new List<ARMemoryCard>();
        readonly Tch[] touchBuf = new Tch[5];
        ARMemoryCard selected;
        MemoryRecord current;
        Action<string> status;
        bool active, placing, dragging, ignoring;
        int prevCount;
        float prevDist = -1f, prevAngle;
        string lastError = "";
        ARMemoryCard tapCard;
        Vector2 tapPos;
        float tapTime;

        const float BottomZone = 0.30f;     // touches in the bottom 30% are for the buttons
        const float PlaceDistance = 1.0f;   // metres in front of the camera
        const float StartSize = 2.0f;       // about 50 cm wide; pinch to resize (0.4 - 4)

        // Start a new AR view with the first memory
        public void Begin(MemoryRecord memory, Action<string> statusCallback)
        {
            Stop();
            lastError = "";
            current = memory; status = statusCallback;
            placing = true; active = true;
        }

        // Add one more memory to the same room
        public void AddMemory(MemoryRecord memory)
        {
            current = memory;
            lastError = "";
            placing = true;
            active = true;
        }

        bool cameraFixed;

        void FixCamera()
        {
            if (cameraFixed) return;
            var cm = FindObjectOfType<ARCameraManager>();
            if (cm != null)
            {
                var found = cm.GetComponent<Camera>();
                if (found != null) arCamera = found;
            }
            cameraFixed = true;
        }

        public void BringSelectedHere()
        {
            var c = selected;
            if (c == null && cards.Count > 0) c = cards[cards.Count - 1];
            if (c == null || arCamera == null) return;
            Transform cam = arCamera.transform;
            c.SetSize(StartSize);
            c.transform.rotation = cam.rotation;
            c.MoveTo(cam.position + cam.forward * PlaceDistance);
        }

        public void TogglePlaySelected()
        {
            var c = selected;
            if (c == null && cards.Count > 0) c = cards[cards.Count - 1];
            if (c != null) c.TogglePlay();
        }

        public void RemoveSelected()
        {
            if (selected == null && cards.Count > 0) selected = cards[cards.Count - 1];
            if (selected == null) return;
            var gone = selected;
            cards.Remove(gone);
            Destroy(gone.gameObject);
            selected = null;
            if (cards.Count > 0) Select(cards[cards.Count - 1]);
        }

        public void Stop()
        {
            active = false; placing = false; dragging = false; paused = false;
            foreach (var c in cards) if (c != null) Destroy(c.gameObject);
            cards.Clear();
            selected = null;
        }

        // Reads touches with both the old and the new Unity input system
        static int GetTouches(Tch[] buf)
        {
            int n = 0;
#if ENABLE_INPUT_SYSTEM
            var ts = UnityEngine.InputSystem.Touchscreen.current;
            if (ts != null)
            {
                foreach (var t in ts.touches)
                {
                    if (!t.press.isPressed) continue;
                    if (n >= buf.Length) break;
                    buf[n].pos = t.position.ReadValue();
                    buf[n].began = t.press.wasPressedThisFrame;
                    n++;
                }
            }
#else
            for (int i = 0; i < Input.touchCount && n < buf.Length; i++)
            {
                var t = Input.GetTouch(i);
                buf[n].pos = t.position;
                buf[n].began = t.phase == TouchPhase.Began;
                n++;
            }
#endif
            return n;
        }

        void Update()
        {
            if (!active || paused) return;
            FixCamera();
            if (arCamera == null) { Say("ERROR: Ar Camera field is empty"); return; }

            int n = GetTouches(touchBuf);
            if (n > 0 && prevCount == 0) ignoring = touchBuf[0].pos.y < Screen.height * BottomZone;
            prevCount = n;
            bool inputOk = n > 0 && !ignoring;

            if (placing) PlacingUpdate(inputOk && n == 1 && touchBuf[0].began);
            else EditUpdate(n, inputOk);
        }

        // ---------- placing a card in the air ----------
        void PlacingUpdate(bool tapped)
        {
            string tracking = ARSession.state == ARSessionState.SessionTracking
                ? ""
                : "\nMove your phone slowly to start tracking (" + ARSession.state + ")";
            Say("Tap anywhere to place your memory in front of you" + tracking + lastError);

            if (tapped && ARSession.state == ARSessionState.SessionTracking) Place();
        }

        void Place()
        {
            GameObject go = null;
            try
            {
                Transform cam = arCamera.transform;
                Vector3 pos = cam.position + cam.forward * PlaceDistance;

                go = new GameObject("MemoryCard");
                go.transform.position = pos;

                // face the camera but stay upright
                Vector3 away = pos - cam.position;
                away.y = 0f;
                go.transform.rotation = cam.rotation;

                var card = go.AddComponent<ARMemoryCard>();
                card.SetSize(StartSize);

                // any problem loading the photo or video is shown in the on-screen status line
                card.OnError = msg => { lastError = "\nERROR: " + msg; };
                lastError = "";

                card.Build(current);
                cards.Add(card);
                Select(card);
                placing = false;
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                if (go != null) Destroy(go);
                lastError = "\nERROR: " + e.Message;
            }
        }

        // ---------- move, resize, rotate ----------
        void EditUpdate(int n, bool inputOk)
        {
            Say("Memories: " + cards.Count + "\nDrag: move anywhere  |  Pinch: size  |  Twist: rotate" + lastError);

            if (!inputOk)
            {
                // finger lifted quickly without moving = a tap: play/pause a video card
                if (tapCard != null && Time.time - tapTime < 0.4f) tapCard.TogglePlay();
                tapCard = null;
                dragging = false; prevDist = -1f; return;
            }

            if (n == 1)
            {
                prevDist = -1f;
                var t = touchBuf[0];
                if (t.began)
                {
                    var c = PickCard(t.pos);
                    if (c != null) { Select(c); dragging = true; tapCard = c; tapPos = t.pos; tapTime = Time.time; }
                    else { dragging = false; tapCard = null; }
                }
                else if (dragging && selected != null)
                {
                    if (Vector2.Distance(t.pos, tapPos) > 25f) tapCard = null;   // it was a drag, not a tap
                    MoveSelected(t.pos);
                }
            }
            else
            {
                dragging = false;
                tapCard = null;
                if (selected == null && cards.Count > 0) Select(cards[cards.Count - 1]);
                if (selected == null) return;

                Vector2 a = touchBuf[0].pos, b = touchBuf[1].pos;
                float dist = Vector2.Distance(a, b);
                float ang = Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg;
                if (prevDist > 0f)
                {
                    selected.SetSize(selected.Size * (dist / prevDist));
                    // if the twist turns the wrong way, change -Mathf.DeltaAngle to Mathf.DeltaAngle
                    selected.transform.Rotate(-arCamera.transform.forward, Mathf.DeltaAngle(prevAngle, ang), Space.World);
                }
                prevDist = dist;
                prevAngle = ang;
            }
        }

        void Select(ARMemoryCard c)
        {
            if (selected != null) selected.SetSelected(false);
            selected = c;
            if (selected != null) selected.SetSelected(true);
        }

        ARMemoryCard PickCard(Vector2 screenPos)
        {
            var ray = arCamera.ScreenPointToRay(screenPos);
            var all = Physics.RaycastAll(ray, 20f);
            float best = float.MaxValue;
            ARMemoryCard bestCard = null;
            foreach (var h in all)
            {
                var c = h.collider.GetComponentInParent<ARMemoryCard>();
                if (c != null && h.distance < best) { best = h.distance; bestCard = c; }
            }
            if (bestCard != null) return bestCard;

            // missed: take the card closest to the finger on screen (within ~15% of screen height)
            float bestPx = Screen.height * 0.15f;
            foreach (var c in cards)
            {
                if (c == null) continue;
                Vector3 sp = arCamera.WorldToScreenPoint(c.transform.position);
                if (sp.z <= 0f) continue;
                float d = Vector2.Distance(new Vector2(sp.x, sp.y), screenPos);
                if (d < bestPx) { bestPx = d; bestCard = c; }
            }
            return bestCard;
        }

        // Slide the card anywhere on a flat level facing the camera, so it keeps its distance
        void MoveSelected(Vector2 screenPos)
        {
            Vector3 cur = selected.transform.position;
            var level = new Plane(-arCamera.transform.forward, cur);
            var ray = arCamera.ScreenPointToRay(screenPos);
            float dist;
            if (level.Raycast(ray, out dist)) selected.MoveTo(ray.GetPoint(dist));
        }

        void Say(string s) { if (status != null) status(s); }
    }
}