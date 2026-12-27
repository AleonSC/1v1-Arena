using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Steamworks;
using UnityEngine;

/// <summary>A friend on Steam who can be asked over.</summary>
public struct SteamFriend
{
    public ulong Id;
    public string Name;
    /// <summary>They have this game open (or, for as long as we use Valve's test app, somebody else's test).</summary>
    public bool Playing;
}

/// <summary>
/// Playing with Steam friends: who's there, asking them over, seeing whose room is open, and the line to them. Steam finds the way
/// between two machines by itself, directly if it can and over Valve's relays if not, so nobody types an address or opens a port.
///
/// An open room is in its owner's "rich presence", a few words that Steam shows to friends in the same game. An invitation
/// goes by Steam's chat. Accepting it, or "Join Game" in the friends list, ends up in Asked. Only the owner's friends are let in.
///
/// Without Steam running everything here does nothing, and the rest of the game works as ever.
/// Everything is to be called from Unity's main thread. Only a line's reading and writing happens on threads of its own.
/// </summary>
public static class SteamLine
{
    /// <summary>Valve's test app, Spacewar: free for everybody to try things out with, not to release a game with. The game's own number goes here.</summary>
    const uint App = 480;

    const string RoomKey = "1v1arena", JoinWord = "+1v1arena ";
    const float TryEvery = 3f, LookEvery = 1f;
    /// <summary>Bytes a second. Steam doesn't measure what a line can take, but sticks to this. PacketStream is what keeps it from piling up.</summary>
    const int SendRate = 1024 * 1024;

    /// <summary>For Steam's functions and the lines on their own threads: none may be in there when Steam is shut down.</summary>
    static readonly object gate = new object();
    static bool up;
    static bool broken; // the library is missing or doesn't fit: no use in trying again
    static float tryAt, lookAt;

    static readonly Dictionary<uint, Line> lines = new Dictionary<uint, Line>();
    static readonly List<IDisposable> listening = new List<IDisposable>();
    static HSteamListenSocket door = HSteamListenSocket.Invalid;
    static Action<PacketStream> letIn;
    static string shown;
    static OpenRoom? asked;

    /// <summary>Steam is running and knows us.</summary>
    public static bool Up => up;

    // ------------------------------------------------------------------ on and off

    /// <summary>Every frame. wanted: the player is about to need it, so it's worth trying again if Steam wasn't running.</summary>
    public static void Step(bool wanted)
    {
        if (!up && !broken && (tryAt == 0f || wanted && Time.unscaledTime >= tryAt)) Begin();
        if (up) SteamAPI.RunCallbacks();
    }

    static void Begin()
    {
        tryAt = Time.unscaledTime + TryEvery;
        try
        {
            // What a game that Steam hasn't started itself goes by.
            Environment.SetEnvironmentVariable("SteamAppId", App.ToString());
            Environment.SetEnvironmentVariable("SteamGameId", App.ToString());
            if (SteamAPI.InitEx(out _) != ESteamAPIInitResult.k_ESteamAPIInitResult_OK) return;
            up = true;
            listening.Add(Callback<SteamNetConnectionStatusChangedCallback_t>.Create(Changed));
            listening.Add(Callback<GameRichPresenceJoinRequested_t>.Create(e => Ask(e.m_rgchConnect)));
            // Straight to a friend's machine where that works: that's the shortest way. It tells them our address, as any direct line does.
            Set(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_P2P_Transport_ICE_Enable, Constants.k_nSteamNetworkingConfig_P2P_Transport_ICE_Enable_All);
            Set(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_SendRateMax, SendRate);
            Set(ESteamNetworkingConfigValue.k_ESteamNetworkingConfig_SendRateMin, SendRate);
            SteamNetworkingUtils.InitRelayNetworkAccess(); // takes a few seconds, so not only when somebody calls
        }
        catch (Exception e)
        {
            Debug.LogWarning("No playing over Steam: " + e.Message);
            Stop();
            broken = true;
        }
    }

    static void Set(ESteamNetworkingConfigValue what, int value)
    {
        var pinned = GCHandle.Alloc(value, GCHandleType.Pinned);
        try
        {
            SteamNetworkingUtils.SetConfigValue(what, ESteamNetworkingConfigScope.k_ESteamNetworkingConfig_Global, IntPtr.Zero,
                ESteamNetworkingConfigDataType.k_ESteamNetworkingConfig_Int32, pinned.AddrOfPinnedObject());
        }
        finally { pinned.Free(); }
    }

