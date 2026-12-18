using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace PowerTimer;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

public sealed class MainForm : Form
{
    readonly Color bg = Color.FromArgb(12, 16, 28);
    readonly Color panel = Color.FromArgb(23, 29, 46);
    readonly Color panel2 = Color.FromArgb(30, 38, 59);
    readonly Color muted = Color.FromArgb(151, 164, 193);
    readonly Color accent = Color.FromArgb(112, 132, 255);
    readonly NumericUpDown hours = new() { Minimum = 0, Maximum = 999, Value = 1 };
    readonly NumericUpDown minutes = new() { Minimum = 0, Maximum = 59, Value = 0 };
    readonly ComboBox action = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    readonly Label countdown = new();
    readonly Label status = new();
    readonly Label selectedPreset = new();
    readonly Button start = new();
    readonly Button cancel = new();
    readonly List<Button> presetButtons = new();
    readonly System.Windows.Forms.Timer uiTimer = new() { Interval = 250 };
    DateTime endAt;
    bool scheduled;
    int selectedMinutes = 60;

    public MainForm()
    {
        Text = "Power Timer";
        ClientSize = new Size(520, 650);
        MinimumSize = new Size(536, 689);
        MaximumSize = new Size(536, 689);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        BackColor = bg;
        ForeColor = Color.White;
        Font = new Font("Segoe UI", 10);

        var header = new Panel { BackColor = bg, Location = new Point(28, 22), Size = new Size(464, 62) };
        var logo = new Label { Text = "◷", Font = new Font("Segoe UI Symbol", 28), ForeColor = accent, Location = new Point(0, 0), Size = new Size(52, 52), TextAlign = ContentAlignment.MiddleCenter };
        var title = new Label { Text = "Power Timer", Font = new Font("Segoe UI Semibold", 21, FontStyle.Bold), ForeColor = Color.White, Location = new Point(58, 2), AutoSize = true };
        var subtitle = new Label { Text = "Schedule your PC power action", Font = new Font("Segoe UI", 9), ForeColor = muted, Location = new Point(60, 38), AutoSize = true };
        header.Controls.AddRange(new Control[] { logo, title, subtitle });
        Controls.Add(header);

        var timerCard = Card(28, 100, 464, 205);
        AddCardTitle(timerCard, "SET TIMER", "Choose a quick preset or enter a custom time");
        selectedPreset.Text = "1 hour selected";
        selectedPreset.ForeColor = accent;
        selectedPreset.Font = new Font("Segoe UI Semibold", 9, FontStyle.Bold);
        selectedPreset.AutoSize = true;
        selectedPreset.Location = new Point(22, 66);
        timerCard.Controls.Add(selectedPreset);

        string[] labels = { "15 min", "30 min", "1 hour", "2 hours", "4 hours", "8 hours" };
        int[] values = { 15, 30, 60, 120, 240, 480 };
        for (int i = 0; i < labels.Length; i++)
        {
            int idx = i;
            var b = new Button { Text = labels[i], Tag = values[i], Size = new Size(124, 38), Location = new Point(22 + (i % 3) * 137, 94 + (i / 3) * 48) };
            StyleButton(b, panel2, Color.White, false);
            b.Click += (_, _) => SelectPreset((int)b.Tag);
            presetButtons.Add(b);
            timerCard.Controls.Add(b);
        }
        Controls.Add(timerCard);

        var customCard = Card(28, 323, 464, 119);
        AddCardTitle(customCard, "CUSTOM TIME", "Fine-tune your countdown");
        AddFieldLabel(customCard, "Hours", 22, 65);
        AddFieldLabel(customCard, "Minutes", 235, 65);
        StyleNumber(hours); hours.SetBounds(22, 84, 190, 34);
        StyleNumber(minutes); minutes.SetBounds(235, 84, 190, 34);
        hours.ValueChanged += (_, _) => CustomChanged();
        minutes.ValueChanged += (_, _) => CustomChanged();
        customCard.Controls.Add(hours);
        customCard.Controls.Add(minutes);
        Controls.Add(customCard);

        var actionCard = Card(28, 460, 464, 82);
        AddFieldLabel(actionCard, "WHEN THE TIMER ENDS", 22, 13);
        action.Items.AddRange(new object[] { "⏻   Shut down Windows", "↻   Restart Windows" });
        action.SelectedIndex = 0;
        action.FlatStyle = FlatStyle.Flat;
        action.BackColor = panel2;
        action.ForeColor = Color.White;
        action.Font = new Font("Segoe UI", 10);
        action.SetBounds(22, 37, 420, 32);
        actionCard.Controls.Add(action);
        Controls.Add(actionCard);

        var bottom = Card(28, 560, 464, 68);
        countdown.Text = "01:00:00";
        countdown.Font = new Font("Segoe UI Semibold", 25, FontStyle.Bold);
        countdown.ForeColor = Color.White;
        countdown.TextAlign = ContentAlignment.MiddleCenter;
        countdown.SetBounds(12, 7, 180, 48);
        bottom.Controls.Add(countdown);

        start.Text = "START";
        StyleButton(start, accent, Color.White, true);
        start.SetBounds(207, 14, 110, 40);
        start.Click += (_, _) => StartTimer();
        bottom.Controls.Add(start);

        cancel.Text = "CANCEL";
        StyleButton(cancel, Color.FromArgb(65, 43, 58), Color.FromArgb(255, 145, 160), true);
        cancel.SetBounds(327, 14, 112, 40);
        cancel.Click += (_, _) => CancelTimer();
        bottom.Controls.Add(cancel);
        Controls.Add(bottom);

        status.Text = "●  READY  —  No active timer";
        status.ForeColor = muted;
        status.Font = new Font("Segoe UI", 8.5f);
        status.TextAlign = ContentAlignment.MiddleCenter;
        status.SetBounds(28, 631, 464, 18);
        Controls.Add(status);

        uiTimer.Tick += (_, _) => UpdateCountdown();
        SelectPreset(60);
    }

