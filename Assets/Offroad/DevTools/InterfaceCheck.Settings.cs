#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Offroad
{
    /// <summary>"interface-settings": the settings where they are tightest, on the smallest screen with the largest text. Each line is reached by moving the list, and no setting stands on two pages.</summary>
    internal partial class InterfaceCheck
    {
        private IEnumerator SettingsWhole()
        {
            yield return Load();
            yield return Use(1280, 720, 40);
            Options.Set(Option.TextSize, 2);
            yield return Tap(Texts.Settings);
            var page = _screens.SettingsPage;
            const BindingFlags hidden = BindingFlags.Instance | BindingFlags.NonPublic;
            var rows = ((IEnumerable)typeof(SettingsPage).GetField("_rows", hidden).GetValue(page)).Cast<object>().ToList();
            object Of(object row, string field) => row.GetType().GetField(field).GetValue(row);
            // A line with an action of its own only borrows the name of an option.
            string twice = string.Join(", ", rows.Where(r => Of(r, "Now") == null).GroupBy(r => Of(r, "Option")).Where(g => g.Count() > 1).Select(g => g.Key));
            Report("settings: each stands on one page only", rows.Count > 30 && twice == "", $"{rows.Count} lines {twice}");

            string[] tabs = { Texts.Controls, Texts.Picture, Texts.Reading, Texts.TrialTruck, Texts.TrialPlace, Texts.TrialLoad, Texts.TrialSound };
            var lost = new List<string>();
            var counts = new List<string>();
            for (int group = 0; group < tabs.Length; group++)
            {
                yield return Tap(tabs[group]);
                page.List.MoveTo(0f);
                yield return null;
                if (group == 0) yield return Shot("settings-1-controls-top");
                var mine = rows.Where(r => (int)Of(r, "Group") == group).ToList();
                foreach (object row in mine)
                {
                    var press = ((Press[])Of(row, "Choices"))[0];
                    page.List.Bring(-press.Rect.anchoredPosition.y, press.Rect.rect.height);
                    yield return null;
                    Rect at = OnScreen(press.Rect), view = OnScreen(page.List.View);
                    if (at.yMin < view.yMin - 1f || at.yMax > view.yMax + 1f) lost.Add(press.name);
                }
                counts.Add($"{tabs[group]} {mine.Count}");
                if (group == 0) { page.List.MoveTo(page.List.Most); yield return null; yield return Shot("settings-2-controls-end"); }
            }
            Report("settings: every line comes wholly into sight on the smallest screen with the largest text", lost.Count == 0, $"{string.Join(", ", counts)}; not: {string.Join(", ", lost)}");
            Options.Set(Option.TextSize, 0);
            yield return Use(_width, _height, _edge);
        }
    }
}
#endif
