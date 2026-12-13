using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Threading;

namespace AltKeys
{
    internal sealed class RuleMap
    {
        private readonly Dictionary<int, Rule> rules = new Dictionary<int, Rule>();
        private readonly HashSet<int> scans = new HashSet<int>();
        internal RuleMap(IEnumerable<Rule> items)
        {
            foreach (var r in items) { rules.Add(r.Source.Id, r); scans.Add(r.Source.Key.Scan); }
        }
        internal bool Watches(int scan) { return scans.Contains(scan); }
        internal Rule Match(int scan, Mods mods)
        {
            Rule r;
            if (rules.TryGetValue(((int)mods << 10) | scan, out r)) return r.Enabled ? r : null;
            Key key;
            if ((mods & Mods.Shift) != 0 && KeysTable.ByScan.TryGetValue(scan, out key) && key.IsLetter &&
                rules.TryGetValue(((int)(mods & ~Mods.Shift) << 10) | scan, out r))
                return r.Enabled ? r : null;
            return null;
        }
    }

    internal struct Stroke
    {
        internal readonly int Vk, Scan;
        internal readonly bool Up;
        internal Stroke(int vk, int scan, bool up) { Vk = vk; Scan = scan; Up = up; }
        internal Stroke Reverse() { return new Stroke(Vk, Scan, !Up); }
    }

    internal static class OutputKeys
    {
        // Two adjacent bits per modifier preserve the physical side even when both are held.
        internal static readonly int[] ModifierVks = { 0xa2,0xa3,0xa4,0xa5,0xa0,0xa1,0x5b,0x5c };
        private static readonly int[] ModifierScans = { 0x1d,0x11d,0x38,0x138,0x2a,0x36,0x15b,0x15c };
        internal static Mods Groups(int sides)
        {
            Mods result = Mods.None;
            for (int i = 0; i < 4; i++)
                if ((sides & (3 << (2*i))) != 0) result |= (Mods)(1 << i);
            return result;
        }
        private static void AddModifiers(List<Stroke> events, int bits, bool up)
        {
            for (int n = 0; n < ModifierVks.Length; n++)
            {
                int i = up ? ModifierVks.Length - 1 - n : n;
                if ((bits & (1 << i)) != 0) events.Add(new Stroke(ModifierVks[i], ModifierScans[i], up));
            }
        }
        private static void MaskMenu(List<Stroke> events)
        {
            // An unassigned VK keeps a solitary Alt/Win release from opening the menu/Start.
            events.Add(new Stroke(0xe8, 0, false));
            events.Add(new Stroke(0xe8, 0, true));
        }
        internal static List<Stroke> Plan(int held, Chord target, int targetScan)
        {
            int release = 0, press = 0;
            for (int i = 0; i < 4; i++)
            {
                int pair = held & (3 << (2*i));
                if (((int)target.Mods & (1 << i)) == 0) release |= pair;
                else if (pair == 0) press |= 1 << (2*i);
            }
            const int menuKeys = 0x0c | 0xc0;
            var events = new List<Stroke>(24);
            if ((release & menuKeys) != 0) MaskMenu(events);
            AddModifiers(events, release, true);
            AddModifiers(events, press, false);
            events.Add(new Stroke(target.Key.Vk, targetScan, false));
            events.Add(new Stroke(target.Key.Vk, targetScan, true));
            AddModifiers(events, press, true);
            AddModifiers(events, release, false);
            if ((release & menuKeys) != 0) MaskMenu(events);
            return events;
        }
    }

