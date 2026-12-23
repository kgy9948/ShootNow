// 함께 하기: 방장이 TCP 로 방을 열고 참가자가 들어온다 (2~4명). 같은 네트워크의 방은 UDP 로 찾는다. 서버나 계정은 쓰지 않는다.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace NowPlay
{
    /// <summary>한 연결: 읽기 · 쓰기 스레드가 따로 돌아 게임이 멈추지 않음. 보낼 것이 없으면 1초마다 살아 있음을 알림</summary>
    internal sealed class Link : IDisposable
    {
        public readonly ConcurrentQueue<byte[]> In = new ConcurrentQueue<byte[]>(); readonly BlockingCollection<byte[]> _out = new BlockingCollection<byte[]>(); readonly TcpClient _c; readonly int _max; public volatile bool Dead; public readonly DateTime Born = DateTime.UtcNow;
        public int[] Skill = new int[2], Att; public int Blade; public string Name; public int Hero = -1, Ack = -1, Low = 99, LowT, Starve; public readonly Queue<KeyValuePair<int, Cmd>> Cmds = new Queue<KeyValuePair<int, Cmd>>(); public Cmd Held; public bool Going;
        public Link(TcpClient c, int max) { _c = c; _max = max; c.NoDelay = true; c.ReceiveTimeout = 8000; c.SendTimeout = 5000; Go(Reader, "net-read"); Go(Writer, "net-write"); } static void Go(ThreadStart f, string n) => new Thread(f) { IsBackground = true, Name = n }.Start();
        void Reader() { try { var r = new BinaryReader(_c.GetStream()); while (!Dead) { int n = r.ReadInt32(); if (n <= 0 || n > _max) break; var b = r.ReadBytes(n); if (b.Length < n) break; if (b[0] != 0) In.Enqueue(b); if (In.Count > 4000) break; } } catch (Exception) { } Dead = true; try { _c.Close(); } catch (Exception) { } }
        void Writer() { try { var s = _c.GetStream(); while (!Dead) { byte[] b; if (!_out.TryTake(out b, 1000)) b = new byte[1]; if (b == null || b.Length == 0) break; var f = new byte[b.Length + 4]; BitConverter.GetBytes(b.Length).CopyTo(f, 0); b.CopyTo(f, 4); s.Write(f, 0, f.Length); } } catch (Exception) { } Dead = true; try { _c.Close(); } catch (Exception) { } }
        public void Send(byte[] b) { if (Dead) return; if (_out.Count > 400) { Dead = true; return; } _out.Add(b); }
        /// <summary>남은 것을 보내고 닫음</summary>
        public void Dispose() { if (!Dead) _out.Add(new byte[0]); }
    }

    internal enum RoomSt { Connecting, Lobby, Play, Closed }
    internal sealed class Room : IDisposable
    {
        public const int Port = 47823, Ver = 3, Max = 4, Full = 8; enum M : byte { Ping, Hello, Cmds, Ask, Load, No, Lobby, Start, Snap, Back }
        public readonly bool Host; public volatile RoomSt State = RoomSt.Connecting; public string Error; public string[] Names = new string[0]; public int Diff = 1, You, Round, RealPort, Rule; public string Mode = "multi"; public bool Bots = true; public int[] MySkill = new int[2], MyAtt; public int MyBlade; public Game G; public V3 Off;
        TcpListener _ls; UdpClient _udp; readonly List<Link> _links = new List<Link>(); readonly ConcurrentQueue<Link> _new = new ConcurrentQueue<Link>(); Link _up; volatile bool _stop; readonly string _me; int _seq, _tick; readonly List<KeyValuePair<int, Cmd>> _wait = new List<KeyValuePair<int, Cmd>>(); readonly List<Ev> _cues = new List<Ev>(); Cmd[] _cs = new Cmd[1]; readonly List<KeyValuePair<int, Cmd>> _send = new List<KeyValuePair<int, Cmd>>();

        static byte[] Msg(M m, Action<BinaryWriter> f = null) { using (var ms = new MemoryStream()) { var w = new BinaryWriter(ms); w.Write((byte)m); f?.Invoke(w); w.Flush(); return ms.ToArray(); } }
        public static string Clean(string n) { n = new string((n ?? "").Where(c => !char.IsControl(c)).ToArray()).Trim(); return n.Length == 0 ? "?" : n.Length > 16 ? n.Substring(0, 16) : n; }
        Room(bool host, string me) { Host = host; _me = Clean(me); }
        /// <summary>(시험용) 연결 없이 화면만</summary>
        public static Room Fake(params string[] names) => new Room(true, names[0]) { Names = names, State = RoomSt.Lobby };

        // ── 방장 ──
        /// <summary>방 열기. local = 이 컴퓨터 안에서만 (시험용)</summary>
        public static Room Open(string me, int diff, int port = Port, bool local = false)
        {
            var r = new Room(true, me) { Diff = diff, State = RoomSt.Lobby }; r.Names = new[] { r._me }; var ip = local ? IPAddress.Loopback : IPAddress.Any; r._ls = new TcpListener(ip, port); r._ls.Start(8); r.RealPort = ((IPEndPoint)r._ls.LocalEndpoint).Port;
            new Thread(() => { try { while (!r._stop) { var c = r._ls.AcceptTcpClient(); r._new.Enqueue(new Link(c, 1 << 16)); } } catch (Exception) { } }) { IsBackground = true, Name = "net-accept" }.Start();
            try { r._udp = new UdpClient(new IPEndPoint(ip, r.RealPort)); new Thread(r.Answer) { IsBackground = true, Name = "net-answer" }.Start(); } catch (SocketException) { }      // 찾기 응답이 안 돼도 주소로는 들어올 수 있음
            return r;
        }
        void Answer() { while (!_stop) try { var ep = new IPEndPoint(IPAddress.Any, 0); var b = _udp.Receive(ref ep); if (Encoding.ASCII.GetString(b) != "SHOOTNOW?" + Ver) continue; var a = Msg(M.Lobby, w => { w.Write("SHOOTNOW!"); w.Write(_me); w.Write((byte)Names.Length); w.Write((byte)Diff); w.Write(State == RoomSt.Play); w.Write(RealPort); w.Write(Mode); }); _udp.Send(a, a.Length, ep); } catch (ObjectDisposedException) { return; } catch (SocketException) { if (_stop) return; } catch (NullReferenceException) { return; } }
        void Tell() { Names = new[] { _me }.Concat(_links.Where(l => l.Name != null).Select(l => l.Name)).ToArray(); int k = 1; foreach (var l in _links.Where(x => x.Name != null)) { int you = k++; l.Send(Msg(M.Lobby, w => { w.Write((byte)Diff); w.Write(Mode); w.Write((byte)Rule); w.Write(Bots); w.Write((byte)you); w.Write((byte)Names.Length); foreach (var n in Names) w.Write(n); })); } }
        public void SetDiff(int d) { if (!Host || State != RoomSt.Lobby) return; Diff = d; Tell(); }
        public void SetMode(string m, int rule, bool bots) { if (!Host || State != RoomSt.Lobby || NowPlay.Mode.Get(m) == null) return; Mode = m; Rule = rule; Bots = bots; Tell(); }
        /// <summary>내 스킬 두 개를 정함 (참가자는 방장에게 알림)</summary>
        public void SetSkills(int a, int b) { MySkill = new[] { a, b }; Gear(); }
        /// <summary>부착물과 근접 무기</summary>
        public void SetGear(int[] att, int blade) { MyAtt = att; MyBlade = blade; Gear(); } void Gear() { if (!Host) _up?.Send(Msg(M.Load, Pack)); }
        void Pack(BinaryWriter w) { w.Write(MySkill[0]); w.Write(MySkill[1]); w.Write((byte)MyBlade); var a = MyAtt ?? new int[0]; w.Write((byte)a.Length); foreach (int x in a) w.Write(x); }
        static void Unpack(BinaryReader r, Link l) { l.Skill = new[] { r.ReadInt32(), r.ReadInt32() }; l.Blade = r.ReadByte(); var a = new int[r.ReadByte()]; for (int i = 0; i < a.Length; i++) a[i] = r.ReadInt32(); l.Att = a; }
        int BotN(int humans) => NowPlay.Mode.IsVersus(NowPlay.Mode.Get(Mode).Goal) && Bots ? Full - humans : 0;
        static Game Make(string mode, int diff, ulong seed, int humans, int bots, int rule) => new Game(NowPlay.Mode.Get(mode) ?? Def.Multi, diff, seed, null, 0, humans, bots, rule);
        /// <summary>모두 함께 시작 (다시 하기도 같음)</summary>
        public void Start()
        {
            if (!Host) return; _links.RemoveAll(l => l.Dead); Tell(); ulong seed = (ulong)DateTime.UtcNow.Ticks; int bots = BotN(Names.Length); G = Make(Mode, Diff, seed, Names.Length, bots, Rule); G.Loadout(0, MySkill[0], MySkill[1]); G.SetGear(0, MyAtt, MyBlade); for (int i = 0; i < Names.Length; i++) { G.Heroes[i].Name = Names[i]; G.Heroes[i].Far = i > 0; } int k = 1; foreach (var l in _links.Where(x => x.Name != null)) { l.Hero = k++; G.Loadout(l.Hero, l.Skill[0], l.Skill[1]); G.SetGear(l.Hero, l.Att, l.Blade); l.Ack = -1; l.Cmds.Clear(); l.Held = new Cmd { Yaw = G.Heroes[l.Hero].Yaw }; l.Going = false; l.Low = 99; l.LowT = l.Starve = 0; l.Send(Msg(M.Start, w => { w.Write(seed); w.Write((byte)Diff); w.Write(Mode); w.Write((byte)Rule); w.Write((byte)bots); w.Write((byte)l.Hero); w.Write((byte)Names.Length); foreach (var n in Names) w.Write(n); })); }
            _cs = new Cmd[G.Heroes.Count]; _cues.Clear(); _tick = 0; You = 0; Off = default(V3); State = RoomSt.Play; Round++;
        }
        /// <summary>모두 대기실로</summary>
        public void Lobby() { if (!Host || State != RoomSt.Play) return; G = null; State = RoomSt.Lobby; foreach (var l in _links) { l.Hero = -1; l.Send(Msg(M.Back)); } Tell(); }
        void PollHost()
        {
            Link nl; while (_new.TryDequeue(out nl)) { if (_links.Count >= 8) { nl.Send(Msg(M.No, w => w.Write("full"))); nl.Dispose(); } else _links.Add(nl); } bool ch = false;
            foreach (var l in _links.ToArray())
            {
                byte[] b; while (l.In.TryDequeue(out b)) try { FromGuest(l, b, ref ch); } catch (Exception e) when (e is EndOfStreamException || e is InvalidDataException || e is ArgumentException || e is IOException || e is FormatException) { l.Dead = true; break; }
                if (l.Name == null && (DateTime.UtcNow - l.Born).TotalSeconds > 6) { l.Dead = true; l.Dispose(); } if (!l.Dead) continue; _links.Remove(l); if (l.Name == null) continue; ch = true; if (State == RoomSt.Play && G != null) G.Leave(l.Hero);
            } if (ch && State == RoomSt.Lobby) Tell();
        }
        void FromGuest(Link l, byte[] b, ref bool ch)
        {
            var r = new BinaryReader(new MemoryStream(b)); var m = (M)r.ReadByte(); if (l.Name == null)
            {
                if (m != M.Hello) throw new InvalidDataException(); string no = r.ReadInt32() != Ver ? "version" : State != RoomSt.Lobby ? "playing" : Names.Length >= Max ? "full" : null; if (no != null) { l.Send(Msg(M.No, w => w.Write(no))); l.Dispose(); return; }
                l.Name = Clean(r.ReadString()); Unpack(r, l); Tell(); ch = true; return;
            }
            if (m == M.Load) { Unpack(r, l); return; } if (m == M.Ask) { int rd = r.ReadInt32(), i = r.ReadInt32(); if (State == RoomSt.Play && rd == Round && i >= 0) G.Ask(l.Hero, i); return; } if (m != M.Cmds) return; int round = r.ReadInt32(); bool ok = State == RoomSt.Play && l.Hero > 0 && round == Round; int n = r.ReadByte();
            for (int i = 0; i < n; i++) { int q = r.ReadInt32(); var c = new Cmd { Mx = r.ReadDouble(), My = r.ReadDouble(), Yaw = r.ReadDouble(), Pitch = r.ReadDouble(), Held = (B)r.ReadInt32(), Down = (B)r.ReadInt32(), Wheel = r.ReadSByte() }; if (!(Math.Abs(c.Mx) < 100 && Math.Abs(c.My) < 100 && Math.Abs(c.Yaw) < 100 && Math.Abs(c.Pitch) < 1.6)) throw new InvalidDataException(); if (ok && l.Cmds.Count < 600) l.Cmds.Enqueue(new KeyValuePair<int, Cmd>(q, c)); }
            n = r.ReadUInt16(); for (int i = 0; i < n; i++) { var c = new Claim { Id = r.ReadInt32(), Dmg = r.ReadSingle(), Head = r.ReadBoolean(), Knife = r.ReadBoolean(), First = r.ReadBoolean(), D = new V3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()) }; if (ok) G.Accept(l.Hero, c); }
        }
        /// <summary>참가자의 다음 입력. 늦으면 누르고 있던 대로 이어 가고, 밀리면 하나씩 합쳐 따라잡음</summary>
        Cmd Next(Link l)
        {
            if (!l.Going) { if (l.Cmds.Count < 3) return l.Held; l.Going = true; } l.Low = Math.Min(l.Low, l.Cmds.Count); bool cut = l.Cmds.Count > 24; if (++l.LowT >= 60) { cut |= l.Low >= 4; l.Low = 99; l.LowT = 0; }
            if (l.Cmds.Count == 0) { var h = l.Held; h.Down = 0; h.Wheel = 0; if (++l.Starve > 60) { h.Mx = h.My = 0; h.Held = 0; } l.Held = h; return h; } l.Starve = 0; var q = l.Cmds.Dequeue(); var c = q.Value; if (cut && l.Cmds.Count > 0) { var p = l.Cmds.Dequeue(); var z = p.Value; z.Down |= c.Down; z.Wheel += c.Wheel; c = z; q = p; } l.Ack = q.Key; l.Held = c; return c;
        }

        // ── 참가자 ──
        public static Room Join(string address, string me, int port = Port, int[] skills = null, int[] att = null, int blade = 0)
        {
            var r = new Room(false, me); if (skills != null) r.MySkill = skills; r.MyAtt = att; r.MyBlade = blade; string h = (address ?? "").Trim(); int i = h.LastIndexOf(':'), p; if (i > 0 && int.TryParse(h.Substring(i + 1), out p) && p > 0 && p < 65536) { port = p; h = h.Substring(0, i); }
            new Thread(() =>
            {
                TcpClient c = null; try { c = new TcpClient(AddressFamily.InterNetwork); var a = c.BeginConnect(h, port, null, null); if (!a.AsyncWaitHandle.WaitOne(6000)) throw new IOException(); c.EndConnect(a); if (r._stop) { c.Close(); return; } var l = new Link(c, 1 << 20); l.Send(Msg(M.Hello, w => { w.Write(Ver); w.Write(r._me); r.Pack(w); })); r._up = l; }
                catch (Exception) { try { c?.Close(); } catch (Exception) { } r.Error = "connect"; r.State = RoomSt.Closed; }
            }) { IsBackground = true, Name = "net-join" }.Start(); return r;
        }
        void PollGuest()
        {
            var l = _up; if (l == null || State == RoomSt.Closed) return; byte[] b; bool got = false; V3 was = default(V3); int ack = -1; try
            {
                while (l.In.TryDequeue(out b))
                {
                    var r = new BinaryReader(new MemoryStream(b)); switch ((M)r.ReadByte())
                    {
                        case M.No: Error = r.ReadString(); State = RoomSt.Closed; l.Dispose(); return;
                        case M.Lobby: Diff = r.ReadByte(); Mode = r.ReadString(); Rule = r.ReadByte(); Bots = r.ReadBoolean(); You = r.ReadByte(); Names = Read(r); if (State == RoomSt.Connecting) State = RoomSt.Lobby; break;
                        case M.Start: { ulong seed = r.ReadUInt64(); Diff = r.ReadByte(); Mode = r.ReadString(); Rule = r.ReadByte(); int bots = r.ReadByte(); You = r.ReadByte(); Names = Read(r); if (You < 1 || You >= Names.Length || Diff > 2 || bots > Full || NowPlay.Mode.Get(Mode) == null) throw new InvalidDataException(); G = Make(Mode, Diff, seed, Names.Length, bots, Rule); G.Remote = true; for (int i = 0; i < G.Heroes.Count; i++) { if (i < Names.Length) G.Heroes[i].Name = Names[i]; G.Heroes[i].Brain = null; G.Heroes[i].Vis = G.At(i); } G.Local = You; G.Use(You); _wait.Clear(); _send.Clear(); _seq = _hostRound = 0; Off = default(V3); got = false; State = RoomSt.Play; Round++; break; }
                        case M.Snap: { int round = r.ReadInt32(); _hostRound = round; if (G == null) break; if (!got) { was = G.P; got = true; } ack = r.ReadInt32(); var s = new Ser { R = r }; G.SyncHeroes(s, You); G.Sync(s); G.SyncCues(s, null_); break; }
                        case M.Back: G = null; State = RoomSt.Lobby; break;
                    }
                }
            }
            catch (Exception e) when (e is EndOfStreamException || e is InvalidDataException || e is ArgumentException || e is IOException || e is IndexOutOfRangeException || e is FormatException) { Error = "lost"; State = RoomSt.Closed; l.Dispose(); return; }
            if (got && G != null) { _wait.RemoveAll(q => q.Key <= ack); G.Replay(_wait.Select(q => q.Value)); Off = Off + was - G.P; if (Off.Len > 1.5) Off = default(V3); }
            if (l.Dead && l.In.IsEmpty) { Error = "lost"; State = RoomSt.Closed; }
        }
        static readonly List<Ev> null_ = new List<Ev>(); int _hostRound; static string[] Read(BinaryReader r) { int n = r.ReadByte(); if (n < 1 || n > Max) throw new InvalidDataException(); return Enumerable.Range(0, n).Select(_ => Clean(r.ReadString())).ToArray(); }

        // ── 둘 다 ──
        /// <summary>받은 것을 처리 (매 프레임)</summary>
        public void Poll() { if (State == RoomSt.Closed || _ls == null && Host) return; if (Host) PollHost(); else PollGuest(); }
        /// <summary>규칙 한 걸음 (1초 120번). 부른 뒤 G.Cues 를 비워야 함</summary>
        public void Tick(Cmd c)
        {
            if (State != RoomSt.Play || G == null) return; if (!Host)
            {
                G.Guess(c); double k = Math.Exp(-12 * Game.Dt); Off = Off * k; var p = new KeyValuePair<int, Cmd>(++_seq, c); _wait.Add(p); if (_wait.Count > 600) _wait.RemoveAt(0); _send.Add(p); if (_send.Count >= 100) Flush(); return;
            }
            _cs[0] = c; foreach (var l in _links) if (l.Hero > 0 && l.Hero < _cs.Length) _cs[l.Hero] = Next(l); G.Step(_cs); _cues.AddRange(G.Cues); if (++_tick % 3 != 0) return; byte[] body; using (var ms = new MemoryStream()) { var s = new Ser { W = new BinaryWriter(ms) }; G.Sync(s); G.SyncCues(s, _cues); s.W.Flush(); body = ms.ToArray(); } _cues.Clear(); foreach (var l in _links) if (l.Hero > 0) l.Send(Msg(M.Snap, w => { w.Write(Round); w.Write(l.Ack); G.SyncHeroes(new Ser { W = w }, l.Hero); w.Write(body); }));
        }
        /// <summary>참가자: 모은 입력과 맞힌 것을 보냄 (프레임마다)</summary>
        public void Flush()
        {
            if (Host || State != RoomSt.Play || G == null || _send.Count == 0) return; if (_hostRound == 0) { _send.Clear(); _wait.Clear(); G.Claims.Clear(); return; } var cl = G.Claims; _up.Send(Msg(M.Cmds, w => { w.Write(_hostRound); w.Write((byte)_send.Count); foreach (var q in _send) { var c = q.Value; w.Write(q.Key); w.Write(c.Mx); w.Write(c.My); w.Write(c.Yaw); w.Write(c.Pitch); w.Write((int)c.Held); w.Write((int)c.Down); w.Write((sbyte)Mth.Clamp(c.Wheel, -100, 100)); } int n = Math.Min(cl.Count, 2000); w.Write((ushort)n); for (int i = 0; i < n; i++) { var c = cl[i]; w.Write(c.Id); w.Write((float)c.Dmg); w.Write(c.Head); w.Write(c.Knife); w.Write(c.First); w.Write((float)c.D.X); w.Write((float)c.D.Y); w.Write((float)c.D.Z); } })); _send.Clear(); cl.Clear(); foreach (int k in G.Asks) _up.Send(Msg(M.Ask, w => { w.Write(_hostRound); w.Write(k); })); G.Asks.Clear();
        }
        public void Dispose() { _stop = true; State = RoomSt.Closed; try { _ls?.Stop(); } catch (Exception) { } try { _udp?.Close(); } catch (Exception) { } foreach (var l in _links) l.Dispose(); Link nl; while (_new.TryDequeue(out nl)) nl.Dispose(); _up?.Dispose(); G = null; }
        /// <summary>친구에게 알려 줄 이 컴퓨터의 주소</summary>
        public static string[] Addresses() { try { return NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == OperationalStatus.Up && n.NetworkInterfaceType != NetworkInterfaceType.Loopback).OrderByDescending(n => n.GetIPProperties().GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork)).SelectMany(n => n.GetIPProperties().UnicastAddresses).Where(a => a.Address.AddressFamily == AddressFamily.InterNetwork && !a.Address.ToString().StartsWith("169.254.")).Select(a => a.Address.ToString()).Distinct().ToArray(); } catch (NetworkInformationException) { return new string[0]; } }
    }

    /// <summary>같은 네트워크에 열린 방 찾기</summary>
    internal sealed class Finder : IDisposable
    {
        public sealed class Found { public string Name, Address, Mode = "multi"; public int Count, Diff; public bool Playing; public DateTime Seen; }
        readonly Dictionary<string, Found> _f = new Dictionary<string, Found>(); readonly UdpClient _u; readonly bool _local; readonly int _port; volatile bool _stop;
        public Finder(bool local = false, int port = Room.Port) { _local = local; _port = port; _u = new UdpClient(new IPEndPoint(local ? IPAddress.Loopback : IPAddress.Any, 0)) { EnableBroadcast = true }; new Thread(Ask) { IsBackground = true, Name = "net-ask" }.Start(); new Thread(Hear) { IsBackground = true, Name = "net-hear" }.Start(); }
        IEnumerable<IPAddress> Where() { if (_local) return new[] { IPAddress.Loopback }; var l = new List<IPAddress> { IPAddress.Broadcast }; try { foreach (var n in NetworkInterface.GetAllNetworkInterfaces()) if (n.OperationalStatus == OperationalStatus.Up) foreach (var a in n.GetIPProperties().UnicastAddresses) if (a.Address.AddressFamily == AddressFamily.InterNetwork && a.IPv4Mask != null) { byte[] x = a.Address.GetAddressBytes(), m = a.IPv4Mask.GetAddressBytes(); for (int i = 0; i < 4; i++) x[i] |= (byte)~m[i]; l.Add(new IPAddress(x)); } } catch (NetworkInformationException) { } return l.Distinct(); }
        void Ask() { var b = Encoding.ASCII.GetBytes("SHOOTNOW?" + Room.Ver); while (!_stop) { foreach (var a in Where()) try { _u.Send(b, b.Length, new IPEndPoint(a, _port)); } catch (SocketException) { } catch (ObjectDisposedException) { return; } Thread.Sleep(1000); } }
        void Hear() { while (!_stop) try { var ep = new IPEndPoint(IPAddress.Any, 0); var r = new BinaryReader(new MemoryStream(_u.Receive(ref ep))); r.ReadByte(); if (r.ReadString() != "SHOOTNOW!") continue; var f = new Found { Name = Room.Clean(r.ReadString()), Count = r.ReadByte(), Diff = Math.Min(2, (int)r.ReadByte()), Playing = r.ReadBoolean(), Seen = DateTime.UtcNow }; f.Address = ep.Address + ":" + r.ReadInt32(); f.Mode = r.ReadString(); lock (_f) if (_f.Count < 50 || _f.ContainsKey(f.Address)) _f[f.Address] = f; } catch (ObjectDisposedException) { return; } catch (SocketException) { if (_stop) return; } catch (IOException) { } catch (FormatException) { } catch (ArgumentException) { } }
        public Found[] List { get { lock (_f) return _f.Values.Where(f => (DateTime.UtcNow - f.Seen).TotalSeconds < 4).OrderBy(f => f.Address).ToArray(); } }
        public void Dispose() { _stop = true; try { _u.Close(); } catch (SocketException) { } }
    }
}