    /// <summary>When the game closes. In the editor that's every time you press Stop.</summary>
    public static void Stop()
    {
        if (up)
        {
            CloseRoom();
            SteamFriends.ClearRichPresence();
            foreach (var l in listening) l.Dispose();
            lock (gate)
            {
                up = false; // from here on the lines count as gone
                lines.Clear();
                SteamAPI.Shutdown();
            }
        }
        listening.Clear();
        asked = null;
        doing = null;
        tryAt = 0f;
        broken = false;
    }

    // ------------------------------------------------------------------ friends

    /// <summary>Those who are online, the ones with the game open first.</summary>
    public static List<SteamFriend> Friends()
    {
        var all = new List<SteamFriend>();
        if (!up) return all;
        for (int i = 0, n = SteamFriends.GetFriendCount(EFriendFlags.k_EFriendFlagImmediate); i < n; i++)
        {
            var id = SteamFriends.GetFriendByIndex(i, EFriendFlags.k_EFriendFlagImmediate);
            if (SteamFriends.GetFriendPersonaState(id) == EPersonaState.k_EPersonaStateOffline) continue;
            all.Add(new SteamFriend { Id = id.m_SteamID, Name = NameOf(id), Playing = Playing(id) });
        }
        all.Sort((a, b) => a.Playing != b.Playing ? (a.Playing ? -1 : 1) : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        return all;
    }

    static string NameOf(CSteamID id) => Nearby.Clean(SteamFriends.GetFriendPersonaName(id));
    static bool Playing(CSteamID id) => SteamFriends.GetFriendGamePlayed(id, out var game) && game.m_gameID.AppID().m_AppId == App;
    static bool IsFriend(CSteamID id) => SteamFriends.HasFriend(id, EFriendFlags.k_EFriendFlagImmediate);

    /// <summary>Asks them over to our room. False if Steam couldn't send it.</summary>
    public static bool Invite(ulong friend) => up && SteamFriends.InviteUserToGame(new CSteamID(friend), JoinWord + SteamUser.GetSteamID().m_SteamID);

    static List<OpenRoom> rooms = new List<OpenRoom>();

    /// <summary>The rooms of friends that are open now.</summary>
    public static List<OpenRoom> Rooms()
    {
        if (up && Time.unscaledTime < lookAt) return rooms;
        lookAt = Time.unscaledTime + LookEvery;
        rooms = new List<OpenRoom>();
        if (!up) return rooms;
        foreach (var friend in Friends())
        {
            if (!friend.Playing) break; // so aren't the rest
            var id = new CSteamID(friend.Id);
            if (RoomWords.Read(SteamFriends.GetFriendRichPresence(id, RoomKey), out var room))
            {
                room.Name = friend.Name;
                room.Steam = friend.Id;
                rooms.Add(room);
            }
            else SteamFriends.RequestFriendRichPresence(id); // there by the next time we look, if there is any
        }
        return rooms;
    }

    /// <summary>They've accepted an invitation, or pressed Join Game in Steam. Says so once.</summary>
    public static bool Asked(out OpenRoom room)
    {
        room = asked ?? default;
        bool any = asked != null;
        asked = null;
        return any;
    }

    static void Ask(string words)
    {
        if (words == null || !words.StartsWith(JoinWord) || !ulong.TryParse(words.Substring(JoinWord.Length).Trim(), out ulong owner)) return;
        var id = new CSteamID(owner);
        if (id == SteamUser.GetSteamID() || !IsFriend(id)) return;
        asked = new OpenRoom { Steam = owner, Name = NameOf(id) };
    }

    // ------------------------------------------------------------------ our room

    /// <summary>Tells friends that our room is open, and how full it is. To be called again and again. letIn: gets the line to whoever comes.</summary>
    public static void OpenRoom(OpenRoom room, Action<PacketStream> letIn)
    {
        if (!up) return;
        SteamLine.letIn = letIn;
        if (door == HSteamListenSocket.Invalid) door = SteamNetworkingSockets.CreateListenSocketP2P(0, 0, null);
        string words = RoomWords.Write(room);
        if (words == shown) return;
        shown = words;
        SteamFriends.SetRichPresence(RoomKey, words);
        SteamFriends.SetRichPresence("connect", room.Here < room.Most ? JoinWord + SteamUser.GetSteamID().m_SteamID : null); // "Join Game" in the friends list
    }

    public static void CloseRoom()
    {
        letIn = null;
        shown = null;
        if (!up) return;
        if (door != HSteamListenSocket.Invalid) SteamNetworkingSockets.CloseListenSocket(door);
        door = HSteamListenSocket.Invalid;
        SteamFriends.SetRichPresence(RoomKey, null);
        SteamFriends.SetRichPresence("connect", null);
    }

    static string doing;

    /// <summary>What we're up to, for friends who look at our game's info in Steam. To be called again and again.
    /// (To have it in the friends list itself, Steam wants "steam_display" and texts uploaded for an app of our own.)</summary>
    public static void Say(string what)
    {
        if (up && what != doing && SteamFriends.SetRichPresence("status", what)) doing = what;
    }

    // ------------------------------------------------------------------ the lines

    /// <summary>Calls a friend whose room is open. through and failed come later, one of the two, unless the line is closed before.</summary>
    public static PacketStream Call(ulong friend, Action<PacketStream> through, Action<string> failed)
    {
        if (!up) { failed("Steam isn't running."); return null; }
        var who = new SteamNetworkingIdentity();
        who.SetSteamID(new CSteamID(friend));
        var line = new Line(SteamNetworkingSockets.ConnectP2P(ref who, 0, 0, null)) { Through = through, Failed = failed };
        if (line.Number == HSteamNetConnection.Invalid) { failed("Steam couldn't place the call."); return null; }
        lock (gate) lines[line.Number.m_HSteamNetConnection] = line;
        return line;
    }

    /// <summary>Steam tells how it goes with a line.</summary>
    static void Changed(SteamNetConnectionStatusChangedCallback_t e)
    {
        Line line;
        lock (gate) lines.TryGetValue(e.m_hConn.m_HSteamNetConnection, out line);
        switch (e.m_info.m_eState)
        {
            case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connecting:
                if (line != null || e.m_info.m_hListenSocket == HSteamListenSocket.Invalid) return; // it's us who are calling
                if (letIn == null || !IsFriend(e.m_info.m_identityRemote.GetSteamID()) || SteamNetworkingSockets.AcceptConnection(e.m_hConn) != EResult.k_EResultOK)
                {
                    SteamNetworkingSockets.CloseConnection(e.m_hConn, 0, null, false);
                    return;
                }
                line = new Line(e.m_hConn) { Through = w => { if (letIn != null) letIn(w); else w.Close(); } }; // we may have hung up by then
                lock (gate) lines[e.m_hConn.m_HSteamNetConnection] = line;
                break;

            case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_Connected:
                if (line == null) return;
                var through = line.Through;
                line.Through = null;
                line.Failed = null;
                through?.Invoke(line);
                break;

            case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ClosedByPeer:
            case ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ProblemDetectedLocally:
                if (line == null) return;
                line.Lost = true;
                if (line.Through == null) return; // whoever has it will notice, and close it once they've read the rest
                var failed = line.Failed;
                line.Close();
                failed?.Invoke(e.m_info.m_eState == ESteamNetworkingConnectionState.k_ESteamNetworkingConnectionState_ClosedByPeer ? "their room isn't open to you." : "no answer.");
                break;
        }
    }

    /// <summary>One of Steam's connections.</summary>
    sealed class Line : PacketStream
    {
        public readonly HSteamNetConnection Number;
        public Action<PacketStream> Through;
        public Action<string> Failed;
        public volatile bool Lost;
        readonly IntPtr[] next = new IntPtr[1];

        public Line(HSteamNetConnection number) { Number = number; }

        protected override bool Gone => Lost || !up;

        protected override int UnderWay
        {
            get
            {
                var s = new SteamNetConnectionRealTimeStatus_t();
                var lane = new SteamNetConnectionRealTimeLaneStatus_t();
                lock (gate) return up && SteamNetworkingSockets.GetConnectionRealTimeStatus(Number, ref s, 0, ref lane) == EResult.k_EResultOK ? s.m_cbPendingReliable + s.m_cbSentUnackedReliable : 0;
            }
        }

        protected override bool Put(byte[] data, int count)
        {
            var pinned = GCHandle.Alloc(data, GCHandleType.Pinned);
            try { lock (gate) return up && SteamNetworkingSockets.SendMessageToConnection(Number, pinned.AddrOfPinnedObject(), (uint)count, Constants.k_nSteamNetworkingSend_ReliableNoNagle, out _) == EResult.k_EResultOK; }
            finally { pinned.Free(); }
        }

        protected override byte[] Take()
        {
            lock (gate)
            {
                if (!up || SteamNetworkingSockets.ReceiveMessagesOnConnection(Number, next, 1) != 1) return null;
                var message = SteamNetworkingMessage_t.FromIntPtr(next[0]);
                var data = new byte[message.m_cbSize];
                Marshal.Copy(message.m_pData, data, 0, data.Length);
                SteamNetworkingMessage_t.Release(next[0]);
                return data;
            }
        }

        protected override void HangUp()
        {
            lock (gate)
            {
                lines.Remove(Number.m_HSteamNetConnection);
                if (up) SteamNetworkingSockets.CloseConnection(Number, 0, null, true); // true: what we've sent still arrives
            }
        }
    }
}
