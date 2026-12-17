using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using Firebase.Auth;
using Firebase.Extensions;
using Firebase.Firestore;
using UnityEngine;
using UnityEngine.UIElements;

namespace Memora
{
    public class FriendLink
    {
        public string id;
        public string otherId;
        public string otherName;
        public string otherEmail;
        public string status;   // "pending" or "accepted"
        public bool incoming;   // true when the other person sent the request
    }

    public class BlockedUser
    {
        public string id;
        public string name;
        public string email;
    }

    public class ChatMessage
    {
        public string id;
        public string from;
        public string text;
        public DateTime? time;
    }

    /// <summary>A live connection to one chat. Call Stop() when the screen closes.</summary>
    public class ChatSession
    {
        readonly object gate = new object();
        List<ChatMessage> messages = new List<ChatMessage>();
        ListenerRegistration reg;
        int version;

        public int Version { get { lock (gate) { return version; } } }
        public List<ChatMessage> Messages { get { lock (gate) { return new List<ChatMessage>(messages); } } }

        internal void Start(string linkId)
        {
            var query = FirebaseFirestore.DefaultInstance
                .Collection("friendships").Document(linkId).Collection("messages")
                .OrderByDescending("createdAt").Limit(100);

            reg = query.Listen(snap =>
            {
                var list = new List<ChatMessage>();
                foreach (DocumentSnapshot d in snap.Documents)
                {
                    var m = new ChatMessage { id = d.Id, from = d.GetValue<string>("from"), text = d.GetValue<string>("text") };
                    try
                    {
                        if (d.ContainsField("createdAt"))
                            m.time = d.GetValue<Timestamp>("createdAt").ToDateTime().ToLocalTime();
                    }
                    catch (Exception) { /* time is still being set by the server */ }
                    list.Add(m);
                }
                list.Reverse();   // oldest first
                lock (gate) { messages = list; version++; }
            });
        }

        public void Stop()
        {
            if (reg != null) { reg.Stop(); reg = null; }
        }
    }

    /// <summary>Friend requests, chat, blocking, reporting and account deletion, stored in Cloud Firestore.</summary>
    public static class FriendService
    {
        static FirebaseFirestore Db { get { return FirebaseFirestore.DefaultInstance; } }

        static bool Failed(Task t) { return t.IsFaulted || t.IsCanceled; }

        static string Why(Task t)
        {
            string m = t.Exception == null ? "Cancelled." : t.Exception.GetBaseException().Message;
            Debug.LogWarning("Friends: " + m);
            if (m.Contains("PERMISSION_DENIED")) return "That is not allowed.";
            return "Something went wrong: " + m;
        }

        /// <summary>Saves my public profile (so friends can find me), then loads requests and friends.</summary>
        public static void Load(Action<List<FriendLink>, string> done)
        {
            var account = MemoraAccounts.Current;
            if (account == null) { done(null, "Please sign in first."); return; }
            string myId = FirebaseAuth.DefaultInstance.CurrentUser.UserId;

            var profile = new Dictionary<string, object> { { "uid", myId }, { "name", account.name } };
            Db.Collection("userEmails").Document(account.email.ToLowerInvariant()).SetAsync(profile).ContinueWithOnMainThread(save =>
            {
                if (Failed(save)) { done(null, Why(save)); return; }

                Db.Collection("friendships").WhereArrayContains("users", myId).GetSnapshotAsync().ContinueWithOnMainThread(q =>
                {
                    if (Failed(q)) { done(null, Why(q)); return; }

                    var links = new List<FriendLink>();
                    foreach (DocumentSnapshot d in q.Result.Documents)
                    {
                        bool incoming = d.GetValue<string>("to") == myId;
                        links.Add(new FriendLink
                        {
                            id = d.Id,
                            incoming = incoming,
                            status = d.GetValue<string>("status"),
                            otherId = d.GetValue<string>(incoming ? "from" : "to"),
                            otherName = d.GetValue<string>(incoming ? "fromName" : "toName"),
                            otherEmail = d.GetValue<string>(incoming ? "fromEmail" : "toEmail")
                        });
                    }
                    done(links, null);
                });
            });
        }

