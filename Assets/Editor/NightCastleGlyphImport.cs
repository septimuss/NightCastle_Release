#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using NightCastle.Tooling;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.TextCore;

namespace NightCastle.EditorTools
{
    // Editor only. Coordinates are absolute, in Unity's bottom-left convention.
    internal static class NightCastleGlyphImport
    {
        const string AssetPath = "Assets/TextMesh Pro/Resources/Sprite Assets/font_image.asset";
        const string Menu = "Tools/Night Castle/Input Glyphs/";
        const string Prefix = "[NC Glyphs] ";
        const int LegacyCount = 29;

        sealed class Entry
        {
            public readonly string Name;
            public readonly int X,Y,W,H;
            public readonly GlyphMetrics Metrics;
            public readonly float Scale;
            public readonly uint Mask;
            public Rect Rect => new Rect(X,Y,W,H);
            public Entry(string name,int x,int y,int w,int h,float mw,float mh,float bx,float by,float advance,float scale,uint mask)
            {
                Name=name; X=x; Y=y; W=w; H=h;
                Metrics=new GlyphMetrics(mw,mh,bx,by,advance);
                Scale=scale; Mask=mask;
            }
        }

        [NCCommand("input.sheet", "Input", "256 시트 사전 검사", NCTab.Routine, NCAction.Check,
            "선택한 256×256 PNG 또는 현재 시트에서 135개 글리프 영역을 검사합니다.", 10, Legacy = Menu+"1. Check 256 Sheet")]
        static void Check() => Run(false);

        [NCCommand("input.apply", "Input", "글리프 135개 적용", NCTab.Routine, NCAction.Change,
            "PNG 임포트 설정과 font_image를 백업 후 갱신하고 입력 글리프 감사를 실행합니다.", 20, Legacy = Menu+"2. Apply 135 Glyphs")]
        static void ApplySheet() => Run(true);

        static void Require(bool ok,string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }

        static TMP_SpriteAsset Target()
        {
            var a=AssetDatabase.LoadAssetAtPath<TMP_SpriteAsset>(AssetPath);
            Require(a!=null && a.material!=null,"TMP Sprite Asset 또는 머티리얼을 찾을 수 없습니다. "+AssetPath);
            Require(AssetDatabase.GetAssetPath(a.material)==AssetPath,
                "머티리얼이 외부 에셋입니다. 공유 머티리얼 변경을 막기 위해 중단합니다.");
            return a;
        }

