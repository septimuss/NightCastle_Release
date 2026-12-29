using System.Collections.Generic;
using NightCastle.Tooling;
using UnityEditor;
using UnityEngine;

namespace NightCastle.EditorTools
{
    internal static class EnemyTools
    {
        [NCCommand("enemy.selection", "Enemy", "선택한 적 검사", NCTab.Routine, NCAction.Check,
            "Hierarchy 또는 Project에서 선택한 오브젝트와 하위의 EnemyController를 검사합니다.", 10)]
        static void Selected()
        {
            var seen = new HashSet<EnemyController>();
            int issues = 0;
            foreach (var root in Selection.gameObjects) Inspect(root, seen, ref issues);
            if (seen.Count == 0) Debug.LogWarning("[Enemy] EnemyController를 포함한 적 루트나 프리팹을 선택하세요.");
            else Report(seen.Count, issues);
        }

        [NCCommand("enemy.prefabs", "Enemy", "전체 적 프리팹 검사", NCTab.Routine, NCAction.Check,
            "Assets 내 프리팹의 적 구성과 성장 단계별 연결을 읽습니다. 씬 전용 배치는 선택 검사로 확인하세요.", 20)]
        static void Prefabs()
        {
            var ids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
            var seen = new HashSet<EnemyController>();
            int issues = 0;
            try
            {
                for (int i = 0; i < ids.Length; i++)
                {
                    var path = AssetDatabase.GUIDToAssetPath(ids[i]);
                    if (i % 25 == 0 && EditorUtility.DisplayCancelableProgressBar("Night Castle · Enemy", path, (float)i / ids.Length))
                    {
                        Debug.LogWarning($"[Enemy] 검사 취소 · {i}/{ids.Length} 프리팹 확인");
                        return;
                    }
                    var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (root) Inspect(root, seen, ref issues);
                    else { issues++; Debug.LogWarning("[Enemy] 로드 실패 · " + path); }
                }
            }
            finally { EditorUtility.ClearProgressBar(); }
            Report(seen.Count, issues);
        }

        static void Report(int count, int issues) =>
            Debug.Log($"[Enemy] EnemyController {count}개 · 확인할 항목 {issues}건");

        static void Inspect(GameObject root, HashSet<EnemyController> seen, ref int issues)
        {
            if (!root) return;
            foreach (var enemy in root.GetComponentsInChildren<EnemyController>(true))
            {
                if (!seen.Add(enemy)) continue;
                var problems = new List<string>();
                if (!enemy.GetComponent<Rigidbody2D>()) problems.Add("Rigidbody2D 없음");
                if (!enemy.GetComponent<StatsManager>()) problems.Add("StatsManager 없음");
                var data = new SerializedObject(enemy);
                var wave = data.FindProperty("waveMode");
                var perDay = data.FindProperty("perDay");
                if (wave == null || perDay == null) problems.Add("waveMode / perDay 필드 확인 필요");
                else if (!wave.boolValue && perDay.intValue <= 0) problems.Add("일반 성장의 perDay가 0 이하");
                if (enemy.sprites == null || enemy.sprites.Length == 0) problems.Add("sprites 비어 있음");
                else for (int i = 0; i < enemy.sprites.Length; i++)
                {
                    var model = enemy.sprites[i];
                    if (!model) { problems.Add($"sprites[{i}] 누락"); continue; }
                    if (!model.GetComponent<FXManager>()) problems.Add($"sprites[{i}] FXManager 없음");
                    if (!model.GetComponent<Animator>()) problems.Add($"sprites[{i}] Animator 확인 필요");
                    if (!model.GetComponent<EnemyCombat>()) problems.Add($"sprites[{i}] EnemyCombat 확인 필요");
                }
                if (problems.Count == 0) continue;
                issues += problems.Count;
                string source = AssetDatabase.GetAssetPath(enemy.gameObject);
                if (string.IsNullOrEmpty(source)) source = enemy.gameObject.scene.path;
                Debug.LogWarning($"[Enemy] {source} / {enemy.name}\n" + string.Join("\n", problems), enemy);
            }
        }
    }
}
