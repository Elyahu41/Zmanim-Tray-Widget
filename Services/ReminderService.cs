using ZmanimTray.Models;

namespace ZmanimTray.Services;

/// <summary>
/// Checks every tick whether a reminder is due and shows it. A reminder fires once,
/// within a short grace window, so reminders missed while the PC slept are skipped.
/// </summary>
public sealed class ReminderService
{
    static readonly TimeSpan Grace = TimeSpan.FromMinutes(3);
    readonly HashSet<string> _fired = [];

    public event Action<string, string>? ReminderDue; // title, body

    public void Check(LocationInfo? loc, AppSettings s)
    {
        if (loc is null || !s.RemindersEnabled || s.Reminders.Count == 0) return;

        var now = DateTimeOffset.Now;
        var defs = s.Reminders.Keys.Where(ZmanCatalog.ById.ContainsKey).Select(id => ZmanCatalog.ById[id]).ToList();
        var today = ZmanimService.Today(loc);

        foreach (var date in new[] { today, today.AddDays(1) })
        {
            foreach (var r in ZmanimService.Compute(date, loc, s, defs))
            {
                if (r.Time is not { } t) continue;
                var minutes = s.Reminders[r.Def.Id];
                var fireAt = t.AddMinutes(-minutes);
                if (now < fireAt || now > fireAt + Grace) continue;

                var key = $"{r.Def.Id}|{t:O}";
                if (!_fired.Add(key)) continue;

                var when = ZmanimService.FormatTime(t, s);
                var body = minutes > 1 ? Loc.F("{0} is in {1} minutes, at {2}.", r.Def.Name, minutes, when)
                         : minutes == 1 ? Loc.F("{0} is in 1 minute, at {1}.", r.Def.Name, when)
                         : Loc.F("{0} is now ({1}).", r.Def.Name, when);
                ReminderDue?.Invoke(r.Def.Name, body);
            }
        }

        if (_fired.Count > 500) _fired.Clear();
    }
}