        public static void Send(string email, Action<string> done)
        {
            var account = MemoraAccounts.Current;
            if (account == null) { done("Please sign in first."); return; }
            string myId = FirebaseAuth.DefaultInstance.CurrentUser.UserId;
            string myEmail = account.email.ToLowerInvariant();

            email = (email ?? "").Trim().ToLowerInvariant();
            if (!email.Contains("@") || email.Contains("/")) { done("Enter your friend's email."); return; }
            if (email == myEmail) { done("That is your own email."); return; }

            Db.Collection("userEmails").Document(email).GetSnapshotAsync().ContinueWithOnMainThread(find =>
            {
                if (Failed(find)) { done(Why(find)); return; }
                if (!find.Result.Exists) { done("No user found. Ask them to sign in and open Friends once."); return; }

                string otherId = find.Result.GetValue<string>("uid");
                string otherName = find.Result.GetValue<string>("name");
                bool meFirst = string.CompareOrdinal(myId, otherId) < 0;
                string first = meFirst ? myId : otherId;
                string second = meFirst ? otherId : myId;
                DocumentReference link = Db.Collection("friendships").Document(first + "_" + second);

                link.GetSnapshotAsync().ContinueWithOnMainThread(old =>
                {
                    if (Failed(old)) { done(Why(old)); return; }
                    if (old.Result.Exists)
                    {
                        if (old.Result.GetValue<string>("status") == "accepted") done("You are already friends.");
                        else if (old.Result.GetValue<string>("from") == myId) done("Request already sent.");
                        else done("They already sent you a request. Accept it below.");
                        return;
                    }

                    var data = new Dictionary<string, object>
                    {
                        { "users", new List<object> { first, second } },
                        { "from", myId }, { "fromName", account.name }, { "fromEmail", myEmail },
                        { "to", otherId }, { "toName", otherName }, { "toEmail", email },
                        { "status", "pending" }
                    };
                    link.SetAsync(data).ContinueWithOnMainThread(w =>
                        done(Failed(w) ? "This request could not be sent." : null));
                });
            });
        }

        public static void Accept(string id, Action<string> done)
        {
            Db.Collection("friendships").Document(id).UpdateAsync("status", "accepted")
              .ContinueWithOnMainThread(t => done(Failed(t) ? Why(t) : null));
        }

        /// <summary>Declines a request, cancels one, or removes a friend.</summary>
        public static void Remove(string id, Action<string> done)
        {
            Db.Collection("friendships").Document(id).DeleteAsync()
              .ContinueWithOnMainThread(t => done(Failed(t) ? Why(t) : null));
        }

        // ---------- blocking and reporting ----------
        /// <summary>Blocks a person and removes the friendship or request with them (linkId may be null).</summary>
        public static void Block(string otherId, string name, string email, string linkId, Action<string> done)
        {
            var user = FirebaseAuth.DefaultInstance.CurrentUser;
            if (user == null) { done("Please sign in first."); return; }

            var data = new Dictionary<string, object>
            {
                { "blocker", user.UserId },
                { "blocked", otherId },
                { "blockedName", name ?? "" },
                { "blockedEmail", email ?? "" }
            };
            Db.Collection("blocks").Document(user.UserId + "_" + otherId).SetAsync(data).ContinueWithOnMainThread(t =>
            {
                if (Failed(t)) { done(Why(t)); return; }
                if (string.IsNullOrEmpty(linkId)) { done(null); return; }
                Remove(linkId, done);
            });
        }

