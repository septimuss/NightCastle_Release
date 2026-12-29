using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NightCastle.Tooling
{
    public enum NCTab { Routine, Test, Maintenance }
    public enum NCAction { Check, Report, Generate, Change, Remove, Toggle, Play }
    public enum NCMode { Edit, Play, Both }

    [AttributeUsage(AttributeTargets.Method, Inherited = false)]
    public sealed class NCCommandAttribute : Attribute
    {
        public readonly string Id, Module, Title, Details;
        public readonly NCTab Tab;
        public readonly NCAction Action;
        public readonly int Order;
        public string Legacy { get; set; }
        public string State { get; set; }
        public NCMode Mode { get; set; } = NCMode.Edit;
        public bool CleanScenes { get; set; }

        public NCCommandAttribute(string id, string module, string title, NCTab tab,
            NCAction action, string details, int order = 100)
        {
            Id = id;
            Module = module;
            Title = title;
            Tab = tab;
            Action = action;
            Details = details;
            Order = order;
        }
    }

    internal sealed class NCEntry
    {
        internal NCCommandAttribute Info;
        internal MethodInfo Method;
        internal Func<bool> ReadState;
        internal string Source => Method.DeclaringType.FullName + "." + Method.Name;
        internal string SearchText => $"{Info.Title} {Info.Module} {Info.Legacy} {Info.Details} {Info.Id} {Source}";
        internal bool Confirm => Info.Tab == NCTab.Maintenance ||
            Info.Action == NCAction.Change || Info.Action == NCAction.Remove || Info.Action == NCAction.Play;
    }

    internal static class NCRegistry
    {
        internal const string MenuPath = "Tools/Night Castle/Tool Hub";
        internal static List<NCEntry> Collect(List<string> errors)
        {
            var list = new List<NCEntry>();
            foreach (var method in TypeCache.GetMethodsWithAttribute<NCCommandAttribute>())
            {
                try
                {
                    var a = method.GetCustomAttribute<NCCommandAttribute>(false);
                    if (!method.IsStatic || method.ContainsGenericParameters || method.ReturnType != typeof(void) ||
                        method.GetParameters().Length != 0 || method.IsDefined(typeof(System.Runtime.CompilerServices.AsyncStateMachineAttribute), false))
                        throw new ArgumentException("인자 없는 동기 static void 메서드만 등록할 수 있습니다.");
                    if (a == null || string.IsNullOrWhiteSpace(a.Id) || string.IsNullOrWhiteSpace(a.Module) ||
                        string.IsNullOrWhiteSpace(a.Title) || string.IsNullOrWhiteSpace(a.Details) ||
                        !Enum.IsDefined(typeof(NCTab), a.Tab) || !Enum.IsDefined(typeof(NCAction), a.Action) ||
                        !Enum.IsDefined(typeof(NCMode), a.Mode))
                        throw new ArgumentException("등록 정보가 올바르지 않습니다.");
                    var item = new NCEntry { Method = method, Info = a };
                    if (!string.IsNullOrEmpty(a.State))
                    {
                        var getter = method.DeclaringType.GetMethod(a.State,
                            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static, null, Type.EmptyTypes, null);
                        if (getter == null || getter.ReturnType != typeof(bool) || getter.ContainsGenericParameters)
                            throw new ArgumentException("상태 함수는 인자 없는 static bool 형식이어야 합니다.");
                        item.ReadState = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), getter);
                    }
                    list.Add(item);
                }
                catch (Exception ex)
                {
                    errors.Add($"{method.DeclaringType}.{method.Name} · {ex.Message}");
                }
            }
            foreach (var group in list.GroupBy(x => x.Info.Id, StringComparer.OrdinalIgnoreCase).Where(g => g.Count() > 1).ToArray())
            {
                errors.Add("중복 ID 차단 · " + group.Key + "\n" + string.Join("\n", group.Select(x => x.Source)));
                foreach (var item in group) list.Remove(item);
            }
            return list.OrderBy(x => x.Info.Module == "Localization" ? 0 : 1)
                .ThenBy(x => x.Info.Module, StringComparer.Ordinal)
                .ThenBy(x => x.Info.Order).ThenBy(x => x.Info.Id, StringComparer.Ordinal).ToList();
        }

        // Only inventory legacy registrations. Never execute or remove an unknown menu automatically.
        internal static List<string> LegacyMenus(List<string> errors)
        {
            var paths = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var method in TypeCache.GetMethodsWithAttribute<MenuItem>())
            {
                try
                {
                    foreach (var data in method.GetCustomAttributesData())
                    {
                        if (data.AttributeType != typeof(MenuItem) || data.ConstructorArguments.Count == 0) continue;
                        var path = data.ConstructorArguments[0].Value as string;
                        if (path == null || path == MenuPath || (data.ConstructorArguments.Count > 1 &&
                            data.ConstructorArguments[1].Value is bool validate && validate)) continue;
                        if (path.StartsWith("Tools/Night Castle/", StringComparison.Ordinal) ||
                            path.StartsWith("Tools/Bible/", StringComparison.Ordinal) ||
                            path.StartsWith("Tools/Localization/", StringComparison.Ordinal) ||
                            path.StartsWith("Tools/TMP/", StringComparison.Ordinal))
                            paths.Add(path + "\n" + method.DeclaringType.FullName + "." + method.Name);
                    }
                }
                catch (Exception ex) { errors.Add("기존 메뉴 확인 실패 · " + method.Name + " · " + ex.Message); }
            }
            return paths.ToList();
        }

        internal static bool Busy { get; private set; }
        internal static string Blocked(NCEntry item)
        {
            if (Busy || EditorApplication.isCompiling || EditorApplication.isUpdating) return "실행 또는 임포트 중";
            if (EditorApplication.isPlaying != EditorApplication.isPlayingOrWillChangePlaymode) return "모드 전환 중";
            var a = item.Info;
            if (a.Mode == NCMode.Play && !EditorApplication.isPlaying) return "Play 전용";
            if (a.Mode == NCMode.Edit && EditorApplication.isPlaying) return "Edit 전용";
            if (a.CleanScenes || a.Tab == NCTab.Maintenance)
            {
                if (PrefabStageUtility.GetCurrentPrefabStage() != null) return "프리팹 모드를 종료하세요.";
                for (int i = 0; i < SceneManager.sceneCount; i++)
                {
                    var scene = SceneManager.GetSceneAt(i);
                    if (scene.isLoaded && (scene.isDirty || string.IsNullOrEmpty(scene.path)))
                        return "열린 씬을 저장하거나 닫으세요.";
                }
            }
            return null;
        }

        internal static void Execute(NCEntry item)
        {
            string reason = Blocked(item);
            if (reason != null) { Debug.LogWarning("[NC Tools] " + reason); return; }
            var a = item.Info;
            if (item.Confirm && !EditorUtility.DisplayDialog(a.Module + "  /  " + a.Title,
                a.Details + (a.Mode == NCMode.Play ? "\n\n게임 상태가 변경됩니다." :
                "\n\n변경 사항이 자동으로 저장될 수 있습니다. 작업 전 백업을 확인하세요."),
                a.Action == NCAction.Remove ? "제거" : "실행", "취소")) return;
            if (Blocked(item) != null) return;

            Busy = true;
            try
            {
                Debug.Log("[NC Tools] 실행 · " + a.Id + "  /  " + item.Source);
                item.Method.Invoke(null, null);
            }
            catch (TargetInvocationException e) when (e.InnerException is ExitGUIException) { throw e.InnerException; }
            catch (Exception e) { Debug.LogException(e.InnerException ?? e); }
            finally { Busy = false; }
        }
    }
}
