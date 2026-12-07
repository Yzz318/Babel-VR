// WRITES generated TMP font assets under Assets/BabelBlockout/Fonts/. No scene changes.
// CLI: unity cmd script run --file AgentScripts/InstallScriptFonts.cs
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

public static class InstallScriptFonts
{
    const string Root="Assets/BabelBlockout/Fonts/";
    static TMP_FontAsset Build(string source,string name,string characters)
    {
        string path=Root+name+".asset";
        var font=AssetDatabase.LoadAssetAtPath<Font>(Root+source);
        if(font==null)throw new Exception("Font import missing: "+source);
        var asset=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
        if(asset==null){
            asset=TMP_FontAsset.CreateFontAsset(font,72,8,GlyphRenderMode.SDFAA,1024,1024,AtlasPopulationMode.Dynamic,true);
            asset.name=name;AssetDatabase.CreateAsset(asset,path);
            AssetDatabase.AddObjectToAsset(asset.material,asset);
            foreach(var texture in asset.atlasTextures)if(texture!=null&&!AssetDatabase.Contains(texture))AssetDatabase.AddObjectToAsset(texture,asset);
        }
        var serialized=new SerializedObject(asset);serialized.FindProperty("m_SourceFontFile").objectReferenceValue=font;serialized.ApplyModifiedPropertiesWithoutUndo();asset.ReadFontAssetDefinition();
        asset.atlasPopulationMode=AtlasPopulationMode.Dynamic;asset.getFontFeatures=true;
        string required=new string(characters.Where(c=>!asset.characterLookupTable.ContainsKey(c)).ToArray());
        string missing="";
        if(required.Length>0)asset.TryAddCharacters(required,out missing,true);
        // Unity 6 TMP exposes import internally. Import all GPOS records, including mark-to-base and mark-to-mark.
        typeof(TMP_FontAsset).GetMethod("ImportFontFeatures",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(asset,null);
        var glyphs=new System.Collections.Generic.HashSet<uint>(asset.glyphTable.Select(g=>g.index));
        asset.fontFeatureTable.MarkToBaseAdjustmentRecords=asset.fontFeatureTable.MarkToBaseAdjustmentRecords.Where(r=>glyphs.Contains(r.baseGlyphID)&&glyphs.Contains(r.markGlyphID)).ToList();
        asset.fontFeatureTable.MarkToMarkAdjustmentRecords=asset.fontFeatureTable.MarkToMarkAdjustmentRecords.Where(r=>glyphs.Contains(r.baseMarkGlyphID)&&glyphs.Contains(r.combiningMarkGlyphID)).ToList();
        foreach(var texture in asset.atlasTextures)if(texture!=null&&!AssetDatabase.Contains(texture))AssetDatabase.AddObjectToAsset(texture,asset);
        asset.atlasPopulationMode=AtlasPopulationMode.Static;asset.ReadFontAssetDefinition();
        EditorUtility.SetDirty(asset);EditorUtility.SetDirty(asset.material);
        foreach(var texture in asset.atlasTextures)EditorUtility.SetDirty(texture);
        if(name=="NotoScript"&&!string.IsNullOrEmpty(missing))throw new Exception("Noto missing characters: "+string.Join(",",missing.Select(c=>((int)c).ToString("X4"))));
        return asset;
    }
    public static object Main()
    {
        AssetDatabase.Refresh();
        string source=File.ReadAllText("Design/Babel_Blockout/NarrativeOnboarding/3036_script.txt");
        string characters=new string(Enumerable.Range(32,95).Select(i=>(char)i).Concat(source.Where(c=>c>=32)).Distinct().ToArray());
        var noto=Build("NotoSans-Regular.ttf","NotoScript",characters);
        var mushin=Build("Mushin.otf","MushinScript",characters);
        mushin.fallbackFontAssetTable=new System.Collections.Generic.List<TMP_FontAsset>{noto};EditorUtility.SetDirty(mushin);
        AssetDatabase.SaveAssets();
        return new{passed=true,glyphs=noto.glyphTable.Count,markToBase=noto.fontFeatureTable.MarkToBaseAdjustmentRecords.Count,markToMark=noto.fontFeatureTable.MarkToMarkAdjustmentRecords.Count,primary=mushin.name,fallback=noto.name,atlas="Static 1024 SDF; source font and baked feature tables referenced by build assets"};
    }
}