        public static void LoadBlocked(Action<List<BlockedUser>, string> done)
        {
            var user = FirebaseAuth.DefaultInstance.CurrentUser;
            if (user == null) { done(null, "Please sign in first."); return; }

            Db.Collection("blocks").WhereEqualTo("blocker", user.UserId).GetSnapshotAsync().ContinueWithOnMainThread(q =>
            {
                if (Failed(q)) { done(null, Why(q)); return; }
                var list = new List<BlockedUser>();
                foreach (DocumentSnapshot d in q.Result.Documents)
                    list.Add(new BlockedUser { id = d.Id, name = d.GetValue<string>("blockedName"), email = d.GetValue<string>("blockedEmail") });
                done(list, null);
            });
        }

        public static void Unblock(string id, Action<string> done)
        {
            Db.Collection("blocks").Document(id).DeleteAsync()
              .ContinueWithOnMainThread(t => done(Failed(t) ? Why(t) : null));
        }

        /// <summary>Sends a report to the app owner, with the last 10 messages for context.</summary>
        public static void Report(FriendLink link, List<ChatMessage> recent, Action<string> done)
        {
            var user = FirebaseAuth.DefaultInstance.CurrentUser;
            if (user == null) { done("Please sign in first."); return; }

            var lines = new List<object>();
            int start = Math.Max(0, recent.Count - 10);
            for (int i = start; i < recent.Count; i++)
                lines.Add((recent[i].from == user.UserId ? "Reporter" : "Reported") + ": " + recent[i].text);

            var data = new Dictionary<string, object>
            {
                { "reporter", user.UserId },
                { "reportedId", link.otherId },
                { "reportedName", link.otherName },
                { "friendshipId", link.id },
                { "messages", lines },
                { "createdAt", FieldValue.ServerTimestamp }
            };
            Db.Collection("reports").AddAsync(data).ContinueWithOnMainThread(t => done(Failed(t) ? Why(t) : null));
        }

        // ---------- chat ----------
        public static ChatSession OpenChat(string linkId)
        {
            var session = new ChatSession();
            session.Start(linkId);
            return session;
        }

        public static void SendMessage(string linkId, string text, Action<string> done)
        {
            text = (text ?? "").Trim();
            if (text.Length == 0) { done(null); return; }
            if (text.Length > 1000) text = text.Substring(0, 1000);

            var account = MemoraAccounts.Current;
            var user = FirebaseAuth.DefaultInstance.CurrentUser;
            if (account == null || user == null) { done("Please sign in first."); return; }

            var data = new Dictionary<string, object>
            {
                { "from", user.UserId },
                { "fromName", account.name },
                { "text", text },
                { "createdAt", FieldValue.ServerTimestamp }
            };
            Db.Collection("friendships").Document(linkId).Collection("messages").AddAsync(data)
              .ContinueWithOnMainThread(t => done(Failed(t) ? Why(t) : null));
        }

        // ---------- delete account ----------
        /// <summary>
        /// Deletes the account for good: online profile, friendships, chat messages, blocks,
        /// the memories saved on this phone, and finally the sign-in itself.
        /// </summary>
        public static async void DeleteAccount(string password, Action<string> done)
        {
            var account = MemoraAccounts.Current;
            var user = FirebaseAuth.DefaultInstance.CurrentUser;
            if (account == null || user == null) { done("Please sign in first."); return; }
            if (string.IsNullOrEmpty(password)) { done("Enter your password to confirm."); return; }

            string myId = user.UserId;
            string email = account.email.ToLowerInvariant();

            try
            {
                var credential = EmailAuthProvider.GetCredential(email, password);
                await user.ReauthenticateAsync(credential);
            }
            catch (Exception)
            {
                done("Incorrect password.");
                return;
            }

            try
            {
                QuerySnapshot links = await Db.Collection("friendships").WhereArrayContains("users", myId).GetSnapshotAsync();
                foreach (DocumentSnapshot link in links.Documents)
                {
                    if (link.GetValue<string>("status") == "accepted")
                    {
                        QuerySnapshot msgs = await link.Reference.Collection("messages").GetSnapshotAsync();
                        foreach (DocumentSnapshot m in msgs.Documents) await m.Reference.DeleteAsync();
                    }
                    await link.Reference.DeleteAsync();
                }

                QuerySnapshot blocks = await Db.Collection("blocks").WhereEqualTo("blocker", myId).GetSnapshotAsync();
                foreach (DocumentSnapshot b in blocks.Documents) await b.Reference.DeleteAsync();

                await Db.Collection("userEmails").Document(email).DeleteAsync();

                // memories saved on this phone (must happen while still signed in)
                foreach (var memory in MemoryStore.All) MemoryStore.Delete(memory.id);

                await user.DeleteAsync();
                done(null);
            }
            catch (Exception e)
            {
                Debug.LogWarning("Delete account failed: " + e);
                done("Could not delete the account: " + e.GetBaseException().Message);
            }
        }
    }

