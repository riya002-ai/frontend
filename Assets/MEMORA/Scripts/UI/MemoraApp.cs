using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace Memora
{
    /// <summary>
    /// The whole app UI, built in code with Unity UI Toolkit. Cream and teal design matching the Figma mock-ups.
    /// Screens: Splash, Sign in / Create account, Home, Memories, Capture, Details, Memory View (AR), Nearby, Settings, Friends.
    /// Needs NativeCamera and NativeGallery (free plugins by yasirkula) for taking and saving photos/videos.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public partial class MemoraApp : MonoBehaviour
    {
        public ARMemoryController ar;
        public MemoraLocation location;

        VisualElement root;

        static readonly Color Cream = Hex("FAF7ED");
        static readonly Color Teal = Hex("176B68");
        static readonly Color TealSoft = Hex("DCEBE7");
        static readonly Color Ink = Hex("294451");
        static readonly Color Muted = Hex("7B8B8F");
        static readonly Color Line = Hex("E8E0CF");
        static readonly Color Paper = Hex("FFFEFA");
        static readonly Color Danger = Hex("AD554B");

        static Color Hex(string h) { Color c; ColorUtility.TryParseHtmlString("#" + h, out c); return c; }

        void Start()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.style.flexGrow = 1;
            location.Begin();
            ReminderService.Init();
            StartCoroutine(ReminderLoop());
            ShowSplash();
        }

        IEnumerator ReminderLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(15f);
                if (MemoraSettings.RemindersOn && location.HasFix) ReminderService.Check(location.Lat, location.Lon);
            }
        }

        IEnumerator After(float seconds, Action a) { yield return new WaitForSeconds(seconds); a(); }

        // =====================================================================
        //  Style helpers
        // =====================================================================
        static void Radius(VisualElement e, float r)
        {
            e.style.borderTopLeftRadius = r; e.style.borderTopRightRadius = r;
            e.style.borderBottomLeftRadius = r; e.style.borderBottomRightRadius = r;
        }

        static void Border(VisualElement e, float w, Color c)
        {
            e.style.borderTopWidth = w; e.style.borderBottomWidth = w; e.style.borderLeftWidth = w; e.style.borderRightWidth = w;
            e.style.borderTopColor = c; e.style.borderBottomColor = c; e.style.borderLeftColor = c; e.style.borderRightColor = c;
        }

        static void Pad(VisualElement e, float top, float right, float bottom, float left)
        {
            e.style.paddingTop = top; e.style.paddingRight = right; e.style.paddingBottom = bottom; e.style.paddingLeft = left;
        }

        static Label Txt(string s, int size, Color color, bool bold = false)
        {
            var l = new Label(s);
            l.style.fontSize = size;
            l.style.color = color;
            l.style.whiteSpace = WhiteSpace.Normal;
            if (bold) l.style.unityFontStyleAndWeight = FontStyle.Bold;
            return l;
        }

        static Label Eyebrow(string s)
        {
            var l = Txt(s, 24, Teal, true);
            l.style.letterSpacing = 4;
            l.style.marginBottom = 10;
            return l;
        }

        static Label H1(string s)
        {
            var l = Txt(s, 60, Ink, true);
            l.style.marginBottom = 8;
            return l;
        }

        static VisualElement Gap(float h) { var g = new VisualElement(); g.style.height = h; return g; }

        static VisualElement Card(float pad = 32f)
        {
            var c = new VisualElement();
            c.style.backgroundColor = Paper;
            Radius(c, 40);
            Border(c, 2, Line);
            Pad(c, pad, pad, pad, pad);
            c.style.marginBottom = 24;
            return c;
        }

        static Button MakeButton(string text, Action a, Color bg, Color fg, bool outlined = false)
        {
            var b = new Button(a) { text = text };
            b.style.height = 124;
            b.style.fontSize = 40;
            b.style.marginTop = 16; b.style.marginLeft = 0; b.style.marginRight = 0; b.style.marginBottom = 0;
            Radius(b, 62);
            b.style.backgroundColor = bg;
            b.style.color = fg;
            b.style.unityFontStyleAndWeight = FontStyle.Bold;
            Border(b, outlined ? 2 : 0, fg);
            return b;
        }

        static Button Primary(string t, Action a) { return MakeButton(t, a, Teal, Color.white); }
        static Button Secondary(string t, Action a) { return MakeButton(t, a, Paper, Teal, true); }
        static Button Ghost(string t, Action a) { return MakeButton(t, a, Color.clear, Muted); }

        TextField Input(string label, bool password = false, bool multiline = false)
        {
            var t = new TextField(label) { isPasswordField = password, multiline = multiline };
            t.style.flexDirection = FlexDirection.Column;
            t.style.marginBottom = 24;
            t.style.fontSize = 40;
            t.labelElement.style.color = Muted;
            t.labelElement.style.fontSize = 28;
            t.labelElement.style.minWidth = 0;
            t.labelElement.style.marginBottom = 8;
            t.labelElement.style.paddingLeft = 0;
            t.labelElement.style.unityFontStyleAndWeight = FontStyle.Bold;
            var inp = t.Q(className: "unity-base-text-field__input");
            if (inp != null)
            {
                inp.style.backgroundColor = Paper;
                inp.style.color = Ink;
                Radius(inp, 28);
                Border(inp, 2, Line);
                Pad(inp, 26, 30, 26, 30);
                inp.style.minHeight = multiline ? 220 : 100;
                inp.style.marginLeft = 0; inp.style.marginRight = 0;
            }
            return t;
        }

        // =====================================================================
        //  Page scaffolds
        // =====================================================================
        /// <summary>A scrolling page with an optional heading and the bottom tab bar. Add content to the returned element.</summary>
        VisualElement Scaffold(string tab, string eyebrow, string title, bool nav = true)
        {
            ar.Stop();
            root.Clear();
            var page = new VisualElement();
            page.style.flexGrow = 1;
            page.style.backgroundColor = Cream;
            root.Add(page);

            var scroll = new ScrollView();
            scroll.style.flexGrow = 1;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            Pad(scroll.contentContainer, 120, 48, 48, 48);
            page.Add(scroll);

            if (!string.IsNullOrEmpty(eyebrow)) scroll.Add(Eyebrow(eyebrow));
            if (!string.IsNullOrEmpty(title)) { scroll.Add(H1(title)); }
            if (nav) page.Add(TabBar(tab));
            return scroll;
        }

        VisualElement TabBar(string active)
        {
            var bar = new VisualElement();
            bar.style.flexDirection = FlexDirection.Row;
            bar.style.alignItems = Align.Center;
            bar.style.height = 180;
            bar.style.backgroundColor = Paper;
            bar.style.borderTopWidth = 2;
            bar.style.borderTopColor = Line;
            bar.style.paddingBottom = 30;
            bar.Add(Tab("home", "Home", active == "home", ShowHome));
            bar.Add(Tab("grid", "Memories", active == "gallery", ShowGallery));

            var mid = new VisualElement();
            mid.style.flexGrow = 1; mid.style.flexBasis = 0; mid.style.alignItems = Align.Center;
            var circle = new VisualElement();
            circle.style.width = 128; circle.style.height = 128;
            Radius(circle, 64);
            circle.style.backgroundColor = Teal;
            circle.style.alignItems = Align.Center; circle.style.justifyContent = Justify.Center;
            circle.style.marginTop = -50;
            Border(circle, 8, Cream);
            circle.Add(new MemoraIcon("camera", Color.white, 60));
            mid.Add(circle);
            mid.RegisterCallback<ClickEvent>(e => ShowCamera());
            bar.Add(mid);

            bar.Add(Tab("pin", "Nearby", active == "nearby", ShowNearby));
            bar.Add(Tab("sliders", "Settings", active == "settings", ShowSettings));
            return bar;
        }

        VisualElement Tab(string icon, string label, bool on, Action a)
        {
            var t = new VisualElement();
            t.style.alignItems = Align.Center;
            t.style.flexGrow = 1; t.style.flexBasis = 0;
            Color c = on ? Teal : Muted;
            t.Add(new MemoraIcon(icon, c, 58));
            var l = Txt(label, 24, c, on);
            l.style.marginTop = 6;
            t.Add(l);
            t.RegisterCallback<ClickEvent>(e => a());
            return t;
        }

        // =====================================================================
        //  Reusable pieces
        // =====================================================================
        VisualElement MemoryCard(MemoryRecord m, string chip = null, Action<MemoryRecord> onTap = null)
        {
            var card = Card(0);
            card.style.overflow = Overflow.Hidden;
            card.style.marginBottom = 32;

            VisualElement media;
            Texture2D tex = m.kind == "photo" ? PhotoUtil.LoadTexture(m.mediaPath) : null;
            if (tex != null)
            {
                var img = new Image { image = tex, scaleMode = ScaleMode.ScaleAndCrop };
                img.style.height = 440;
                media = img;
                card.Add(img);
            }
            else
            {
                var ph = new VisualElement();
                ph.style.height = 300;
                ph.style.backgroundColor = TealSoft;
                ph.style.alignItems = Align.Center; ph.style.justifyContent = Justify.Center;
                ph.Add(new MemoraIcon(m.kind == "video" ? "video" : "camera", Teal, 96));
                media = ph;
                card.Add(ph);
            }

            var body = new VisualElement();
            Pad(body, 28, 32, 28, 32);
            body.Add(Txt(string.IsNullOrEmpty(m.description) ? "Untitled memory" : m.description, 40, Ink, true));
            var meta = Txt(m.CreatedLocal.ToString("dd MMM yyyy, HH:mm", CultureInfo.InvariantCulture), 30, Muted);
            meta.style.marginTop = 8;
            body.Add(meta);
            if (!string.IsNullOrEmpty(m.address))
            {
                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row; row.style.alignItems = Align.Center; row.style.marginTop = 12;
                row.Add(new MemoraIcon("pin", Teal, 36));
                var a = Txt(m.address, 28, Muted);
                a.style.marginLeft = 8; a.style.flexShrink = 1;
                row.Add(a);
                body.Add(row);
            }
            if (chip != null)
            {
                var c = Txt(chip, 26, Teal, true);
                c.style.backgroundColor = TealSoft;
                Radius(c, 30);
                Pad(c, 10, 24, 10, 24);
                c.style.alignSelf = Align.FlexStart;
                c.style.marginTop = 16;
                body.Add(c);
            }
            if (onTap == null)
            {
                var relive = MakeButton("RELIVE IN AR", () => ShowMemoryView(m), Teal, Color.white);
                relive.style.height = 104;
                relive.style.fontSize = 34;
                relive.style.marginTop = 24;
                body.Add(relive);
            }
            card.Add(body);
            card.RegisterCallback<ClickEvent>(e =>
            {
                if (e.target is Button) return;
                if (onTap != null) onTap(m); else ShowMemoryView(m);
            });
            return card;
        }

        VisualElement Tile(string icon, string title, string sub, Action a)
        {
            var c = Card(32);
            c.style.flexGrow = 1; c.style.flexBasis = 0;
            var ring = new VisualElement();
            ring.style.width = 96; ring.style.height = 96;
            Radius(ring, 48);
            ring.style.backgroundColor = TealSoft;
            ring.style.alignItems = Align.Center; ring.style.justifyContent = Justify.Center;
            ring.style.marginBottom = 20;
            ring.Add(new MemoraIcon(icon, Teal, 52));
            c.Add(ring);
            c.Add(Txt(title, 34, Ink, true));
            var s = Txt(sub, 26, Muted);
            s.style.marginTop = 4;
            c.Add(s);
            c.RegisterCallback<ClickEvent>(e => a());
            return c;
        }

        VisualElement Empty(string icon, string title, string text, string cta, Action a)
        {
            var c = Card(48);
            c.style.alignItems = Align.Center;
            var ring = new VisualElement();
            ring.style.width = 140; ring.style.height = 140;
            Radius(ring, 70);
            ring.style.backgroundColor = TealSoft;
            ring.style.alignItems = Align.Center; ring.style.justifyContent = Justify.Center;
            ring.style.marginBottom = 28;
            ring.Add(new MemoraIcon(icon, Teal, 72));
            c.Add(ring);
            var t = Txt(title, 40, Ink, true);
            t.style.unityTextAlign = TextAnchor.MiddleCenter;
            c.Add(t);
            var d = Txt(text, 30, Muted);
            d.style.unityTextAlign = TextAnchor.MiddleCenter;
            d.style.marginTop = 10;
            c.Add(d);
            if (cta != null)
            {
                var b = Primary(cta, a);
                b.style.alignSelf = Align.Stretch; b.style.width = Length.Percent(100); b.style.marginTop = 32;
                c.Add(b);
            }
            return c;
        }

        // =====================================================================
        //  Screens
        // =====================================================================
        void ShowSplash()
        {
            ar.Stop();
            root.Clear();
            var p = new VisualElement();
            p.style.flexGrow = 1;
            p.style.backgroundColor = Teal;
            p.style.alignItems = Align.Center; p.style.justifyContent = Justify.Center;
            var mark = new VisualElement();
            mark.style.width = 200; mark.style.height = 200;
            Radius(mark, 100);
            mark.style.backgroundColor = Cream;
            mark.style.alignItems = Align.Center; mark.style.justifyContent = Justify.Center;
            mark.Add(Txt("M", 110, Teal, true));
            p.Add(mark);
            var name = Txt("MEMORA", 76, Color.white, true);
            name.style.letterSpacing = 12; name.style.marginTop = 48;
            p.Add(name);
            var tag = Txt("Capture. Store. Relive in AR.", 36, Hex("CFE3DF"));
            tag.style.marginTop = 16;
            p.Add(tag);
            root.Add(p);
            Action next = MemoraAccounts.Current != null ? (Action)ShowHome : ShowSignIn;
            StartCoroutine(After(1.8f, next));
        }

        // ---------- sign in / create account ----------
        void ShowSignIn() { ShowAuth(false); }

        void ShowAuth(bool isUp)
        {
            var s = Scaffold("", "", "", false);

            var brand = new VisualElement();
            brand.style.flexDirection = FlexDirection.Row; brand.style.alignItems = Align.Center; brand.style.marginBottom = 56;
            var mark = new VisualElement();
            mark.style.width = 84; mark.style.height = 84;
            Radius(mark, 42);
            mark.style.backgroundColor = Teal;
            mark.style.alignItems = Align.Center; mark.style.justifyContent = Justify.Center;
            mark.Add(Txt("M", 46, Color.white, true));
            brand.Add(mark);
            var bn = Txt("MEMORA", 38, Ink, true);
            bn.style.letterSpacing = 8; bn.style.marginLeft = 24;
            brand.Add(bn);
            s.Add(brand);

            s.Add(Eyebrow(isUp ? "START YOUR COLLECTION" : "WELCOME BACK"));
            s.Add(H1(isUp ? "Create your account" : "Sign in"));
            var sub = Txt(isUp ? "Keep your moments together and bring them back to life in your space." : "Pick up where you left off and relive your memories in AR.", 32, Muted);
            sub.style.marginBottom = 48;
            s.Add(sub);

            TextField name = null, confirm = null;
            if (isUp) { name = Input("NAME"); s.Add(name); }
            var email = Input("EMAIL"); s.Add(email);
            var pass = Input("PASSWORD", true); s.Add(pass);
            if (isUp) { confirm = Input("CONFIRM PASSWORD", true); s.Add(confirm); }

            var error = Txt("", 30, Danger, true);
            error.style.marginBottom = 8;
            s.Add(error);

            s.Add(Primary(isUp ? "CREATE ACCOUNT" : "SIGN IN", () =>
            {
                string err;
                if (isUp && pass.value != confirm.value) err = "Your passwords do not match.";
                else if (isUp) err = MemoraAccounts.Register(name.value, email.value, pass.value);
                else err = MemoraAccounts.SignIn(email.value, pass.value);
                if (err != null) { error.text = err; return; }
                ShowHome();
            }));
            s.Add(Secondary(isUp ? "I ALREADY HAVE AN ACCOUNT" : "CREATE A NEW ACCOUNT", () => ShowAuth(!isUp)));
            s.Add(Ghost("Continue as guest", ShowHome));
            var note = Txt("Accounts are saved on this phone only.", 26, Muted);
            note.style.unityTextAlign = TextAnchor.MiddleCenter; note.style.marginTop = 24;
            s.Add(note);
        }

        // ---------- home ----------
        void ShowHome()
        {
            var s = Scaffold("home", "", "");
            var who = MemoraAccounts.Current;
            string first = who != null ? who.name.Split(' ')[0] : "there";

            var head = new VisualElement();
            head.style.flexDirection = FlexDirection.Row; head.style.alignItems = Align.Center; head.style.justifyContent = Justify.SpaceBetween;
            head.style.marginBottom = 36;
            var left = new VisualElement();
            left.Add(Txt("Hello, " + first, 30, Muted));
            left.Add(Txt("Relive your moments", 56, Ink, true));
            head.Add(left);
            var av = new VisualElement();
            av.style.width = 104; av.style.height = 104;
            Radius(av, 52);
            av.style.backgroundColor = TealSoft;
            av.style.alignItems = Align.Center; av.style.justifyContent = Justify.Center;
            av.Add(new MemoraIcon("user", Teal, 52));
            av.RegisterCallback<ClickEvent>(e => ShowSettings());
            head.Add(av);
            s.Add(head);

            var all = MemoryStore.All;
            var hero = new VisualElement();
            hero.style.backgroundColor = Teal;
            Radius(hero, 48);
            Pad(hero, 40, 40, 40, 40);
            hero.style.marginBottom = 32;
            var hk = Txt("YOUR COLLECTION", 24, Hex("CFE3DF"), true);
            hk.style.letterSpacing = 4;
            hero.Add(hk);
            var hc = Txt(all.Count == 1 ? "1 memory" : all.Count + " memories", 68, Color.white, true);
            hc.style.marginTop = 8;
            hero.Add(hc);
            var hd = Txt("Place them back in the room with AR.", 32, Hex("CFE3DF"));
            hd.style.marginTop = 6;
            hero.Add(hd);
            hero.Add(MakeButton(all.Count == 0 ? "CAPTURE YOUR FIRST" : "RELIVE IN AR", all.Count == 0 ? (Action)ShowCamera : ShowRelive, Paper, Teal));
            s.Add(hero);

            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            var t1 = Tile("camera", "Capture", "Photo or video", ShowCamera);
            t1.style.marginRight = 24;
            row.Add(t1);
            row.Add(Tile("cube", "Relive in AR", "Photos and videos", ShowRelive));
            s.Add(row);

            var row2 = new VisualElement();
            row2.style.flexDirection = FlexDirection.Row;
            var t3 = Tile("pin", "Nearby", "Memories by place", ShowNearby);
            t3.style.marginRight = 24;
            row2.Add(t3);
            row2.Add(Tile("user", "Friends", "Share memories", ShowFriends));
            s.Add(row2);

            var rh = Txt("Recent memories", 40, Ink, true);
            rh.style.marginTop = 24; rh.style.marginBottom = 20;
            s.Add(rh);
            if (all.Count == 0)
                s.Add(Empty("camera", "No memories yet", "Capture a photo or video and it will appear here.", null, null));
            else
                for (int i = 0; i < Math.Min(3, all.Count); i++) s.Add(MemoryCard(all[i]));
        }

        // ---------- capture ----------
        void ShowCamera()
        {
            var s = Scaffold("capture", "NEW MEMORY", "Capture a moment");
            var sub = Txt("Take a photo or record a short video. You can add details next.", 32, Muted);
            sub.style.marginBottom = 40;
            s.Add(sub);
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            var photo = Tile("camera", "Take photo", "Capture a still", () => NativeCamera.TakePicture(path =>
            {
                if (!string.IsNullOrEmpty(path)) ShowDetails(path, "photo");
            }, 1600));
            photo.style.marginRight = 24;
            row.Add(photo);
            row.Add(Tile("video", "Record video", "A short clip", () => NativeCamera.RecordVideo(path =>
            {
                if (!string.IsNullOrEmpty(path)) ShowDetails(path, "video");
            })));
            s.Add(row);
        }

        void ShowDetails(string path, string kind)
        {
            var s = Scaffold("", "NEW MEMORY", "Add details", false);
            if (kind == "photo")
            {
                var tex = PhotoUtil.LoadTexture(path);
                if (tex != null)
                {
                    var img = new Image { image = tex, scaleMode = ScaleMode.ScaleAndCrop };
                    img.style.height = 520; img.style.marginBottom = 28;
                    Radius(img, 40);
                    s.Add(img);
                }
            }
            else
            {
                var ph = new VisualElement();
                ph.style.height = 300; ph.style.backgroundColor = TealSoft; Radius(ph, 40);
                ph.style.alignItems = Align.Center; ph.style.justifyContent = Justify.Center; ph.style.marginBottom = 28;
                ph.Add(new MemoraIcon("video", Teal, 96));
                s.Add(ph);
            }

            var when = Txt(DateTime.Now.ToString("dd MMM yyyy, HH:mm", CultureInfo.InvariantCulture), 32, Muted, true);
            when.style.marginBottom = 24;
            s.Add(when);

            var desc = Input("DESCRIPTION", false, true);
            s.Add(desc);

            var placeCard = Card(28);
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row; row.style.alignItems = Align.Center;
            row.Add(new MemoraIcon("pin", Teal, 44));
            var place = Txt(location.HasFix ? "Finding the place..." : "Location is off, so this will be saved without a place.", 30, Muted);
            place.style.marginLeft = 16; place.style.flexShrink = 1;
            row.Add(place);
            placeCard.Add(row);
            s.Add(placeCard);

            string address = null;
            if (location.HasFix)
                StartCoroutine(AddressLookup.Fetch(location.Lat, location.Lon, result =>
                {
                    address = result;
                    place.text = string.IsNullOrEmpty(result) ? "Place saved (address unavailable)." : result;
                }));

            s.Add(Primary("SAVE MEMORY", () => SaveMemory(path, kind, desc.value, address)));
            s.Add(Ghost("Cancel", ShowHome));
        }

        void SaveMemory(string path, string kind, string description, string address)
        {
            string stored = PhotoUtil.CopyIntoApp(path, kind == "photo" ? ".jpg" : ".mp4");
            var m = new MemoryRecord
            {
                id = Guid.NewGuid().ToString("N"),
                owner = MemoraAccounts.CurrentEmail ?? "",
                createdIso = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                kind = kind,
                mediaPath = stored,
                description = description ?? "",
                hasLocation = location.HasFix,
                latitude = location.Lat,
                longitude = location.Lon,
                address = address
            };
            MemoryStore.Add(m);
            string name = "MEMORA_" + DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            if (kind == "photo") NativeGallery.SaveImageToGallery(stored, "MEMORA", name + ".jpg");
            else NativeGallery.SaveVideoToGallery(stored, "MEMORA", name + ".mp4");
            ShowGallery();
        }

        // ---------- memories ----------
        void ShowGallery()
        {
            var all = MemoryStore.All;
            var s = Scaffold("gallery", "YOUR COLLECTION", "My memories");
            var sub = Txt(all.Count == 1 ? "1 saved memory" : all.Count + " saved memories", 30, Muted);
            sub.style.marginBottom = 32;
            s.Add(sub);
            if (all.Count == 0)
                s.Add(Empty("grid", "Nothing here yet", "Your saved photos and videos will be listed here.", "CAPTURE A MEMORY", ShowCamera));
            else
                foreach (var m in all) s.Add(MemoryCard(m));
        }

        // ---------- relive in AR (choose a photo or video) ----------
        void ShowRelive()
        {
            var all = MemoryStore.All;
            var s = Scaffold("", "AUGMENTED REALITY", "Relive in AR");
            var sub = Txt("Choose a photo or video and place it in your room.", 32, Muted);
            sub.style.marginBottom = 28;
            s.Add(sub);

            var how = Card(32);
            how.Add(Txt("How it works", 36, Ink, true));
            string[] steps =
            {
                "1.  Pick a memory below.",
                "2.  Move your phone slowly over a floor or table.",
                "3.  Tap the ring to place it, then walk around it.",
                "4.  Drag to move, pinch to resize, twist to rotate."
            };
            foreach (var line in steps)
            {
                var l = Txt(line, 30, Muted);
                l.style.marginTop = 10;
                how.Add(l);
            }
            s.Add(how);

            if (all.Count == 0)
                s.Add(Empty("cube", "Nothing to relive yet", "Capture a photo or video first.", "CAPTURE A MEMORY", ShowCamera));
            else
                foreach (var m in all) s.Add(MemoryCard(m, m.kind == "video" ? "Video" : "Photo"));
        }

        // ---------- friends ----------
        void ShowFriendsLocal()
        {
            var s = Scaffold("", "FRIENDS", "Your friends");
            var sub = Txt("Add friends, then share a memory with them from your phone.", 30, Muted);
            sub.style.marginBottom = 28;
            s.Add(sub);

            var add = Card(32);
            add.Add(Txt("Add a friend", 38, Ink, true));
            add.Add(Gap(20));
            var nm = Input("NAME");
            var ct = Input("EMAIL OR PHONE (OPTIONAL)");
            var err = Txt("", 28, Danger, true);
            err.style.marginBottom = 4;
            add.Add(nm); add.Add(ct); add.Add(err);
            add.Add(Primary("ADD FRIEND", () =>
            {
                string e = FriendStore.Add(nm.value, ct.value);
                if (e != null) { err.text = e; return; }
                ShowFriends();
            }));
            s.Add(add);

            var friends = FriendStore.All;
            if (friends.Count == 0)
            {
                s.Add(Empty("user", "No friends yet", "Add a friend above to start sharing memories.", null, null));
                return;
            }
            foreach (var f in friends)
            {
                var friend = f;
                var c = Card(32);
                var row = new VisualElement();
                row.style.flexDirection = FlexDirection.Row; row.style.alignItems = Align.Center;
                var av = new VisualElement();
                av.style.width = 96; av.style.height = 96;
                Radius(av, 48);
                av.style.backgroundColor = TealSoft;
                av.style.alignItems = Align.Center; av.style.justifyContent = Justify.Center;
                av.Add(Txt(friend.name.Substring(0, 1).ToUpperInvariant(), 44, Teal, true));
                row.Add(av);
                var info = new VisualElement();
                info.style.marginLeft = 24; info.style.flexShrink = 1;
                info.Add(Txt(friend.name, 38, Ink, true));
                if (!string.IsNullOrEmpty(friend.contact)) info.Add(Txt(friend.contact, 27, Muted));
                row.Add(info);
                c.Add(row);
                c.Add(Secondary("SHARE A MEMORY", () => ShowShareChooser(friend)));
                c.Add(Ghost("Remove", () => { FriendStore.Remove(friend.id); ShowFriends(); }));
                s.Add(c);
            }
        }

        void ShowShareChooser(Friend f)
        {
            var all = MemoryStore.All;
            var s = Scaffold("", "SHARE", "Share with " + f.name);
            var sub = Txt("Tap a memory to share it using your phone's share menu.", 30, Muted);
            sub.style.marginBottom = 28;
            s.Add(sub);
            if (all.Count == 0)
                s.Add(Empty("grid", "Nothing to share yet", "Capture a memory first.", "CAPTURE A MEMORY", ShowCamera));
            else
                foreach (var m in all) s.Add(MemoryCard(m, "Tap to share", x => ShareMemory(x, f.name)));
            s.Add(Ghost("Back to friends", ShowFriends));
        }

        void ShareMemory(MemoryRecord m, string friendName)
        {
            string what = string.IsNullOrEmpty(m.description) ? "a memory" : m.description;
            string hello = string.IsNullOrEmpty(friendName) ? "" : "Hi " + friendName + ", ";
            var share = new NativeShare().SetSubject("A memory from MEMORA").SetText(hello + "here is " + what + ", saved with MEMORA.");
            if (System.IO.File.Exists(m.mediaPath)) share.AddFile(m.mediaPath);
            share.Share();
        }

        // ---------- AR memory view ----------
        void ShowMemoryView(MemoryRecord m)
        {
            ar.Stop();
            ar.paused = false;
            root.Clear();
            var page = new VisualElement();
            page.style.flexGrow = 1;
            page.style.backgroundColor = Color.clear;
            page.style.justifyContent = Justify.SpaceBetween;
            Pad(page, 110, 40, 60, 40);
            root.Add(page);

            var pill = new VisualElement();
            pill.style.backgroundColor = new Color(0f, 0f, 0f, 0.6f);
            Radius(pill, 48);
            Pad(pill, 24, 36, 24, 36);
            var title = Txt("RELIVE IN AR", 24, Hex("CFE3DF"), true);
            title.style.letterSpacing = 4; title.style.marginBottom = 6;
            pill.Add(title);
            var status = Txt("", 32, Color.white, true);
            pill.Add(status);
            page.Add(pill);

            var bottom = new VisualElement();
            bool armed = false;
            Button del = null;
            del = MakeButton("DELETE MEMORY", () =>
            {
                if (!armed) { armed = true; del.text = "TAP AGAIN TO CONFIRM"; return; }
                MemoryStore.Delete(m.id);
                ShowGallery();
            }, Paper, Danger, true);

            var add = MakeButton("ADD MEMORY", () => ShowAddPicker(page), Teal, Color.white);
            var remove = MakeButton("REMOVE", () => ar.RemoveSelected(), Paper, Teal, true);
            var share = MakeButton("SHARE", () => ShareMemory(m, null), Paper, Teal, true);
            var back = MakeButton("BACK", ShowRelive, Teal, Color.white);
            foreach (var b in new[] { add, remove, share, back, del }) { b.style.height = 96; b.style.fontSize = 32; }

            var row1 = new VisualElement();
            row1.style.flexDirection = FlexDirection.Row;
            add.style.flexGrow = 1; add.style.flexBasis = 0; add.style.marginRight = 16;
            remove.style.flexGrow = 1; remove.style.flexBasis = 0;
            row1.Add(add); row1.Add(remove);

            var row2 = new VisualElement();
            row2.style.flexDirection = FlexDirection.Row;
            share.style.flexGrow = 1; share.style.flexBasis = 0; share.style.marginRight = 16;
            back.style.flexGrow = 1; back.style.flexBasis = 0;
            row2.Add(share); row2.Add(back);

            var playBtn = MakeButton("PLAY / PAUSE", () => ar.TogglePlaySelected(), Teal, Color.white);
            playBtn.style.height = 96;
            playBtn.style.fontSize = 32;
            bottom.Add(playBtn);
            var hereBtn = MakeButton("BRING HERE", () => ar.BringSelectedHere(), Paper, Teal, true);
            hereBtn.style.height = 96; hereBtn.style.fontSize = 32;
            bottom.Add(hereBtn);
            bottom.Add(row1);
            bottom.Add(row2);
            bottom.Add(del);
            page.Add(bottom);

            ar.Begin(m, text => status.text = text);
        }

        // Full-screen list to choose another memory to add into the AR room
        void ShowAddPicker(VisualElement page)
        {
            ar.paused = true;
            var overlay = new VisualElement();
            overlay.style.position = Position.Absolute;
            overlay.style.left = 0; overlay.style.right = 0; overlay.style.top = 0; overlay.style.bottom = 0;
            overlay.style.backgroundColor = Cream;

            var scroll = new ScrollView();
            scroll.style.flexGrow = 1;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            Pad(scroll.contentContainer, 120, 48, 48, 48);
            overlay.Add(scroll);

            scroll.Add(Eyebrow("AUGMENTED REALITY"));
            scroll.Add(H1("Add a memory"));

            var all = MemoryStore.All;
            if (all.Count == 0) scroll.Add(Txt("No memories yet.", 32, Muted));
            foreach (var mem in all)
            {
                scroll.Add(MemoryCard(mem, mem.kind == "video" ? "Video" : "Photo", picked =>
                {
                    overlay.RemoveFromHierarchy();
                    ar.paused = false;
                    ar.AddMemory(picked);
                }));
            }
            scroll.Add(Ghost("Cancel", () => { overlay.RemoveFromHierarchy(); ar.paused = false; }));
            page.Add(overlay);
        }

        // ---------- nearby ----------
        void ShowNearby()
        {
            var s = Scaffold("nearby", "NEARBY", "Memories by place");
            var sub = Txt("Memories saved with a location.", 30, Muted);
            sub.style.marginBottom = 32;
            s.Add(sub);
            int count = 0;
            foreach (var m in MemoryStore.All)
            {
                if (!m.hasLocation) continue;
                count++;
                string chip = null;
                if (location.HasFix)
                {
                    double d = MemoraLocation.DistanceMeters(location.Lat, location.Lon, m.latitude, m.longitude);
                    chip = d < 1000 ? d.ToString("0", CultureInfo.InvariantCulture) + " m away" : (d / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + " km away";
                }
                s.Add(MemoryCard(m, chip));
            }
            if (count == 0)
                s.Add(Empty("pin", "No places yet", "Save a memory with location turned on, and it will appear here.", "CAPTURE A MEMORY", ShowCamera));
        }

        // ---------- settings ----------
        VisualElement Switch(bool on, Action<bool> changed)
        {
            var track = new VisualElement();
            track.style.width = 120; track.style.height = 68;
            Radius(track, 34);
            track.style.backgroundColor = on ? Teal : Line;
            var knob = new VisualElement();
            knob.style.position = Position.Absolute;
            knob.style.width = 56; knob.style.height = 56; knob.style.top = 6;
            Radius(knob, 28);
            knob.style.backgroundColor = Color.white;
            knob.style.left = on ? 58 : 6;
            track.Add(knob);
            track.RegisterCallback<ClickEvent>(e =>
            {
                on = !on;
                track.style.backgroundColor = on ? Teal : Line;
                knob.style.left = on ? 58 : 6;
                changed(on);
            });
            return track;
        }

        void ShowSettings()
        {
            var s = Scaffold("settings", "YOUR APP", "Settings");

            var acct = MemoraAccounts.Current;
            var ac = Card(32);
            var arow = new VisualElement();
            arow.style.flexDirection = FlexDirection.Row; arow.style.alignItems = Align.Center;
            var av = new VisualElement();
            av.style.width = 112; av.style.height = 112;
            Radius(av, 56);
            av.style.backgroundColor = TealSoft;
            av.style.alignItems = Align.Center; av.style.justifyContent = Justify.Center;
            av.Add(acct != null ? (VisualElement)Txt(acct.name.Substring(0, 1).ToUpperInvariant(), 52, Teal, true) : new MemoraIcon("user", Teal, 56));
            arow.Add(av);
            var info = new VisualElement();
            info.style.marginLeft = 28; info.style.flexShrink = 1;
            info.Add(Txt(acct != null ? acct.name : "Guest", 40, Ink, true));
            info.Add(Txt(acct != null ? acct.email : "Your memories stay on this phone", 28, Muted));
            arow.Add(info);
            ac.Add(arow);
            ac.Add(acct != null
                ? Secondary("SIGN OUT", () => { MemoraAccounts.SignOut(); ShowSignIn(); })
                : Primary("SIGN IN", ShowSignIn));
            s.Add(ac);

            var rc = Card(32);
            var rrow = new VisualElement();
            rrow.style.flexDirection = FlexDirection.Row; rrow.style.alignItems = Align.Center; rrow.style.justifyContent = Justify.SpaceBetween;
            var rtxt = new VisualElement();
            rtxt.style.flexShrink = 1; rtxt.style.marginRight = 24;
            rtxt.Add(Txt("Location reminders", 38, Ink, true));
            rtxt.Add(Txt("Get a notification within 150 m of a saved memory.", 27, Muted));
            rrow.Add(rtxt);
            rrow.Add(Switch(MemoraSettings.RemindersOn, v => MemoraSettings.RemindersOn = v));
            rc.Add(rrow);
            rc.Add(Secondary("SEND TEST REMINDER", ReminderService.Test));
            s.Add(rc);

            var fc = Card(32);
            fc.Add(Txt("Friends", 38, Ink, true));
            fc.Add(Txt("Add friends and share a memory with them. Your memories stay private on this phone until you share one.", 27, Muted));
            fc.Add(Secondary("OPEN FRIENDS", ShowFriends));
            s.Add(fc);

            var about = Card(32);
            about.Add(Txt("About MEMORA", 38, Ink, true));
            var at = Txt("MEMORA is an augmented-reality app for keeping your photos and videos with their date, time and place, and reliving them in your own space.", 27, Muted);
            at.style.marginTop = 6;
            about.Add(at);
            var ver = Txt("Version 0.1.0", 26, Muted, true);
            ver.style.marginTop = 14;
            about.Add(ver);
            s.Add(about);
        }
    }
}