using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Win32;

namespace AltKeys
{
    [Flags]
    internal enum Mods { None = 0, Ctrl = 1, Alt = 2, Shift = 4, Win = 8 }

    internal sealed class Key
    {
        internal readonly string Name;
        internal readonly int Scan, Vk;
        internal Key(string name, int scan, int vk) { Name = name; Scan = scan; Vk = vk; }
        internal bool IsLetter { get { return Vk >= 'A' && Vk <= 'Z'; } }
        public override string ToString() { return Name; }
    }

    internal static class KeysTable
    {
        internal static readonly List<Key> All = Build();
        internal static readonly Dictionary<int, Key> ByScan = All.ToDictionary(k => k.Scan);

        private static List<Key> Build()
        {
            var keys = new List<Key>();
            int[] letters = { 0x1e,0x30,0x2e,0x20,0x12,0x21,0x22,0x23,0x17,0x24,0x25,0x26,0x32,
                              0x31,0x18,0x19,0x10,0x13,0x1f,0x14,0x16,0x2f,0x11,0x2d,0x15,0x2c };
            for (int i = 0; i < letters.Length; i++)
                keys.Add(new Key(((char)('A' + i)).ToString(), letters[i], 'A' + i));
            for (int i = 0; i < 10; i++)
                keys.Add(new Key(i.ToString(), i == 0 ? 0x0b : i + 1, '0' + i));
            for (int i = 0; i < 12; i++)
                keys.Add(new Key("F" + (i + 1), i < 10 ? 0x3b + i : 0x57 + i - 10, 0x70 + i));
            keys.AddRange(new[] {
                new Key("Пробел",0x39,0x20), new Key("Enter",0x1c,0x0d), new Key("Tab",0x0f,9),
                new Key("Esc",1,0x1b), new Key("Backspace",0x0e,8),
                new Key("Delete",0x153,0x2e), new Key("Insert",0x152,0x2d),
                new Key("Home",0x147,0x24), new Key("End",0x14f,0x23),
                new Key("Page Up",0x149,0x21), new Key("Page Down",0x151,0x22),
                new Key("←",0x14b,0x25), new Key("↑",0x148,0x26),
                new Key("→",0x14d,0x27), new Key("↓",0x150,0x28),
                new Key("-",0x0c,0xbd), new Key("=",0x0d,0xbb), new Key("[",0x1a,0xdb),
                new Key("]",0x1b,0xdd), new Key("\\",0x2b,0xdc), new Key(";",0x27,0xba),
                new Key("'",0x28,0xde), new Key("~",0x29,0xc0), new Key(",",0x33,0xbc),
                new Key(".",0x34,0xbe), new Key("/",0x35,0xbf),
                new Key("Num Enter",0x11c,0x0d), new Key("Num +",0x4e,0x6b),
                new Key("Num −",0x4a,0x6d), new Key("Num ×",0x37,0x6a),
                new Key("Num ÷",0x135,0x6f), new Key("Num .",0x53,0x6e)
            });
            int[] numberPad = { 0x52,0x4f,0x50,0x51,0x4b,0x4c,0x4d,0x47,0x48,0x49 };
            for (int i = 0; i < numberPad.Length; i++)
                keys.Add(new Key("Num " + i, numberPad[i], 0x60 + i));
            return keys;
        }
    }

    internal struct Chord
    {
        internal readonly Mods Mods;
        internal readonly Key Key;
        internal Chord(Mods modifiers, Key key) { Mods = modifiers; Key = key; }
        internal int Id { get { return ((int)Mods << 10) | Key.Scan; } }
        public override string ToString()
        {
            var parts = new List<string>();
            foreach (Mods mod in new[] { Mods.Ctrl, Mods.Alt, Mods.Shift, Mods.Win })
                if ((Mods & mod) != 0) parts.Add(mod.ToString());
            parts.Add(Key.Name);
            return String.Join(" + ", parts);
        }
    }