    public partial class MemoraApp
    {
        // A quiet button that needs two taps, to avoid accidents
        Button Confirm(string text, string again, Action act)
        {
            bool armed = false;
            Button b = null;
            b = Ghost(text, () =>
            {
                if (!armed) { armed = true; b.text = again; return; }
                armed = false;
                b.text = text;
                act();
            });
            return b;
        }

        // =====================================================================
        //  Friends screen
        // =====================================================================
        void ShowFriends()
        {
            var s = Scaffold("", "FRIENDS", "Your friends");
            if (MemoraAccounts.Current == null)
            {
                s.Add(Empty("user", "Sign in to add friends", "Friends need an account.", "SIGN IN", ShowSignIn));
                return;
            }

            var add = Card(32);
            add.Add(Txt("Add a friend", 38, Ink, true));
            add.Add(Gap(20));
            var email = Input("FRIEND'S EMAIL");
            var message = Txt("", 28, Teal, true);
            var body = new VisualElement();
            add.Add(email);
            add.Add(message);
            add.Add(Primary("SEND REQUEST", () =>
            {
                message.style.color = Teal;
                message.text = "Sending...";
                FriendService.Send(email.value, error =>
                {
                    message.style.color = error == null ? Teal : Danger;
                    message.text = error ?? "Request sent.";
                    if (error == null) FillFriends(body);
                });
            }));
            s.Add(add);
            s.Add(Secondary("REFRESH", ShowFriends));
            s.Add(body);
            FillFriends(body);
        }

        void FillFriends(VisualElement body)
        {
            body.Clear();
            body.Add(Txt("Loading...", 30, Muted));
            FriendService.Load((links, error) =>
            {
                body.Clear();
                if (error != null) { body.Add(Txt(error, 28, Danger, true)); return; }

                if (links.Count == 0)
                {
                    body.Add(Empty("user", "No friends yet", "Send a request to start.", null, null));
                }
                else
                {
                    AddSection(body, "Friend requests", links, l => l.status == "pending" && l.incoming);
                    AddSection(body, "Friends", links, l => l.status == "accepted");
                    AddSection(body, "Sent requests", links, l => l.status == "pending" && !l.incoming);
                }

                FriendService.LoadBlocked((blocked, err) =>
                {
                    if (err == null) AddBlockedSection(body, blocked);
                });
            });
        }

