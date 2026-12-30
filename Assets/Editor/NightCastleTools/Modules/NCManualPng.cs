// Editor only. Installed artwork may change. Package identity, metadata and initial originals stay pinned.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;

namespace NightCastle.EditorTools
{
    internal static class NCManualPng
    {
        const string Root = "Tools/NCManualArt/";
        const string Tag = "[NC Tools / PNG] ";
        static readonly byte[] Header = {137,80,78,71,13,10,26,10};
        static readonly byte[] End = {0,0,0,0,73,69,78,68,174,66,96,130};

        static void Need(bool valid, string path)
        {
            if (!valid) throw new InvalidOperationException(Tag + "PNG 규격 또는 백업을 확인하세요 · " + path);
        }

        internal static void Validate(string path, byte[] data, byte[] shipped)
        {
            Need(path.EndsWith(".png", StringComparison.Ordinal) && data != null && data.Length >= 45 &&
                data.Length < 2097152 && shipped != null && shipped.Length >= 45 &&
                data.Take(8).SequenceEqual(Header) && data.Skip(data.Length - End.Length).SequenceEqual(End) &&
                data.Skip(8).Take(16).SequenceEqual(shipped.Skip(8).Take(16)), path);
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try
            {
                Need(t.LoadImage(data, true) && t.width == (shipped[18] << 8 | shipped[19]) &&
                    t.height == (shipped[22] << 8 | shipped[23]), path);
            }
            finally { UnityEngine.Object.DestroyImmediate(t); }
        }

        static string Sum(byte[] bytes)
        {
            using var h = SHA256.Create();
            return BitConverter.ToString(h.ComputeHash(bytes)).Replace("-", "");
        }

        static void SaveNew(string path, byte[] bytes)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            using (var s = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                s.Write(bytes, 0, bytes.Length);
            Need(File.ReadAllBytes(path).SequenceEqual(bytes), path);
        }

        // Keys are supplied only by fixed code or the authenticated package manifest.
        static IEnumerable<string> Pngs(Dictionary<string, byte[]> refs) =>
            refs.Keys.Where(k => k.StartsWith("Assets/", StringComparison.Ordinal) &&
                k.EndsWith(".png", StringComparison.Ordinal) && !k.Contains("..")).OrderBy(k => k, StringComparer.Ordinal);

        internal static void Archive(string module, Dictionary<string, byte[]> before, Dictionary<string, byte[]> refs)
        {
            var changed = Pngs(refs).Where(k => !before[k].SequenceEqual(refs[k])).ToArray();
            if (changed.Length == 0) return;
            string dir = Root + module + "/" + DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fffffff") +
                "_" + Guid.NewGuid().ToString("N") + "/";
            var manifest = new List<string>();
            foreach (string k in changed)
            {
                Validate(k, before[k], refs[k]);
                SaveNew(dir + k, before[k]);
                manifest.Add(Sum(refs[k]) + " " + Sum(before[k]) + " " + k);
            }
            SaveNew(dir + "verified.txt", System.Text.Encoding.UTF8.GetBytes(string.Join("\n", manifest)));
            Debug.Log(Tag + "해제 전 편집본 보관 " + changed.Length + "개 · " + dir);
        }

        // Only a fresh install can opt into a saved set. Never copy arbitrary archive paths.
        internal static void Offer(string module, Dictionary<string, byte[]> writes, Dictionary<string, byte[]> refs)
        {
            string parent = Root + module;
            if (Application.isBatchMode || !Directory.Exists(parent)) return;
            string dir = Directory.GetDirectories(parent).Where(d => File.Exists(Path.Combine(d,"verified.txt")))
                .OrderByDescending(d => d, StringComparer.Ordinal).FirstOrDefault();
            if (dir == null) return;
            string[] lines = File.ReadAllLines(Path.Combine(dir,"verified.txt"));
            int choice = EditorUtility.DisplayDialogComplex("NC Tools · " + module,
                "이전에 보관한 PNG " + lines.Length + "개가 있습니다. 사용할 이미지를 선택하세요.\n" + dir,
                "편집본 사용", "설치 취소", "배포본 사용");
            if (choice == 1) throw new OperationCanceledException("설치를 취소했습니다. 프로젝트 변경 없음");
            if (choice != 0) return;
            int matched = 0;
            foreach (string k in Pngs(refs))
            {
                string path = Path.Combine(dir,k);
                if (!File.Exists(path)) continue;
                Need(new FileInfo(path).Length < 2097152, path);
                var data = File.ReadAllBytes(path);
                Need(lines.Contains(Sum(refs[k]) + " " + Sum(data) + " " + k), path);
                Validate(k, data, refs[k]);
                Need(writes.ContainsKey(k) && (writes[k].SequenceEqual(refs[k]) || writes[k].SequenceEqual(data)), k);
                writes[k] = data;
                matched++;
            }
            Need(matched > 0 && matched == lines.Length, dir);
        }
    }
}