    internal sealed class Rule
    {
        internal readonly string Name;
        internal readonly Chord Source, Target;
        internal readonly bool Enabled;
        internal Rule(string name, Chord source, Chord target, bool enabled)
        {
            Name = name; Source = source; Target = target; Enabled = enabled;
        }
        internal Rule WithEnabled(bool value) { return new Rule(Name, Source, Target, value); }
        internal static List<Rule> Defaults()
        {
            string[] names = { "Копировать", "Вставить", "Вырезать", "Выделить всё", "Отменить" };
            return "CVXAZ".Select((c, i) => {
                var key = KeysTable.All.First(k => k.Vk == c);
                return new Rule(names[i], new Chord(Mods.Alt, key), new Chord(Mods.Ctrl, key), true);
            }).ToList();
        }
    }

    internal sealed class SettingsStore
    {
        [DllImport("kernel32", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool MoveFileEx(string from, string to, int flags);
        private readonly string path;
        internal SettingsStore(string path) { this.path = path; }
        private static Chord ReadChord(XElement row, string prefix)
        {
            int scan = (int)row.Attribute(prefix + "Scan");
            int mods = (int)row.Attribute(prefix + "Mods");
            Key key;
            if (mods < 0 || mods > 15 || !KeysTable.ByScan.TryGetValue(scan, out key))
                throw new FormatException("Неизвестная клавиша.");
            return new Chord((Mods)mods, key);
        }
        internal List<Rule> Load()
        {
            if (!File.Exists(path)) return Rule.Defaults();
            try
            {
                XElement root;
                var options = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null,
                    MaxCharactersInDocument = 1024 * 1024 };
                using (var reader = XmlReader.Create(path, options)) root = XElement.Load(reader);
                var result = new List<Rule>();
                var ids = new HashSet<int>();
                if (root.Name != "rules" || (int)root.Attribute("version") != 1)
                    throw new FormatException("Неизвестный формат.");
                foreach (var row in root.Elements())
                {
                    if (row.Name != "rule") throw new FormatException("Неизвестный элемент.");
                    var source = ReadChord(row, "source");
                    var target = ReadChord(row, "target");
                    if (!ids.Add(source.Id) || source.Id == target.Id) throw new FormatException("Недопустимое правило.");
                    result.Add(new Rule((string)row.Attribute("name") ?? "", source, target, (bool)row.Attribute("enabled")));
                }
                return result;
            }
            catch (Exception ex)
            {
                throw new InvalidDataException("Не удалось прочитать правила из файла\n" + path + "\n\n" + ex.Message, ex);
            }
        }
        internal void Save(IEnumerable<Rule> rules)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                var root = new XElement("rules", new XAttribute("version", 1),
                    rules.Select(r => new XElement("rule", new XAttribute("name", r.Name),
                        new XAttribute("enabled", r.Enabled), new XAttribute("sourceScan", r.Source.Key.Scan),
                        new XAttribute("sourceMods", (int)r.Source.Mods), new XAttribute("targetScan", r.Target.Key.Scan),
                        new XAttribute("targetMods", (int)r.Target.Mods))));
                root.Save(temp);
                // Both paths share a directory. Publish the entire new file in one rename.
                const int replaceExisting = 1, writeThrough = 8;
                if (!MoveFileEx(temp, path, replaceExisting | writeThrough))
                    throw new Win32Exception(Marshal.GetLastWin32Error());
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }

    internal static class Startup
    {
        internal const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        internal const string ValueName = "AltKeys";
        internal static bool IsEnabled(string path, string executable)
        {
            using (var key = Registry.CurrentUser.OpenSubKey(path))
                return key != null && String.Equals(key.GetValue(ValueName) as string,
                    Command(executable), StringComparison.OrdinalIgnoreCase);
        }
        internal static void Set(string path, string executable, bool enabled)
        {
            using (var key = Registry.CurrentUser.CreateSubKey(path))
            {
                if (enabled) key.SetValue(ValueName, Command(executable), RegistryValueKind.String);
                else key.DeleteValue(ValueName, false);
            }
        }
        private static string Command(string executable) { return "\"" + executable + "\" --tray"; }
    }
}