    internal static class Native
    {
        internal delegate IntPtr HookProc(int code, IntPtr msg, IntPtr data);
        [StructLayout(LayoutKind.Sequential)] internal struct KeyEvent
        { internal uint vk, scan, flags, time; internal UIntPtr extra; }
        [StructLayout(LayoutKind.Sequential)] internal struct KeyboardInput
        { internal ushort vk, scan; internal uint flags, time; internal UIntPtr extra; }
        [StructLayout(LayoutKind.Sequential)] internal struct MouseInput
        { internal int x, y; internal uint data, flags, time; internal UIntPtr extra; }
        [StructLayout(LayoutKind.Explicit)] internal struct InputData
        {
            [FieldOffset(0)] internal KeyboardInput key;
            [FieldOffset(0)] internal MouseInput mouse;
        }
        [StructLayout(LayoutKind.Sequential)] internal struct Input
        { internal uint type; internal InputData data; }
        [StructLayout(LayoutKind.Sequential)] internal struct Message
        { internal IntPtr hwnd; internal uint id; internal UIntPtr wp; internal IntPtr lp; internal uint time; internal int x, y; internal uint reserved; }
        [DllImport("user32", SetLastError=true)] internal static extern IntPtr SetWindowsHookExW(int type, HookProc callback, IntPtr mod, uint thread);
        [DllImport("user32")] internal static extern bool UnhookWindowsHookEx(IntPtr hook);
        [DllImport("user32")] internal static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr msg, IntPtr data);
        [DllImport("user32", SetLastError=true)] internal static extern int GetMessageW(out Message msg, IntPtr window, uint min, uint max);
        [DllImport("user32")] internal static extern bool PeekMessageW(out Message msg, IntPtr window, uint min, uint max, uint remove);
        [DllImport("user32")] internal static extern bool PostThreadMessageW(uint thread, uint msg, UIntPtr wp, IntPtr lp);
        [DllImport("kernel32")] internal static extern uint GetCurrentThreadId();
        [DllImport("kernel32", CharSet=CharSet.Unicode)] internal static extern IntPtr GetModuleHandle(string name);
        [DllImport("user32")] internal static extern short GetAsyncKeyState(int vk);
        [DllImport("user32")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32")] internal static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);
        [DllImport("user32")] internal static extern IntPtr GetKeyboardLayout(uint thread);
        [DllImport("user32")] internal static extern uint MapVirtualKeyExW(uint code, uint kind, IntPtr layout);
        [DllImport("user32", SetLastError=true)] internal static extern uint SendInput(uint count, Input[] items, int size);
    }

    internal sealed class Keyboard : IDisposable
    {
        private static readonly UIntPtr Marker = new UIntPtr(0x414b5331u);
        private static readonly int InputSize = Marshal.SizeOf(typeof(Native.Input));
        private readonly uint processId = (uint)System.Diagnostics.Process.GetCurrentProcess().Id;
        private readonly Native.HookProc callback;
        private readonly Thread worker;
        private readonly HashSet<int> consumed = new HashSet<int>();
        private volatile RuleMap map;
        private uint threadId;
        private IntPtr hook;