    Panel Card(int x, int y, int w, int h)
    {
        var p = new Panel { Location = new Point(x, y), Size = new Size(w, h), BackColor = panel };
        p.Paint += (_, e) => {
            using var pen = new Pen(Color.FromArgb(43, 53, 78));
            e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
        };
        return p;
    }

    void AddCardTitle(Panel p, string title, string subtitle)
    {
        p.Controls.Add(new Label { Text = title, Location = new Point(22, 14), AutoSize = true, ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 10, FontStyle.Bold) });
        p.Controls.Add(new Label { Text = subtitle, Location = new Point(22, 38), AutoSize = true, ForeColor = muted, Font = new Font("Segoe UI", 8.5f) });
    }

    void AddFieldLabel(Control parent, string text, int x, int y)
    {
        parent.Controls.Add(new Label { Text = text, Location = new Point(x, y), AutoSize = true, ForeColor = muted, Font = new Font("Segoe UI", 8.5f) });
    }

    void StyleNumber(NumericUpDown n)
    {
        n.Font = new Font("Segoe UI", 12);
        n.BackColor = panel2;
        n.ForeColor = Color.White;
        n.BorderStyle = BorderStyle.FixedSingle;
        n.TextAlign = HorizontalAlignment.Center;
    }

    void StyleButton(Button b, Color back, Color fore, bool bold)
    {
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = 0;
        b.BackColor = back;
        b.ForeColor = fore;
        b.Font = new Font("Segoe UI Semibold", 9, bold ? FontStyle.Bold : FontStyle.Regular);
        b.Cursor = Cursors.Hand;
    }

    void SelectPreset(int totalMinutes)
    {
        if (scheduled) return;
        selectedMinutes = totalMinutes;
        hours.Value = totalMinutes / 60;
        minutes.Value = totalMinutes % 60;
        selectedPreset.Text = $"{PresetName(totalMinutes)} selected";
        foreach (var b in presetButtons)
        {
            bool selected = (int)b.Tag! == totalMinutes;
            b.BackColor = selected ? Color.FromArgb(54, 68, 119) : panel2;
            b.ForeColor = selected ? Color.FromArgb(190, 201, 255) : Color.White;
            b.FlatAppearance.BorderSize = selected ? 1 : 0;
            b.FlatAppearance.BorderColor = accent;
        }
        UpdateIdleDisplay();
    }

    string PresetName(int m) => m switch {
        15 => "15 minutes", 30 => "30 minutes", 60 => "1 hour",
        120 => "2 hours", 240 => "4 hours", 480 => "8 hours",
        _ => $"{m / 60}h {m % 60}m"
    };

    void CustomChanged()
    {
        if (scheduled) return;
        foreach (var b in presetButtons)
        {
            bool selected = (int)b.Tag! == (int)hours.Value * 60 + (int)minutes.Value;
            b.BackColor = selected ? Color.FromArgb(54, 68, 119) : panel2;
            b.ForeColor = selected ? Color.FromArgb(190, 201, 255) : Color.White;
            b.FlatAppearance.BorderSize = selected ? 1 : 0;
            b.FlatAppearance.BorderColor = accent;
        }
        selectedPreset.Text = "Custom time";
        UpdateIdleDisplay();
    }

    void StartTimer()
    {
        if (scheduled) return;
        long seconds = (long)hours.Value * 3600 + (long)minutes.Value * 60;
        if (seconds <= 0)
        {
            MessageBox.Show("Choose a timer duration greater than zero.", "Invalid timer", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        string args = (action.SelectedIndex == 1 ? "/r" : "/s") + " /t " + seconds;
        try
        {
            Process.Start(new ProcessStartInfo { FileName = "shutdown.exe", Arguments = args, UseShellExecute = false, CreateNoWindow = true });
            endAt = DateTime.Now.AddSeconds(seconds);
            scheduled = true;
            SetInputsEnabled(false);
            start.Enabled = false;
            status.Text = action.SelectedIndex == 1 ? "●  RESTART SCHEDULED" : "●  SHUTDOWN SCHEDULED";
            status.ForeColor = Color.FromArgb(255, 190, 112);
            uiTimer.Start();
            UpdateCountdown();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not schedule the Windows action:\n" + ex.Message, "Power Timer", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    void CancelTimer()
    {
        if (!scheduled)
        {
            RunShutdown("/a");
            status.Text = "●  READY  —  No active timer";
            status.ForeColor = muted;
            return;
        }

        RunShutdown("/a");
        scheduled = false;
        uiTimer.Stop();
        SetInputsEnabled(true);
        start.Enabled = true;
        status.Text = "●  TIMER CANCELLED";
        status.ForeColor = Color.FromArgb(112, 220, 170);
        UpdateIdleDisplay();
    }

    void SetInputsEnabled(bool enabled)
    {
        hours.Enabled = minutes.Enabled = action.Enabled = enabled;
        foreach (var b in presetButtons) b.Enabled = enabled;
    }

    static void RunShutdown(string args)
    {
        try { Process.Start(new ProcessStartInfo { FileName = "shutdown.exe", Arguments = args, UseShellExecute = false, CreateNoWindow = true }); }
        catch { }
    }

    void UpdateCountdown()
    {
        TimeSpan remaining = endAt - DateTime.Now;
        if (remaining <= TimeSpan.Zero)
        {
            countdown.Text = "00:00:00";
            uiTimer.Stop();
            scheduled = false;
            status.Text = "●  WINDOWS ACTION STARTING";
            status.ForeColor = Color.FromArgb(255, 190, 112);
            return;
        }
        countdown.Text = $"{(int)remaining.TotalHours:00}:{remaining.Minutes:00}:{remaining.Seconds:00}";
    }

    void UpdateIdleDisplay()
    {
        long seconds = (long)hours.Value * 3600 + (long)minutes.Value * 60;
        TimeSpan t = TimeSpan.FromSeconds(seconds);
        countdown.Text = $"{(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}";
    }
}
