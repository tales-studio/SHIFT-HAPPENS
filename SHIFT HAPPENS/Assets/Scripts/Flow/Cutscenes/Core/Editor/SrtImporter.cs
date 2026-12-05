using System.IO;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace ShiftHappens.Cutscenes.Editor
{
    [ScriptedImporter(1, "srt")]
    public class SrtImporter : ScriptedImporter
    {
        public override void OnImportAsset(AssetImportContext ctx)
        {
            TextAsset subtitles = new TextAsset(File.ReadAllText(ctx.assetPath));
            ctx.AddObjectToAsset("subtitles", subtitles);
            ctx.SetMainObject(subtitles);
        }
    }
}