        internal Keyboard(IEnumerable<Rule> rules)
        {
            map = new RuleMap(rules);
            callback = OnEvent;
            int error = 0;
            using (var ready = new ManualResetEvent(false))
            {
                worker = new Thread(delegate() {
                    threadId = Native.GetCurrentThreadId();
                    Native.Message msg;
                    Native.PeekMessageW(out msg, IntPtr.Zero, 0, 0, 0);
                    hook = Native.SetWindowsHookExW(13, callback, Native.GetModuleHandle(null), 0);
                    if (hook == IntPtr.Zero) error = Marshal.GetLastWin32Error();
                    ready.Set();
                    if (hook == IntPtr.Zero) return;
                    try { while (Native.GetMessageW(out msg, IntPtr.Zero, 0, 0) > 0) { } }
                    finally { Native.UnhookWindowsHookEx(hook); }
                });
                worker.IsBackground = true;
                worker.Name = "AltKeys keyboard";
                worker.Start();
                ready.WaitOne();
            }
            if (hook == IntPtr.Zero) throw new Win32Exception(error, "Windows не удалось подключить обработчик клавиатуры.");
        }
        internal void Update(IEnumerable<Rule> rules) { map = new RuleMap(rules); }
        public void Dispose()
        {
            if (worker.IsAlive)
            {
                Native.PostThreadMessageW(threadId, 0x12, UIntPtr.Zero, IntPtr.Zero);
                worker.Join();
            }
        }
        private IntPtr OnEvent(int code, IntPtr msg, IntPtr data)
        {
            if (code == 0)
            {
                var e = (Native.KeyEvent)Marshal.PtrToStructure(data, typeof(Native.KeyEvent));
                if (e.extra != Marker && Handle(e)) return new IntPtr(1);
            }
            return Native.CallNextHookEx(IntPtr.Zero, code, msg, data);
        }
        private bool Handle(Native.KeyEvent e)
        {
            int scan = (int)e.scan | ((e.flags & 1) != 0 ? 0x100 : 0);
            if ((e.flags & 0x80) != 0) return consumed.Remove(scan);
            var snapshot = map;
            bool wasConsumed = consumed.Contains(scan);
            if (!snapshot.Watches(scan)) return wasConsumed;
            uint owner;
            uint foregroundThread = Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out owner);
            if (foregroundThread == 0 || owner == processId) return wasConsumed;
            // The changing key is a non-modifier. Earlier modifier events are already reflected here.
            int held = 0;
            for (int i = 0; i < OutputKeys.ModifierVks.Length; i++)
                if (Native.GetAsyncKeyState(OutputKeys.ModifierVks[i]) < 0) held |= 1 << i;
            Rule r = snapshot.Match(scan, OutputKeys.Groups(held));
            if (r == null) return wasConsumed;
            int targetScan = r.Target.Key.Scan;
            if (r.Target.Key.IsLetter || (r.Target.Key.Vk >= 0xba && r.Target.Key.Vk <= 0xe2))
            {
                uint sc = Native.MapVirtualKeyExW((uint)r.Target.Key.Vk, 4, Native.GetKeyboardLayout(foregroundThread));
                if (sc != 0) targetScan = (int)(sc & 255) | ((sc >> 8) == 0xe0 ? 0x100 : 0);
            }
            var plan = OutputKeys.Plan(held, r.Target, targetScan);
            int sent = Send(plan);
            if (sent == 0) return wasConsumed;
            if (sent < plan.Count) RestoreAfterPartialSend(plan, sent, held);
            consumed.Add(scan);
            return true;
        }
        private static int Send(List<Stroke> strokes)
        {
            var inputs = new Native.Input[strokes.Count];
            for (int i = 0; i < strokes.Count; i++)
            {
                Stroke s = strokes[i];
                inputs[i].type = 1;
                inputs[i].data.key = new Native.KeyboardInput { vk = (ushort)s.Vk, scan = (ushort)(s.Scan & 255),
                    flags = (uint)((s.Up ? 2 : 0) | (s.Scan > 255 ? 1 : 0)), extra = Marker };
            }
            return (int)Native.SendInput((uint)inputs.Length, inputs, InputSize);
        }
        private static void RestoreAfterPartialSend(List<Stroke> plan, int sent, int originallyHeld)
        {
            var changed = new Dictionary<int, Stroke>();
            for (int i = 0; i < sent; i++)
            {
                var s = plan[i];
                int index = Array.IndexOf(OutputKeys.ModifierVks, s.Vk);
                bool downBefore = index >= 0 && (originallyHeld & (1 << index)) != 0;
                if (downBefore == !s.Up) changed.Remove(s.Vk);
                else changed[s.Vk] = s;
            }
            var repair = new List<Stroke>();
            foreach (var s in changed.Values) if (!s.Up) repair.Add(s.Reverse());
            foreach (var s in changed.Values) if (s.Up) repair.Add(s.Reverse());
            if (repair.Count > 0) Send(repair);
        }
    }
}
