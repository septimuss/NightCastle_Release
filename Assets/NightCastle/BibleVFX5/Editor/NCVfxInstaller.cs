using System;
using System.IO;
using System.Text;
using System.Linq;
using UnityEditor;
using NightCastle.Tooling;
using UnityEngine;

// Explicit commands only. Importing the folder never edits a controller.
internal static class NCVfxInstaller
{
    private const string Menu = "Tools/Night Castle/Bible VFX 5/";
    private const string Art = "Assets/NightCastle/BibleVFX5/Resources/NCBibleVFX5/";
    private const string Title = "Night Castle · Bible VFX 5";
    private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

    [NCCommand("vfx5.install", "FX · Bible", "Bible VFX 5 연결", NCTab.Maintenance, NCAction.Change,
        "기존 설치기의 일치 검사를 통과하면 컨트롤러 C# 소스 2개를 수정합니다. 재컴파일이 발생할 수 있습니다.", 10, Legacy = Menu + "1. Install")]
    private static void Install() => Run(1);

    [NCCommand("vfx5.verify", "FX · Bible", "Bible VFX 5 검증", NCTab.Routine, NCAction.Check,
        "두 컨트롤러의 연결 상태와 28개 시트, 정렬 레이어를 검사합니다.", 10, Legacy = Menu + "2. Validate")]
    private static void Verify() => Run(0);

    [NCCommand("vfx5.remove", "FX · Bible", "Bible VFX 5 연결 제거", NCTab.Maintenance, NCAction.Remove,
        "컨트롤러 C# 소스 2개의 연결 코드를 원래 상태로 되돌립니다. 리소스와 도구 파일은 유지합니다.", 20, Legacy = Menu + "3. Uninstall")]
    private static void Remove() => Run(-1);

    private static int Matches(string text, string part)
    {
        int i = text.IndexOf(part, StringComparison.Ordinal);
        if (i < 0) return 0;
        return text.IndexOf(part, i + 1, StringComparison.Ordinal) < 0 ? 1 : 2;
    }

    private sealed class Source
    {
        internal readonly string path;
        internal readonly byte[] original;
        internal string text;
        private readonly bool bom, crlf;
        internal Source(string path)
        {
            this.path = path;
            original = File.ReadAllBytes(path);
            string decoded = Utf8.GetString(original);
            bom = decoded.StartsWith("\uFEFF", StringComparison.Ordinal);
            if (bom) decoded = decoded.Substring(1);
            crlf = decoded.Contains("\r\n");
            text = decoded.Replace("\r\n", "\n");
            if (text.Contains("\r") || (crlf && decoded != text.Replace("\n", "\r\n")))
                throw new IOException("줄바꿈 형식이 섞여 있습니다. " + path);
        }

        internal byte[] Encode()
        {
            string s = crlf ? text.Replace("\n", "\r\n") : text;
            return Utf8.GetBytes((bom ? "\uFEFF" : "") + s);
        }
    }

    // Reject a partially installed or ambiguous state before the first write.
    private static bool Inspect(Source[] files)
    {
        int count = 0, index = 0;
        foreach (var rule in NCVfxBindings.Rules)
        {
            ++index;
            Source src = files[rule.Target];
            int after = Matches(src.text, rule.After);
            if (after == 1) { ++count; continue; }
            if (after > 1 || Matches(src.text, rule.Before) != 1)
                throw new InvalidOperationException("코드 일치 검사 실패 #" + index + "\n" + src.path +
                    "\n저장소 기준 99bcd5c와 해당 부분을 비교하세요.");
        }
        if (count != 0 && count != NCVfxBindings.Rules.Length)
            throw new InvalidOperationException("설치 코드 일부만 발견되었습니다. 두 컨트롤러의 변경 내용을 확인하세요.");
        return count > 0;
    }