        static void Run(bool write)
        {
            string backup=null;
            string path=null;
            bool changing=false;
            try
            {
                Require(!EditorApplication.isPlayingOrWillChangePlaymode,"Play Mode를 종료하고 실행하세요.");
                var a=Target();
                var sheet=Selection.activeObject as Texture2D;
                if (Selection.activeObject is Sprite selectedSprite) sheet=selectedSprite.texture;
                if (sheet==null) sheet=a.spriteSheet as Texture2D;
                path=AssetDatabase.GetAssetPath(sheet);
                Require(sheet!=null && !string.IsNullOrEmpty(path) && path.StartsWith("Assets/",StringComparison.Ordinal)
                    && path.EndsWith(".png",StringComparison.OrdinalIgnoreCase) && AssetImporter.GetAtPath(path) is TextureImporter,
                    "Project에서 확장한 원본 256×256 PNG 텍스처를 선택하세요.");
                Require(!EditorUtility.IsDirty(a) && !EditorUtility.IsDirty(a.material),
                    "먼저 기존 TMP 에셋과 머티리얼 변경을 저장한 다음 다시 실행하세요.");
                CheckPixels(path);
                var aliases=Inspect(a,path);
                int before=a.spriteCharacterTable.Count;
                var oldIndices=a.spriteCharacterTable.Select(c=>(c.name,c.glyphIndex)).ToArray();
                int add=Entries.Count(e=>!a.spriteCharacterTable.Any(c=>c.name==e.Name));
                string summary=$"PNG   {path}\nTMP   {AssetPath}\n\n알파 영역 검사 135/135 통과\n기존 캐릭터 {before}개 / 추가 {add}개 / 예상 합계 {before+add}개\n기존 인덱스와 메트릭 유지, 좌표 및 스프라이트 참조 갱신\n맨 위 추가 버튼 4개는 등록 대상에서 제외";
                Debug.Log(Prefix+summary,a);
                if (!write) { EditorUtility.DisplayDialog("Night Castle • 사전 검사",summary,"닫기"); return; }
                if (!EditorUtility.DisplayDialog("Night Castle • 적용",summary+
                    "\n\nPNG의 임포트 설정과 기존 TMP 에셋을 백업 후 수정합니다. PNG 픽셀은 변경하지 않습니다.","적용","취소")) return;

                backup=Backup(path);
                changing=true;
                Slice(path,aliases);
                a=Target();
                var sprites=AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToDictionary(s=>s.name,StringComparer.Ordinal);
                var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                Require(tex!=null && tex.width==256 && tex.height==256,
                    "임포트 해상도가 256×256이 아닙니다. 플랫폼별 Max Size를 확인하세요.");
                foreach (var e in Entries)
                {
                    Require(sprites.TryGetValue(aliases[e.Name],out var sprite) && sprite.rect==e.Rect,
                        "슬라이스 위치 또는 참조 불일치 "+e.Name);
                }
                a.spriteSheet=tex;
                a.material.mainTexture=tex;
                var chars=a.spriteCharacterTable.ToDictionary(c=>c.name,StringComparer.Ordinal);
                var glyphs=a.spriteGlyphTable.ToDictionary(g=>g.index);
                uint next=glyphs.Keys.Max()+1u;
                foreach (var e in Entries)
                {
                    var rect=new GlyphRect(e.X,e.Y,e.W,e.H);
                    Sprite sprite=sprites[aliases[e.Name]];
                    if (chars.TryGetValue(e.Name,out var c))
                    {
                        var existing=glyphs[c.glyphIndex];
                        existing.glyphRect=rect;
                        existing.sprite=sprite;
                    }
                    else
                    {
                        var g=new TMP_SpriteGlyph(next++,e.Metrics,rect,1f,0,sprite);
                        a.spriteGlyphTable.Add(g);
                        a.spriteCharacterTable.Add(new TMP_SpriteCharacter(0xFFFEu,a,g){name=e.Name,scale=e.Scale});
                    }
                }
                a.UpdateLookupTables();
                EditorUtility.SetDirty(a.material);
                EditorUtility.SetDirty(a);
                AssetDatabase.SaveAssetIfDirty(a);
                AssetDatabase.ImportAsset(AssetPath,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
                a=Target();
                a.UpdateLookupTables();
                Require(a.spriteCharacterTable.Count==before+add && a.spriteSheet==tex && a.material.mainTexture==tex,
                    "저장된 TMP 테이블 또는 텍스처 연결에 문제가 있습니다.");
                for(int i=0;i<oldIndices.Length;i++)
                {
                    var c=a.spriteCharacterTable[i];
                    Require(c.name==oldIndices[i].Item1 && c.glyphIndex==oldIndices[i].Item2,"기존 인덱스 변경 "+i);
                }
                var saved=a.spriteGlyphTable.ToDictionary(g=>g.index);
                foreach (var e in Entries)
                {
                    int i=a.GetSpriteIndexFromName(e.Name);
                    Require(i>=0 && i<a.spriteCharacterTable.Count && a.spriteCharacterTable[i].name==e.Name,
                        "TMP 이름 조회 실패 "+e.Name);
                    var g=saved[a.spriteCharacterTable[i].glyphIndex];
                    var r=g.glyphRect;
                    Require(g.sprite!=null && g.sprite==sprites[aliases[e.Name]] &&
                        r.x==e.X && r.y==e.Y && r.width==e.W && r.height==e.H,"저장 후 좌표 불일치 "+e.Name);
                }
                changing=false;
                Debug.Log(Prefix+$"135/135 검증 완료. 추가 {add}, 전체 {a.spriteCharacterTable.Count}. 백업 {backup}",a);
            }
            catch(Exception ex)
            {
                Debug.LogException(ex);
                string status="변경 전 중단";
                if(changing)
                {
                    try
                    {
                        File.Copy(Path.Combine(backup,"texture.meta"),path+".meta",true);
                        File.Copy(Path.Combine(backup,"font_image.asset"),AssetPath,true);
                        var flags=ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport;
                        AssetDatabase.ImportAsset(path,flags);
                        AssetDatabase.ImportAsset(AssetPath,flags);
                        status="백업 파일을 복원했습니다. 인스펙터를 확인하세요.";
                    }
                    catch(Exception restore)
                    {
                        Debug.LogException(restore);
                        status="자동 복원 실패. Unity를 닫고 백업을 수동 복원하세요.";
                    }
                }
                EditorUtility.DisplayDialog("Night Castle • 중단",ex.Message+"\n"+status+"\n"+backup,"닫기");
                return;
            }
            // Run after commit. A failed audit must not roll back a valid import.
            try { global::InputGlyphAuditTool.RunAudit(); }
            catch (Exception auditError) { Debug.LogException(auditError); }
        }

        static string Backup(string path)
        {
            string dir=Path.GetFullPath(Path.Combine("Library","NightCastleGlyphBackups",DateTime.Now.ToString("yyyyMMdd_HHmmss_fffffff")));
            Directory.CreateDirectory(dir);
            File.Copy(AssetPath,Path.Combine(dir,"font_image.asset"));
            File.Copy(path+".meta",Path.Combine(dir,"texture.meta"));
            File.WriteAllText(Path.Combine(dir,"paths.txt"),"font_image.asset -> "+AssetPath+"\ntexture.meta -> "+path+".meta\n");
            Debug.Log(Prefix+"백업 "+dir);
            return dir;
        }

        static void CheckPixels(string path)
        {
            // Decode the source PNG without toggling the texture's Read/Write flag.
            var t=new Texture2D(2,2,TextureFormat.RGBA32,false);
            try
            {
                Require(t.LoadImage(File.ReadAllBytes(path),false) && t.width==256 && t.height==256,
                    "256×256 원본 PNG를 선택하세요. 기존 128×128 또는 추가 시트 단독으로는 실행할 수 없습니다.");
                var pixels=t.GetPixels32();
                var bad=new List<string>();
                foreach (var e in Entries)
                {
                    uint hash=2166136261u;
                    for(int y=e.Y;y<e.Y+e.H;y++)
                        for(int x=e.X;x<e.X+e.W;x++)
                            hash=unchecked((hash^(pixels[256*y+x].a>=128 ? 1u:0u))*16777619u);
                    if(hash!=e.Mask) bad.Add(e.Name);
                }
                Require(bad.Count==0,$"첨부 시트와 알파 배치가 다른 영역 {bad.Count}개. 이동, 크기, 투명도 확인\n"+
                    string.Join(", ",bad.Take(12)));
            }
            finally { UnityEngine.Object.DestroyImmediate(t); }
        }

        static Dictionary<string,string> Inspect(TMP_SpriteAsset a,string path)
        {
            var chars=a.spriteCharacterTable.ToDictionary(c=>c.name,StringComparer.Ordinal);
            var glyphs=a.spriteGlyphTable.ToDictionary(g=>g.index);
            var result=new Dictionary<string,string>(StringComparer.Ordinal);
            foreach (var e in Entries.Take(LegacyCount))
                Require(chars.ContainsKey(e.Name),"기존 캐릭터가 없습니다. 변경 전 font_image.asset을 확인하세요. "+e.Name);
            foreach (var e in Entries)
            {
                string alias=e.Name;
                if(chars.TryGetValue(e.Name,out var c))
                {
                    Require(glyphs.TryGetValue(c.glyphIndex,out var g) && g.atlasIndex==0,
                        "기존 글리프 참조 오류 "+e.Name);
                    Require(a.spriteCharacterTable.Count(k=>k.glyphIndex==c.glyphIndex)==1,
                        "두 이름이 같은 글리프를 공유합니다. "+e.Name);
                    if(g.sprite!=null && AssetDatabase.GetAssetPath(g.sprite)==path) alias=g.sprite.name;
                }
                Require(!result.ContainsValue(alias),"중복 스프라이트 이름 "+alias);
                result.Add(e.Name,alias);
            }
            if (AssetDatabase.GetAssetPath(a.spriteSheet)!=path)
                Require(chars.Keys.All(result.ContainsKey),"추가 캐릭터가 있는 에셋입니다. 기존 시트와 동일한 경로의 PNG를 선택하세요.");
            return result;
        }

        static void Slice(string path,Dictionary<string,string> aliases)
        {
            var importer=(TextureImporter)AssetImporter.GetAtPath(path);
            bool setup=importer.textureType!=TextureImporterType.Sprite || importer.spriteImportMode!=SpriteImportMode.Multiple;
            importer.textureType=TextureImporterType.Sprite;
            importer.spriteImportMode=SpriteImportMode.Multiple;
            importer.mipmapEnabled=false;
            importer.filterMode=FilterMode.Point;
            importer.textureCompression=TextureImporterCompression.Uncompressed;
            importer.alphaSource=TextureImporterAlphaSource.FromInput;
            importer.maxTextureSize=Math.Max(256,importer.maxTextureSize);
            if(setup)
            {
                importer.SaveAndReimport();
                importer=(TextureImporter)AssetImporter.GetAtPath(path);
            }
            var factories=new SpriteDataProviderFactories();
            factories.Init();
            var provider=factories.GetSpriteEditorDataProviderFromObject(importer);
            Require(provider!=null,"2D Sprite 패키지의 Sprite Editor Data Provider를 확인하세요.");
            provider.InitSpriteEditorDataProvider();
            var ids=provider.GetDataProvider<ISpriteNameFileIdDataProvider>();
            Require(ids!=null,"Sprite 이름과 ID 공급자가 없습니다.");
            var pairs=ids.GetNameFileIdPairs().ToList();
            var rects=provider.GetSpriteRects().ToList();
            var byName=rects.ToDictionary(r=>r.name,StringComparer.Ordinal);
            foreach (var e in Entries)
            {
                string name=aliases[e.Name];
                if(!byName.TryGetValue(name,out var r))
                {
                    r=new SpriteRect { name=name, spriteID=GUID.Generate(),
                        alignment=SpriteAlignment.Center, pivot=new Vector2(0.5f,0.5f) };
                    rects.Add(r);
                }
                r.rect=e.Rect;
                pairs.RemoveAll(p=>p.name==name);
                pairs.Add(new SpriteNameFileIdPair(name,r.spriteID));
            }
            provider.SetSpriteRects(rects.ToArray());
            ids.SetNameFileIdPairs(pairs);
            provider.Apply();
            importer.SaveAndReimport();
        }

        // Original 29 in their original order, followed by 106 additions.
        static readonly Entry[] Entries =
        {
            new Entry("pad_a", 85, 178, 11, 12, 11, 12, -1, 10, 10, 2, 0x024E7FA7u),
            new Entry("pad_b", 98, 178, 11, 12, 11, 12, -1, 10, 10, 2, 0x024E7FA7u),
            new Entry("pad_x", 111, 178, 11, 12, 11, 12, -1, 10, 10, 2, 0x024E7FA7u),
            new Entry("pad_y", 124, 178, 11, 12, 11, 12, -1, 10, 10, 2, 0x024E7FA7u),
            new Entry("pad_lb", 136, 178, 16, 11, 16, 11, -2, 9, 14, 2, 0x023BB9DFu),
            new Entry("pad_rb", 152, 178, 16, 11, 16, 11, -2, 9, 14, 2, 0xCF6087CFu),
            new Entry("pad_l3", 169, 178, 11, 12, 11, 12, -1, 10, 10, 2, 0x65ADBCCFu),
            new Entry("pad_r3", 180, 178, 11, 12, 11, 12, -1, 10, 10, 2, 0x65ADBCCFu),
            new Entry("pad_dir", 67, 176, 16, 15, 16, 15, -2, 12, 16, 2, 0xD611CDEFu),
            new Entry("key_z", 67, 163, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_x", 80, 163, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_c", 93, 163, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_-", 106, 163, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_+", 119, 163, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_m", 132, 163, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_i", 145, 163, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_spc", 158, 163, 27, 12, 27, 12, 0, 10, 27, 2, 0xA6950D8Fu),
            new Entry("key_dir", 67, 150, 33, 12, 33, 12, 1, 10, 36, 2, 0x9434FFB5u),
            new Entry("num_0", 67, 136, 9, 11, 9, 11, -4.5f, 5.5f, 9, 1, 0xD9A1CACFu),
            new Entry("num_1", 76, 136, 9, 11, 9, 11, -4.5f, 5.5f, 9, 1, 0x14DE34F3u),
            new Entry("num_2", 85, 136, 9, 11, 9, 11, -4.5f, 5.5f, 9, 1, 0xD68E429Du),
            new Entry("num_3", 94, 136, 9, 11, 9, 11, -4.5f, 5.5f, 9, 1, 0xF5327D9Eu),
            new Entry("num_4", 103, 136, 9, 11, 9, 11, -4.5f, 5.5f, 9, 1, 0xB29C7B09u),
            new Entry("num_5", 112, 136, 9, 11, 9, 11, -4.5f, 5.5f, 9, 1, 0x7BAFCF83u),
            new Entry("num_6", 121, 136, 9, 11, 9, 11, -4.5f, 5.5f, 9, 1, 0x9EA749BEu),
            new Entry("num_7", 130, 136, 9, 11, 9, 11, -4.5f, 5.5f, 9, 1, 0xCB2F1B0Eu),
            new Entry("num_8", 139, 136, 9, 11, 9, 11, -4.5f, 5.5f, 9, 1, 0x8AB89F83u),
            new Entry("num_9", 148, 136, 9, 11, 9, 11, -4.5f, 5.5f, 9, 1, 0xAE7CCC8Eu),
            new Entry("key_down", 75, 150, 9, 12, 11, 12, -1, 10, 10, 2, 0x0259D9FBu),
            new Entry("pad_up", 6, 111, 16, 15, 16, 15, -2, 12, 16, 2, 0xD611CDEFu),
            new Entry("pad_down", 22, 111, 16, 15, 16, 15, -2, 12, 16, 2, 0xD611CDEFu),
            new Entry("pad_left", 38, 111, 16, 15, 16, 15, -2, 12, 16, 2, 0xD611CDEFu),
            new Entry("pad_right", 54, 111, 16, 15, 16, 15, -2, 12, 16, 2, 0xD611CDEFu),
            new Entry("pad_lstick", 70, 113, 13, 13, 13, 13, -1, 11, 12, 2, 0xB91B1340u),
            new Entry("pad_lstick_up", 83, 113, 19, 13, 19, 13, -1, 11, 18, 2, 0x93BD5E1Du),
            new Entry("pad_lstick_down", 102, 113, 19, 13, 19, 13, -1, 11, 18, 2, 0xE31172BDu),
            new Entry("pad_lstick_left", 121, 113, 19, 13, 19, 13, -1, 11, 18, 2, 0xCAD82A3Du),
            new Entry("pad_lstick_right", 140, 113, 19, 13, 19, 13, -1, 11, 18, 2, 0xD10EA23Du),
            new Entry("key_up", 67, 150, 9, 12, 11, 12, -1, 10, 10, 2, 0x0259D9FBu),
            new Entry("key_left", 83, 150, 9, 12, 11, 12, -1, 10, 10, 2, 0x0259D9FBu),
            new Entry("key_right", 91, 150, 9, 12, 11, 12, -1, 10, 10, 2, 0x0259D9FBu),
            new Entry("pad_rstick", 6, 97, 13, 13, 13, 13, -1, 11, 12, 2, 0xB91B1340u),
            new Entry("pad_rstick_up", 19, 97, 19, 13, 19, 13, -1, 11, 18, 2, 0x93BD5E1Du),
            new Entry("pad_rstick_down", 38, 97, 19, 13, 19, 13, -1, 11, 18, 2, 0xE31172BDu),
            new Entry("pad_rstick_left", 57, 97, 19, 13, 19, 13, -1, 11, 18, 2, 0xCAD82A3Du),
            new Entry("pad_rstick_right", 76, 97, 19, 13, 19, 13, -1, 11, 18, 2, 0xD10EA23Du),
            new Entry("pad_lt", 95, 99, 16, 11, 16, 11, -2, 9, 14, 2, 0x023BB9DFu),
            new Entry("pad_rt", 111, 99, 16, 11, 16, 11, -2, 9, 14, 2, 0xCF6087CFu),
            new Entry("pad_select", 127, 99, 31, 11, 31, 11, -1, 9, 30, 2, 0xDE024C10u),
            new Entry("pad_start", 158, 99, 27, 11, 27, 11, -1, 9, 26, 2, 0x3733EF74u),
            new Entry("mouse_left", 6, 83, 11, 13, 11, 13, -1, 11, 10, 2, 0xB3EC9B12u),
            new Entry("mouse_middle", 17, 83, 11, 13, 11, 13, -1, 11, 10, 2, 0xB3EC9B12u),
            new Entry("mouse_right", 28, 83, 11, 13, 11, 13, -1, 11, 10, 2, 0xB3EC9B12u),
            new Entry("mouse_back", 39, 83, 17, 13, 17, 13, -1, 11, 16, 2, 0xF295C5B7u),
            new Entry("mouse_forward", 56, 83, 17, 13, 17, 13, -1, 11, 16, 2, 0x304C6747u),
            new Entry("key_esc", 73, 84, 19, 12, 19, 12, 0, 10, 19, 2, 0xD7454ABFu),
            new Entry("key_tab", 92, 84, 19, 12, 19, 12, 0, 10, 19, 2, 0xD7454ABFu),
            new Entry("key_enter", 111, 84, 29, 12, 29, 12, 0, 10, 29, 2, 0x43298E03u),
            new Entry("key_backspace", 140, 84, 23, 12, 23, 12, 0, 10, 23, 2, 0x6A4FFB27u),
            new Entry("key_a", 6, 70, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_b", 17, 70, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_d", 28, 70, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_e", 39, 70, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_f", 50, 70, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_g", 61, 70, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_h", 72, 70, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_j", 83, 70, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_k", 94, 70, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_l", 105, 70, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_n", 116, 70, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_o", 127, 70, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_p", 138, 70, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_q", 149, 70, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_r", 160, 70, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_s", 171, 70, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_t", 182, 70, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_u", 193, 70, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_v", 204, 70, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_w", 215, 70, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_y", 226, 70, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_0", 6, 57, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_1", 17, 57, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_2", 28, 57, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_3", 39, 57, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_4", 50, 57, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_5", 61, 57, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_6", 72, 57, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_7", 83, 57, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_8", 94, 57, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_9", 105, 57, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_num0", 116, 57, 19, 12, 19, 12, 0, 10, 19, 2, 0xD7454ABFu),
            new Entry("key_num1", 135, 57, 17, 12, 17, 12, 0, 10, 17, 2, 0x8748A4CBu),
            new Entry("key_num2", 152, 57, 17, 12, 17, 12, 0, 10, 17, 2, 0x8748A4CBu),
            new Entry("key_num3", 169, 57, 17, 12, 17, 12, 0, 10, 17, 2, 0x8748A4CBu),
            new Entry("key_num4", 186, 57, 17, 12, 17, 12, 0, 10, 17, 2, 0x8748A4CBu),
            new Entry("key_num5", 6, 44, 17, 12, 17, 12, 0, 10, 17, 2, 0x8748A4CBu),
            new Entry("key_num6", 23, 44, 17, 12, 17, 12, 0, 10, 17, 2, 0x8748A4CBu),
            new Entry("key_num7", 40, 44, 17, 12, 17, 12, 0, 10, 17, 2, 0x8748A4CBu),
            new Entry("key_num8", 57, 44, 17, 12, 17, 12, 0, 10, 17, 2, 0x8748A4CBu),
            new Entry("key_num9", 74, 44, 17, 12, 17, 12, 0, 10, 17, 2, 0x8748A4CBu),
            new Entry("key_numplus", 91, 44, 17, 12, 17, 12, 0, 10, 17, 2, 0x8748A4CBu),
            new Entry("key_numminus", 108, 44, 17, 12, 17, 12, 0, 10, 17, 2, 0x8748A4CBu),
            new Entry("key_ins", 125, 44, 21, 12, 21, 12, 0, 10, 21, 2, 0x7D55A733u),
            new Entry("key_del", 146, 44, 19, 12, 19, 12, 0, 10, 19, 2, 0xD7454ABFu),
            new Entry("key_home", 165, 44, 25, 12, 25, 12, 0, 10, 25, 2, 0xBE9DC79Bu),
            new Entry("key_end", 190, 44, 21, 12, 21, 12, 0, 10, 21, 2, 0x7D55A733u),
            new Entry("key_f1", 6, 31, 15, 12, 15, 12, -1, 10, 14, 2, 0xE38B7457u),
            new Entry("key_f2", 21, 31, 15, 12, 15, 12, -1, 10, 14, 2, 0xE38B7457u),
            new Entry("key_f3", 36, 31, 15, 12, 15, 12, -1, 10, 14, 2, 0xE38B7457u),
            new Entry("key_f4", 51, 31, 15, 12, 15, 12, -1, 10, 14, 2, 0xE38B7457u),
            new Entry("key_f5", 66, 31, 15, 12, 15, 12, -1, 10, 14, 2, 0xE38B7457u),
            new Entry("key_f6", 81, 31, 15, 12, 15, 12, -1, 10, 14, 2, 0xE38B7457u),
            new Entry("key_f7", 96, 31, 15, 12, 15, 12, -1, 10, 14, 2, 0xE38B7457u),
            new Entry("key_f8", 111, 31, 15, 12, 15, 12, -1, 10, 14, 2, 0xE38B7457u),
            new Entry("key_f9", 126, 31, 15, 12, 15, 12, -1, 10, 14, 2, 0xE38B7457u),
            new Entry("key_f10", 141, 31, 21, 12, 21, 12, 0, 10, 21, 2, 0x7D55A733u),
            new Entry("key_f11", 162, 31, 19, 12, 19, 12, 0, 10, 19, 2, 0xD7454ABFu),
            new Entry("key_f12", 181, 31, 19, 12, 19, 12, 0, 10, 19, 2, 0xD7454ABFu),
            new Entry("key_lctrl", 6, 18, 27, 12, 27, 12, 0, 10, 27, 2, 0xA6950D8Fu),
            new Entry("key_rctrl", 33, 18, 27, 12, 27, 12, 0, 10, 27, 2, 0xA6950D8Fu),
            new Entry("key_lalt", 60, 18, 23, 12, 23, 12, 0, 10, 23, 2, 0x6A4FFB27u),
            new Entry("key_ralt", 83, 18, 23, 12, 23, 12, 0, 10, 23, 2, 0x6A4FFB27u),
            new Entry("key_lshift", 106, 18, 31, 12, 31, 12, 0, 10, 31, 2, 0x4B8609F7u),
            new Entry("key_rshift", 137, 18, 31, 12, 31, 12, 0, 10, 31, 2, 0x4B8609F7u),
            new Entry("key_pgup", 168, 18, 25, 12, 25, 12, 0, 10, 25, 2, 0xBE9DC79Bu),
            new Entry("key_pgdn", 193, 18, 27, 12, 27, 12, 0, 10, 27, 2, 0xA6950D8Fu),
            new Entry("key_backquote", 6, 5, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_backslash", 17, 5, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_comma", 28, 5, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_lbracket", 39, 5, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_rbracket", 50, 5, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_period", 61, 5, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_quote", 72, 5, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_semicolon", 83, 5, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
            new Entry("key_slash", 94, 5, 11, 12, 11, 12, -1, 10, 10, 2, 0x7B18EFEFu),
        };
    }
}
#endif
