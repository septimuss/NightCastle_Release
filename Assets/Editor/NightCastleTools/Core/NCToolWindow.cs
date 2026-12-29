using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace NightCastle.Tooling
{
    public sealed class NCToolWindow : EditorWindow
    {
        static readonly string[] TabNames = { "반복 작업", "테스트", "설치 · 복구", "관리" };
        static readonly string[] ActionNames = { "검사", "보고서", "생성", "변경", "제거", "전환", "장착" };
        const int Manage = 3;
        readonly List<string> errors = new List<string>();
        List<NCEntry> entries;
        List<string> legacy;
        string[] modules;
        string prefix;
        string query = "";
        int tab, module;
        Vector2 scroll;

        [MenuItem(NCRegistry.MenuPath, false, 10)]
        public static void Open() => GetWindow<NCToolWindow>("NC Tools").Show();

        void OnEnable()
        {
            minSize = new Vector2(510, 335);
            titleContent = new GUIContent("NC Tools");
            prefix = "NC.Tools.v1." + Hash128.Compute(Application.dataPath) + ".";
            tab = 0;
            Reload();
            EditorApplication.playModeStateChanged += PlayChanged;
        }
        void OnDisable() => EditorApplication.playModeStateChanged -= PlayChanged;
        void PlayChanged(PlayModeStateChange change) => Repaint();
        void OnSelectionChange() => Repaint();
        void Reload()
        {
            errors.Clear();
            entries = NCRegistry.Collect(errors);
            legacy = NCRegistry.LegacyMenus(errors);
            modules = new[] { "전체 모듈" }.Concat(entries.Select(x => x.Info.Module).Distinct()).ToArray();
            module = 0;
            scroll = Vector2.zero;
        }

        string ModuleKey(string name) => prefix + "module." + name;
        string CommandKey(NCEntry item) => prefix + "command." + item.Info.Id;
        static bool Visible(string key) => EditorPrefs.GetBool(key, true);
        bool Enabled(NCEntry item) => Visible(ModuleKey(item.Info.Module)) && Visible(CommandKey(item));
        static bool Preference(string key, string label, GUIStyle style)
        {
            bool old = Visible(key);
            bool next = EditorGUILayout.ToggleLeft(label, old, style);
            if (old != next) EditorPrefs.SetBool(key, next);
            return next;
        }
        bool Matches(NCEntry item) => (module == 0 || modules[module] == item.Info.Module) &&
            (string.IsNullOrWhiteSpace(query) || item.SearchText.IndexOf(query.Trim(), StringComparison.OrdinalIgnoreCase) >= 0);

        void OnGUI()
        {
            if (entries == null) Reload();
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("NIGHT CASTLE", EditorStyles.boldLabel, GUILayout.Width(108));
                GUILayout.FlexibleSpace();
                GUILayout.Label(EditorApplication.isPlaying ? "PLAY" : "EDIT", EditorStyles.miniBoldLabel);
                if (GUILayout.Button("다시 검색", EditorStyles.toolbarButton)) { Reload(); GUIUtility.ExitGUI(); }
            }
            GUILayout.Space(6);
            int next = GUILayout.Toolbar(tab, TabNames, GUILayout.Height(25));
            if (next != tab)
            {
                tab = next;
                module = 0;
                query = "";
                scroll = Vector2.zero;
                GUI.FocusControl(null);
                GUIUtility.ExitGUI();
            }
            GUILayout.Space(4);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUI.BeginChangeCheck();
                module = EditorGUILayout.Popup(module, modules, GUILayout.Width(148));
                query = EditorGUILayout.TextField(query, EditorStyles.toolbarSearchField);
                if (GUILayout.Button("초기화", EditorStyles.miniButton, GUILayout.Width(55)))
                {
                    query = "";
                    module = 0;
                    GUI.FocusControl(null);
                    scroll = Vector2.zero;
                }
                if (EditorGUI.EndChangeCheck()) scroll = Vector2.zero;
            }
            if (errors.Count > 0 && tab != Manage)
                EditorGUILayout.HelpBox($"등록 오류 {errors.Count}건 · 관리 탭에서 확인하세요.", MessageType.Error);
            if (tab == (int)NCTab.Maintenance)
                EditorGUILayout.HelpBox("초기 설치나 복구가 필요할 때만 실행하세요. 씬, 프리팹 또는 소스가 변경될 수 있습니다.", MessageType.Warning);
            if (tab == Manage)
                EditorGUILayout.HelpBox("체크를 해제하면 이 프로젝트의 내 도구 목록에서 숨깁니다. 파일과 게임 데이터는 그대로 유지됩니다.", MessageType.Info);

            using (var area = new EditorGUILayout.ScrollViewScope(scroll))
            {
                scroll = area.scrollPosition;
                if (tab == Manage) DrawManagement();
                else DrawCommands();
            }
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label($"표시 {entries.Count(Enabled)} / 등록 {entries.Count}", EditorStyles.miniLabel);
                GUILayout.FlexibleSpace();
                GUILayout.Label(legacy.Count > 0 ? $"기존 메뉴 {legacy.Count}개 · 관리 탭 확인" :
                    "실행 결과는 Console에서 확인", EditorStyles.miniLabel);
            }
        }

        void DrawManagement()
        {
            foreach (var error in errors) EditorGUILayout.HelpBox(error, MessageType.Error);
            if (legacy.Count != 0)
            {
                EditorGUILayout.LabelField("기존 메뉴 등록", EditorStyles.boldLabel);
                EditorGUILayout.HelpBox("아래 메뉴는 아직 [MenuItem]을 사용합니다. 소유 모듈을 확인한 뒤 프로젝트 도구만 이전하세요.", MessageType.Warning);
                foreach (string old in legacy) EditorGUILayout.LabelField(old, EditorStyles.wordWrappedLabel);
            }
            if (GUILayout.Button("등록 상태 검사 · Console")) NCRegistryCheck.Run();
            if (GUILayout.Button("모든 모듈과 명령 다시 표시"))
            {
                foreach (var x in entries)
                {
                    EditorPrefs.DeleteKey(ModuleKey(x.Info.Module));
                    EditorPrefs.DeleteKey(CommandKey(x));
                }
            }
            foreach (var group in entries.Where(Matches).GroupBy(x => x.Info.Module))
            {
                using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                {
                    bool shown = Preference(ModuleKey(group.Key), group.Key, EditorStyles.boldLabel);
                    using (new EditorGUI.DisabledScope(!shown))
                    foreach (var item in group)
                    {
                        Preference(CommandKey(item), "   " + TabNames[(int)item.Info.Tab] + "   /   " + item.Info.Title, EditorStyles.label);
                        EditorGUILayout.LabelField("        " + item.Source, EditorStyles.miniLabel);
                    }
                }
            }
        }

        void DrawCommands()
        {
            var shown = entries.Where(x => (int)x.Info.Tab == tab && Enabled(x) && Matches(x)).ToList();
            if (shown.Count == 0)
                EditorGUILayout.HelpBox("이 탭에 표시할 도구가 없습니다. 검색 조건과 관리 탭의 표시 설정을 확인하세요.", MessageType.Info);
            foreach (var group in shown.GroupBy(x => x.Info.Module))
            {
                GUILayout.Space(6);
                EditorGUILayout.LabelField(group.Key + "   /   " + group.Count(), EditorStyles.boldLabel);
                foreach (var item in group)
                {
                    var a = item.Info;
                    string reason = NCRegistry.Blocked(item);
                    string state = "";
                    if (item.ReadState != null)
                    {
                        try { state = item.ReadState() ? "  [ON]" : "  [OFF]"; }
                        catch (Exception ex) { reason = ex.Message; }
                    }
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            GUILayout.Label(new GUIContent(a.Title + state, item.Source + "\n" + a.Legacy), EditorStyles.boldLabel);
                            GUILayout.FlexibleSpace();
                            using (new EditorGUI.DisabledScope(reason != null))
                            {
                                if (GUILayout.Button(ActionNames[(int)a.Action], GUILayout.Width(75)))
                                {
                                    // Do not open scenes, reimport assets or invoke a modal inside IMGUI layout.
                                    EditorApplication.delayCall += () =>
                                    {
                                        if (!this || !Enabled(item)) return;
                                        NCRegistry.Execute(item);
                                        if (this) Repaint();
                                    };
                                }
                            }
                        }
                        EditorGUILayout.LabelField(a.Details, EditorStyles.wordWrappedLabel);
                        if (reason != null) EditorGUILayout.LabelField(reason, EditorStyles.miniBoldLabel);
                    }
                }
            }
        }
    }
}
