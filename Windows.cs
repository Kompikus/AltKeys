using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AltKeys
{
    internal static class Ui
    {
        internal static readonly Color Ink = Color.FromArgb(29, 42, 48);
        internal static readonly Color Muted = Color.FromArgb(76, 96, 103);
        internal static readonly Color Accent = Color.FromArgb(14, 102, 99);
        internal static readonly Color Edge = Color.FromArgb(190, 202, 205);
        internal static readonly Font Body = new Font("Segoe UI", 9.5f);
        internal static readonly Font Strong = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        internal static readonly Font Title = new Font("Segoe UI", 17f, FontStyle.Bold);
        internal static Label Label(string value, Font font, Color ink)
        {
            return new Label { Text = value, Font = font, ForeColor = ink, AutoSize = true,
                Anchor = AnchorStyles.Left, Margin = new Padding(0) };
        }
        internal static Button Button(string value, bool primary)
        {
            var b = new Button { Text = value, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                MinimumSize = new Size(0, 32), Padding = new Padding(11, 2, 11, 2),
                Margin = new Padding(0, 0, 8, 0), FlatStyle = FlatStyle.Flat, UseVisualStyleBackColor = false,
                BackColor = primary ? Accent : Color.White, ForeColor = primary ? Color.White : Ink };
            b.FlatAppearance.BorderColor = primary ? Accent : Edge;
            return b;
        }
        internal static TableLayoutPanel Rows()
        {
            var t = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Margin = Padding.Empty };
            t.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            return t;
        }
        internal static void Row(TableLayoutPanel t, Control c, bool fill)
        {
            int i = t.RowStyles.Count;
            t.RowCount = i + 1;
            t.RowStyles.Add(new RowStyle(fill ? SizeType.Percent : SizeType.AutoSize, fill ? 100 : 0));
            t.Controls.Add(c, 0, i);
        }
        internal static FlowLayoutPanel Flow()
        {
            return new FlowLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Fill, WrapContents = false, Margin = Padding.Empty };
        }
        internal static void Error(IWin32Window owner, string message)
        {
            MessageBox.Show(owner, message, "Замена клавиш", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    internal sealed class ChordPicker : GroupBox
    {
        private readonly ComboBox key = new ComboBox();
        private readonly Dictionary<Mods, CheckBox> checks = new Dictionary<Mods, CheckBox>();
        internal ChordPicker(string title, Chord initial)
        {
            Text = title; Dock = DockStyle.Fill; ForeColor = Ui.Ink;
            Padding = new Padding(12, 9, 12, 10);
            var t = Ui.Rows();
            key.DropDownStyle = ComboBoxStyle.DropDownList;
            key.AccessibleName = title + ", клавиша";
            key.Dock = DockStyle.Top; key.Margin = new Padding(0, 2, 0, 6);
            key.Items.AddRange(KeysTable.All.ToArray());
            key.SelectedItem = initial.Key;
            Ui.Row(t, key, false);
            var buttons = new TableLayoutPanel { ColumnCount = 2, RowCount = 2, Dock = DockStyle.Fill, Margin = Padding.Empty };
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            int n = 0;
            foreach (Mods mod in new[] { Mods.Ctrl, Mods.Alt, Mods.Shift, Mods.Win })
            {
                var b = new CheckBox { Text = mod.ToString(), AutoSize = true,
                    Checked = (initial.Mods & mod) != 0, Margin = new Padding(0, 3, 0, 0) };
                checks.Add(mod, b); buttons.Controls.Add(b, n % 2, n / 2); n++;
            }
            Ui.Row(t, buttons, true);
            Controls.Add(t);
        }
        internal Chord Value
        {
            get
            {
                Mods mods = Mods.None;
                foreach (var pair in checks) if (pair.Value.Checked) mods |= pair.Key;
                return new Chord(mods, (Key)key.SelectedItem);
            }
        }
    }

    internal sealed class RuleEditor : Form
    {
        internal Rule Result { get; private set; }
        internal RuleEditor(Rule existing, IEnumerable<Rule> others)
        {
            Text = existing == null ? "Новое правило" : "Изменить правило";
            AutoScaleDimensions = new SizeF(96,96); AutoScaleMode = AutoScaleMode.Dpi;
            Font = Ui.Body; BackColor = Color.White; ForeColor = Ui.Ink;
            FormBorderStyle = FormBorderStyle.FixedDialog; MinimizeBox = MaximizeBox = false;
            ShowInTaskbar = false; ShowIcon = false; StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(466, 308); Padding = new Padding(18);
            var rows = Ui.Rows();
            var nameLabel = Ui.Label("Название", Ui.Strong, Ui.Ink);
            Ui.Row(rows, nameLabel, false);
            var name = new TextBox { Text = existing == null ? "" : existing.Name,
                MaxLength = 100, Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 10) };
            Ui.Row(rows, name, false);
            var pair = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, Dock = DockStyle.Fill, Margin = Padding.Empty };
            pair.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            pair.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            var source = new ChordPicker("При нажатии", existing == null ? new Chord(Mods.Alt, KeysTable.ByScan[0x21]) : existing.Source);
            var target = new ChordPicker("Выполнить", existing == null ? new Chord(Mods.Ctrl, KeysTable.ByScan[0x21]) : existing.Target);
            source.Margin = new Padding(0, 0, 6, 0); target.Margin = new Padding(6, 0, 0, 0);
            pair.Controls.Add(source, 0, 0); pair.Controls.Add(target, 1, 0); Ui.Row(rows, pair, true);
            var note = Ui.Label("Буквы указаны по латинским клавишам QWERTY.", Ui.Body, Ui.Muted);
            note.Margin = new Padding(0, 9, 0, 12); Ui.Row(rows, note, false);
            var actions = Ui.Flow(); actions.FlowDirection = FlowDirection.RightToLeft;
            var save = Ui.Button("Сохранить", true); save.Margin = Padding.Empty;
            var cancel = Ui.Button("Отмена", false); cancel.DialogResult = DialogResult.Cancel;
            actions.Controls.Add(save); actions.Controls.Add(cancel);
            Ui.Row(rows, actions, false); Controls.Add(rows);
            AcceptButton = save; CancelButton = cancel;
            save.Click += delegate {
                Chord from = source.Value, to = target.Value;
                if (from.Id == to.Id) { Ui.Error(this, "Выберите разные сочетания для нажатия и замены."); return; }
                if (others.Any(r => r != existing && r.Source.Id == from.Id))
                { Ui.Error(this, "Для сочетания «" + from + "» уже есть правило."); return; }
                string title = name.Text.Trim();
                Result = new Rule(title.Length == 0 ? to.ToString() : title, from, to, existing == null || existing.Enabled);
                DialogResult = DialogResult.OK;
            };
        }
    }

    internal sealed class MainWindow : Form
    {
        [DllImport("user32")] private static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32")] private static extern bool ShowWindow(IntPtr hwnd, int command);
        private readonly SettingsStore store;
        private readonly Keyboard keyboard;
        private List<Rule> rules;
        private readonly ListView list = new ListView();
        private readonly Label count = Ui.Label("", Ui.Strong, Ui.Accent);
        private readonly Button edit = Ui.Button("Изменить", false), remove = Ui.Button("Удалить", false);
        private readonly CheckBox startup = new CheckBox();
        private readonly NotifyIcon tray;
        private readonly ContextMenuStrip trayMenu;
        private bool building, quitting;

        internal MainWindow(SettingsStore store, List<Rule> rules, Keyboard keyboard, Icon icon)
        {
            this.store = store; this.rules = rules; this.keyboard = keyboard;
            Text = "Замена клавиш"; Icon = icon;
            AutoScaleDimensions = new SizeF(96,96); AutoScaleMode = AutoScaleMode.Dpi;
            Font = Ui.Body; BackColor = Color.White; ForeColor = Ui.Ink;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(578, 407); MinimumSize = new Size(548, 408);
            var rows = Ui.Rows(); rows.Padding = new Padding(20, 15, 20, 13);
            var header = new TableLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, ColumnCount = 3,
                RowCount = 1, Margin = new Padding(0, 0, 0, 16) };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            var logo = new PictureBox { Size = new Size(34, 34), SizeMode = PictureBoxSizeMode.Zoom,
                Image = icon.ToBitmap(), Margin = new Padding(0, 0, 10, 0), Anchor = AnchorStyles.Left };
            header.Controls.Add(logo, 0, 0); header.Controls.Add(Ui.Label(Text, Ui.Title, Ui.Ink), 1, 0);
            header.Controls.Add(count, 2, 0); Ui.Row(rows, header, false);

            list.View = View.Details; list.CheckBoxes = true; list.FullRowSelect = true; list.MultiSelect = false;
            list.HideSelection = false; list.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            list.AccessibleName = "Правила замены клавиш"; list.Dock = DockStyle.Fill; list.Margin = Padding.Empty;
            list.Columns.Add("Правило"); list.Columns.Add("При нажатии"); list.Columns.Add("Выполнить");
            list.SmallImageList = new ImageList { ImageSize = new Size(1, 26) };
            list.Resize += delegate { ResizeColumns(); };
            list.ItemCheck += OnItemCheck;
            list.SelectedIndexChanged += delegate { UpdateSelection(); };
            list.KeyDown += delegate(object sender, KeyEventArgs e) {
                if (e.KeyCode == Keys.Enter && e.Modifiers == Keys.None)
                { e.SuppressKeyPress = true; EditSelected(); }
            };
            Ui.Row(rows, list, true);
            var bar = Ui.Flow(); bar.Margin = new Padding(0, 10, 0, 14);
            var add = Ui.Button("Добавить", true);
            add.Click += delegate { OpenEditor(-1); };
            edit.Click += delegate { EditSelected(); };
            remove.Click += delegate { RemoveSelected(); };
            bar.Controls.Add(add); bar.Controls.Add(edit); bar.Controls.Add(remove); Ui.Row(rows, bar, false);
            var divider = new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Ui.Edge, Margin = Padding.Empty };
            Ui.Row(rows, divider, false);
            startup.Text = "Запускать при входе в Windows"; startup.AutoSize = true;
            startup.Margin = new Padding(0, 10, 0, 4); startup.Checked = Startup.IsEnabled(Startup.RunKey, Application.ExecutablePath);
            startup.CheckedChanged += OnStartup; Ui.Row(rows, startup, false);
            Ui.Row(rows, Ui.Label("После закрытия окна приложение остаётся в трее.", Ui.Body, Ui.Muted), false);
            Controls.Add(rows);
            trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add("Открыть настройки", null, delegate { ShowSettings(); });
            trayMenu.Items.Add(new ToolStripSeparator());
            trayMenu.Items.Add("Выход", null, delegate { quitting = true; Close(); });
            tray = new NotifyIcon { Text = Text, Icon = icon, ContextMenuStrip = trayMenu, Visible = true };
            tray.MouseClick += delegate(object sender, MouseEventArgs e) { if (e.Button == MouseButtons.Left) ShowSettings(); };
            RefreshList(-1);
        }
        private void ResizeColumns()
        {
            int width = Math.Max(180, list.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 2);
            list.Columns[0].Width = width * 38 / 100;
            list.Columns[1].Width = width * 31 / 100;
            list.Columns[2].Width = width - list.Columns[0].Width - list.Columns[1].Width;
        }
        private int Selected { get { return list.SelectedIndices.Count == 0 ? -1 : list.SelectedIndices[0]; } }
        private void UpdateSelection() { edit.Enabled = remove.Enabled = Selected >= 0; }
        private void UpdateCount() { count.Text = "Включено " + rules.Count(r => r.Enabled) + " из " + rules.Count; }
        private void RefreshList(int selected)
        {
            building = true; list.BeginUpdate();
            try
            {
                list.Items.Clear();
                foreach (var r in rules)
                {
                    var item = new ListViewItem(new[] { r.Name, r.Source.ToString(), r.Target.ToString() });
                    item.Checked = r.Enabled; item.ForeColor = r.Enabled ? Ui.Ink : Ui.Muted;
                    list.Items.Add(item);
                }
                if (selected >= 0 && selected < rules.Count)
                { list.Items[selected].Selected = true; list.Items[selected].Focused = true; list.Items[selected].EnsureVisible(); }
            }
            finally { list.EndUpdate(); building = false; }
            UpdateCount(); UpdateSelection();
        }
        private bool Commit(List<Rule> next)
        {
            try { store.Save(next); }
            catch (Exception ex) { Ui.Error(this, "Не удалось сохранить правила.\n\n" + ex.Message); return false; }
            keyboard.Update(next); rules = next; UpdateCount();
            return true;
        }
        private void OnItemCheck(object sender, ItemCheckEventArgs e)
        {
            if (building) return;
            bool enabled = e.NewValue == CheckState.Checked;
            if (rules[e.Index].Enabled == enabled) return;
            var next = new List<Rule>(rules); next[e.Index] = next[e.Index].WithEnabled(enabled);
            if (!Commit(next)) e.NewValue = e.CurrentValue;
            else list.Items[e.Index].ForeColor = enabled ? Ui.Ink : Ui.Muted;
        }
        private void OpenEditor(int index)
        {
            using (var dialog = new RuleEditor(index < 0 ? null : rules[index], rules))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                var next = new List<Rule>(rules);
                if (index < 0) { index = next.Count; next.Add(dialog.Result); }
                else next[index] = dialog.Result;
                if (Commit(next)) RefreshList(index);
            }
        }
        private void EditSelected() { if (Selected >= 0) OpenEditor(Selected); }
        private void RemoveSelected()
        {
            int index = Selected;
            if (index < 0) return;
            if (MessageBox.Show(this, "Удалить правило «" + rules[index].Name + "»?", Text,
                MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
            var next = new List<Rule>(rules); next.RemoveAt(index);
            if (Commit(next)) RefreshList(Math.Min(index, next.Count - 1));
        }
        private void OnStartup(object sender, EventArgs e)
        {
            try { Startup.Set(Startup.RunKey, Application.ExecutablePath, startup.Checked); }
            catch (Exception ex)
            {
                startup.CheckedChanged -= OnStartup;
                startup.Checked = !startup.Checked;
                startup.CheckedChanged += OnStartup;
                Ui.Error(this, "Не удалось изменить автозапуск.\n\n" + ex.Message);
            }
        }
        internal void ShowSettings()
        {
            Show(); if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
            // Windows can override the first ShowWindow call when a launcher requests a hidden start.
            if (!IsWindowVisible(Handle)) ShowWindow(Handle, 5);
            Activate(); BringToFront();
        }
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (e.CloseReason == CloseReason.UserClosing && !quitting) { e.Cancel = true; Hide(); }
            base.OnFormClosing(e);
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (tray != null) { tray.Visible = false; tray.Dispose(); }
                if (trayMenu != null) trayMenu.Dispose();
                if (list.SmallImageList != null) list.SmallImageList.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