        void AddSection(VisualElement body, string title, List<FriendLink> links, Predicate<FriendLink> match)
        {
            var found = links.FindAll(match);
            if (found.Count == 0) return;
            var heading = Txt(title, 40, Ink, true);
            heading.style.marginTop = 32; heading.style.marginBottom = 20;
            body.Add(heading);

            foreach (var item in found)
            {
                var link = item;
                var card = Card(32);
                card.Add(Txt(link.otherName, 38, Ink, true));
                card.Add(Txt(link.otherEmail, 27, Muted));
                Action<string> after = error =>
                {
                    if (error != null) card.Add(Txt(error, 26, Danger, true));
                    else FillFriends(body);
                };
                Action blockThem = () => FriendService.Block(link.otherId, link.otherName, link.otherEmail, link.id, after);

                if (link.status == "accepted")
                {
                    card.Add(Primary("CHAT", () => ShowChat(link)));
                    card.Add(Secondary("SHARE A MEMORY", () => ShowShareChooser(new Friend { name = link.otherName })));
                    card.Add(Ghost("Remove friend", () => FriendService.Remove(link.id, after)));
                    card.Add(Confirm("Block", "TAP AGAIN TO BLOCK", blockThem));
                }
                else if (link.incoming)
                {
                    card.Add(Primary("ACCEPT", () => FriendService.Accept(link.id, after)));
                    card.Add(Ghost("Decline", () => FriendService.Remove(link.id, after)));
                    card.Add(Confirm("Block", "TAP AGAIN TO BLOCK", blockThem));
                }
                else
                {
                    card.Add(Ghost("Cancel request", () => FriendService.Remove(link.id, after)));
                }
                body.Add(card);
            }
        }

        void AddBlockedSection(VisualElement body, List<BlockedUser> blocked)
        {
            if (blocked == null || blocked.Count == 0) return;
            var heading = Txt("Blocked people", 40, Ink, true);
            heading.style.marginTop = 32; heading.style.marginBottom = 20;
            body.Add(heading);

            foreach (var item in blocked)
            {
                var person = item;
                var card = Card(32);
                card.Add(Txt(person.name, 38, Ink, true));
                card.Add(Txt(person.email, 27, Muted));
                card.Add(Secondary("UNBLOCK", () => FriendService.Unblock(person.id, err =>
                {
                    if (err != null) card.Add(Txt(err, 26, Danger, true));
                    else FillFriends(body);
                })));
                body.Add(card);
            }
        }

        // =====================================================================
        //  Chat screen
        // =====================================================================
        void ShowChat(FriendLink link)
        {
            ar.Stop();
            root.Clear();

            var page = new VisualElement();
            page.style.flexGrow = 1;
            page.style.backgroundColor = Cream;
            Pad(page, 110, 0, 24, 0);
            root.Add(page);

            var session = FriendService.OpenChat(link.id);
            page.RegisterCallback<DetachFromPanelEvent>(e => session.Stop());

            var error = Txt("", 26, Danger, true);
            error.style.marginLeft = 40; error.style.marginRight = 40;

            // header
            var head = new VisualElement();
            head.style.flexDirection = FlexDirection.Row;
            head.style.alignItems = Align.Center;
            Pad(head, 0, 40, 0, 40);
            var back = Ghost("< BACK", ShowFriends);
            back.style.width = 240; back.style.marginTop = 0;
            head.Add(back);
            var title = Txt(link.otherName, 44, Ink, true);
            title.style.marginLeft = 16;
            head.Add(title);
            page.Add(head);

            // report and block
            var tools = new VisualElement();
            tools.style.flexDirection = FlexDirection.Row;
            Pad(tools, 0, 40, 8, 40);
            var report = Confirm("Report", "TAP AGAIN TO REPORT", () =>
            {
                FriendService.Report(link, session.Messages, err =>
                {
                    error.style.color = err == null ? Teal : Danger;
                    error.text = err ?? "Report sent. Thank you.";
                });
            });
            var block = Confirm("Block", "TAP AGAIN TO BLOCK", () =>
            {
                FriendService.Block(link.otherId, link.otherName, link.otherEmail, link.id, err =>
                {
                    if (err == null) ShowFriends();
                    else { error.style.color = Danger; error.text = err; }
                });
            });
            report.style.marginTop = 0; block.style.marginTop = 0;
            report.style.height = 90; block.style.height = 90;
            report.style.fontSize = 30; block.style.fontSize = 30;
            report.style.flexGrow = 1; block.style.flexGrow = 1;
            tools.Add(report);
            tools.Add(block);
            page.Add(tools);

            // messages
            var scroll = new ScrollView();
            scroll.style.flexGrow = 1;
            scroll.verticalScrollerVisibility = ScrollerVisibility.Hidden;
            Pad(scroll.contentContainer, 16, 40, 16, 40);
            page.Add(scroll);

            page.Add(error);

            // typing row
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            Pad(row, 0, 40, 0, 40);

            var box = Input("");
            box.labelElement.style.display = DisplayStyle.None;
            box.maxLength = 1000;
            box.style.flexGrow = 1;
            box.style.marginBottom = 0;
            box.style.marginRight = 16;

            var send = Primary("SEND", () =>
            {
                string text = box.value;
                if (string.IsNullOrWhiteSpace(text)) return;
                box.value = "";
                error.text = "";
                FriendService.SendMessage(link.id, text, err =>
                {
                    if (err != null) { error.style.color = Danger; error.text = err; }
                });
            });
            send.style.width = 240; send.style.height = 100; send.style.marginTop = 0;

            row.Add(box);
            row.Add(send);
            page.Add(row);

            // redraw whenever new messages arrive
            int shown = -1;
            page.schedule.Execute(() =>
            {
                int v = session.Version;
                if (v == shown) return;
                shown = v;

                string myId = FirebaseAuth.DefaultInstance.CurrentUser.UserId;
                scroll.contentContainer.Clear();
                if (v == 0)
                {
                    scroll.Add(Txt("Loading...", 30, Muted));
                    return;
                }
                var messages = session.Messages;
                if (messages.Count == 0) scroll.Add(Txt("No messages yet. Say hello!", 30, Muted));
                foreach (var m in messages) scroll.Add(Bubble(m, m.from == myId));

                scroll.schedule.Execute(() =>
                {
                    int count = scroll.contentContainer.childCount;
                    if (count > 0) scroll.ScrollTo(scroll.contentContainer[count - 1]);
                }).ExecuteLater(60);
            }).Every(250);
        }