    private static void ValidateArt()
    {
        foreach (var sheet in NCVfxArt.All)
        {
            string path = Art + sheet.Key + ".png";
            var settings = AssetImporter.GetAtPath(path) as TextureImporter;
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (!settings || !texture || texture.width != sheet.TextureWidth ||
                texture.height != sheet.TextureHeight || settings.mipmapEnabled ||
                settings.filterMode != FilterMode.Point || settings.npotScale != TextureImporterNPOTScale.None ||
                settings.textureCompression != TextureImporterCompression.Uncompressed)
                throw new InvalidOperationException("텍스처 또는 임포트 설정을 확인하세요. ZIP에 있는 .meta도 함께 복사해야 합니다.\n" + path);
        }
        if (!SortingLayer.layers.Any(x => x.name == "Player") || !SortingLayer.layers.Any(x => x.name == "FX"))
            throw new InvalidOperationException("정렬 레이어 Player와 FX를 확인하세요.");
    }

    private static void Run(int mode)
    {
        bool wrote = false;
        string backup = null;
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating)
                throw new InvalidOperationException("플레이를 종료하고 컴파일과 임포트가 끝난 후 다시 실행하세요.");
            Source[] files = Array.ConvertAll(NCVfxBindings.Paths, p => new Source(p));
            bool active = Inspect(files);
            if (mode >= 0) ValidateArt();
            if (mode == 0 || active == (mode > 0))
            {
                string status = active ? "INSTALLED · 두 컨트롤러 연결 확인" : "NOT INSTALLED · 원본 상태";
                Debug.Log("[Bible VFX 5] " + status);
                EditorUtility.DisplayDialog(Title, status +
                    (mode >= 0 ? "\n28개 시트와 정렬 레이어를 확인했습니다." : ""), "확인");
                return;
            }

            foreach (var rule in NCVfxBindings.Rules)
            {
                Source src = files[rule.Target];
                string from = active ? rule.After : rule.Before;
                string to = active ? rule.Before : rule.After;
                if (Matches(src.text, from) != 1) throw new IOException("중복된 코드가 있습니다. " + src.path);
                src.text = src.text.Replace(from, to);
            }
            if (Inspect(files) == active) throw new IOException("변환 결과가 올바르지 않습니다.");
            foreach (Source file in files)
            {
                if (!File.ReadAllBytes(file.path).SequenceEqual(file.original) ||
                    (File.GetAttributes(file.path) & FileAttributes.ReadOnly) != 0)
                    throw new IOException("원본이 변경되었거나 읽기 전용입니다. " + file.path);
            }
            backup = "Library/NightCastleBibleVFX5/" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fffffff");
            Directory.CreateDirectory(backup);
            foreach (Source file in files)
                File.WriteAllBytes(Path.Combine(backup, Path.GetFileName(file.path)), file.original);

            int changed = 0;
            try
            {
                foreach (Source file in files)
                {
                    if (!File.ReadAllBytes(file.path).SequenceEqual(file.original)) throw new IOException("파일이 변경됐습니다. " + file.path);
                    byte[] bytes = file.Encode();
                    changed++;
                    File.WriteAllBytes(file.path, bytes);
                    if (!File.ReadAllBytes(file.path).SequenceEqual(bytes)) throw new IOException("저장 검증 실패 " + file.path);
                }
                wrote = true;
            }
            catch
            {
                for (int i = 0; i < changed; ++i)
                {
                    try { File.WriteAllBytes(files[i].path, files[i].original); }
                    catch (Exception ex) { Debug.LogError("복원 필요 " + files[i].path + " / " + backup + "\n" + ex); }
                }
                throw;
            }

            string msg = (mode > 0 ? "설치 코드 연결 완료. 컴파일 후 2. Validate를 실행하세요." :
                "연결 해제 완료. 컴파일 후 BibleVFX5 폴더를 제거할 수 있습니다.") + "\n백업 경로\n" + backup;
            Debug.Log("[Bible VFX 5] " + msg);
            EditorUtility.DisplayDialog(Title, msg, "확인");
        }
        catch (Exception ex)
        {
            string reason = ex.Message + (backup == null ? "" : "\n백업 경로\n" + backup);
            Debug.LogError("[Bible VFX 5] " + reason);
            EditorUtility.DisplayDialog(Title, reason, "확인");
        }
        finally { if (wrote) AssetDatabase.Refresh(); }
    }
}
