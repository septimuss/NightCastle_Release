using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace NightCastle.Tooling
{
    // Unity -batchmode -executeMethod NightCastle.Tooling.NCRegistryCheck.Run
    // No command is executed. Modules can be added or removed without updating this check.
    public static class NCRegistryCheck
    {
        public static void Run()
        {
            var errors = new List<string>();
            var items = NCRegistry.Collect(errors);
            if (items.Count == 0) errors.Add("등록된 도구가 없습니다.");
            foreach (var item in items)
            {
                if (item.ReadState == null) continue;
                try { item.ReadState(); }
                catch (Exception e) { errors.Add(item.Source + " · " + e.Message); }
            }
            var old = NCRegistry.LegacyMenus(errors);
            foreach (var path in old) Debug.LogWarning("[NC Tools] 기존 등록 확인 · " + path);
            if (errors.Count > 0) throw new InvalidOperationException(string.Join("\n", errors));
            string counts = string.Join(", ", items.GroupBy(x => x.Info.Tab).Select(g => g.Key + "=" + g.Count()));
            Debug.Log($"[NC Tools] 명령 {items.Count}개 ({counts}), 기존 경로 {old.Count}개\n" +
                string.Join("\n", items.Select(x => x.Info.Id + " · " + x.Source)));
        }
    }
}