        VisualElement Bubble(ChatMessage m, bool mine)
        {
            var wrap = new VisualElement();
            wrap.style.alignItems = mine ? Align.FlexEnd : Align.FlexStart;
            wrap.style.marginBottom = 16;

            var b = new VisualElement();
            b.style.backgroundColor = mine ? Teal : TealSoft;
            Radius(b, 36);
            Pad(b, 20, 28, 16, 28);
            b.style.maxWidth = Length.Percent(80);
            b.Add(Txt(m.text, 34, mine ? Color.white : Ink));
            if (m.time.HasValue)
            {
                var t = Txt(m.time.Value.ToString("HH:mm", CultureInfo.InvariantCulture), 22, mine ? Hex("CFE3DF") : Muted);
                t.style.marginTop = 4;
                b.Add(t);
            }
            wrap.Add(b);
            return wrap;
        }

        // =====================================================================
        //  Delete account (shown in Settings)
        // =====================================================================
        void AddDeleteAccountCard(VisualElement s)
        {
            var c = Card(32);
            c.Add(Txt("Delete account", 38, Danger, true));
            var info = Txt("This permanently deletes your account, friends, chats and the memories saved on this phone. It cannot be undone.", 27, Muted);
            info.style.marginTop = 6;
            c.Add(info);
            c.Add(Gap(16));

            var password = Input("PASSWORD", true);
            c.Add(password);
            var msg = Txt("", 28, Danger, true);
            c.Add(msg);

            bool armed = false;
            Button del = null;
            del = MakeButton("DELETE MY ACCOUNT", () =>
            {
                if (!armed) { armed = true; del.text = "TAP AGAIN TO DELETE FOR EVER"; return; }
                msg.text = "Deleting...";
                FriendService.DeleteAccount(password.value, err =>
                {
                    if (err != null)
                    {
                        msg.text = err;
                        armed = false;
                        del.text = "DELETE MY ACCOUNT";
                        return;
                    }
                    ShowSignIn();
                });
            }, Paper, Danger, true);
            c.Add(del);
            s.Add(c);
        }
    }
}
