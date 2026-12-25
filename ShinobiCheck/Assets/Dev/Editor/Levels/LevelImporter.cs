using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Copies a level from its Google Sheet into its LevelSO. Runs only in the editor, when asked:
/// the game itself reads the LevelSO and never contacts Google. It needs no key, only a sheet
/// shared as "Anyone with the link can view".
/// </summary>
public static class LevelImporter
{
    [MenuItem("Tools/Shinobi/Import Level From Sheet")]
    private static void ImportFromMenu()
    {
        // The selected level file, or else the one the open scene plays.
        LevelSO level = Selection.activeObject as LevelSO;
        if (!level)
        {
            var loader = UnityEngine.Object.FindFirstObjectByType<LevelLoader>();
            if (loader) level = loader.CurrentLevel;
        }

        if (!level)
        {
            Debug.LogError("[Import] Select a level file first. To make one: Create > ScriptableObject > Level > Definition.");
            return;
        }
        Import(level, out _);
    }

    /// <summary>Changes the level file only when the whole sheet is valid.</summary>
    public static bool Import(LevelSO level, out string report)
    {
        try
        {
            EditorUtility.DisplayProgressBar("Importing level", level.name, 0.5f);
            SheetCell[,] cells = SheetWorkbook.Read(Download(level.sheetLink), level.sheetTab);
            if (cells == null) throw new Exception($"The sheet has no tab named \"{level.sheetTab}\".");

            LevelSheet sheet = LevelSheet.Parse(cells, FindCatalog(), level.enemySpawns);
            return Apply(sheet, level, out report);
        }
        catch (Exception e)
        {
            report = $"Nothing was imported. {e.Message}";
            Debug.LogError($"[Import] {level.name}: {report}", level);
            return false;
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }
    }

    public static bool Apply(LevelSheet sheet, LevelSO level, out string report)
    {
        var problems = new List<string>(sheet.problems);
        if (problems.Count == 0)
        {
            // Checked on a copy, so a sheet with a mistake can't damage a level that works.
            LevelSO copy = UnityEngine.Object.Instantiate(level);
            Write(sheet, copy);
            copy.Validate(problems);
            UnityEngine.Object.DestroyImmediate(copy);
        }

        if (problems.Count > 0)
        {
            report = "Nothing was imported. Fix these in the sheet:\n• " + string.Join("\n• ", problems);
            Debug.LogError($"[Import] {level.name}: {report}", level);
            return false;
        }

        Undo.RecordObject(level, "Import level");
        Write(sheet, level);
        EditorUtility.SetDirty(level);
        AssetDatabase.SaveAssetIfDirty(level);

        report = $"Imported {sheet.size.x} x {sheet.size.y} tiles, 2 brothers and {sheet.enemies.Count} enemies.";
        if (sheet.notes.Count > 0) report += "\n• " + string.Join("\n• ", sheet.notes);
        Debug.Log($"[Import] {level.name}: {report}", level);
        return true;
    }

    private static void Write(LevelSheet sheet, LevelSO level)
    {
        level.SetGrid(sheet.size, sheet.tiles);
        level.playerSpawns = new List<PlayerSpawn>(sheet.brothers);
        level.enemySpawns  = new List<EnemySpawn>(sheet.enemies);
    }

    private static byte[] Download(string link)
    {
        Match id = Regex.Match(link ?? "", @"/d/([\w-]+)");
        if (!id.Success) throw new Exception("Paste the sheet's link into Sheet Link first.");

        byte[] file;
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
            file = client.GetByteArrayAsync($"https://docs.google.com/spreadsheets/d/{id.Groups[1].Value}/export?format=xlsx")
                         .GetAwaiter().GetResult();
        }
        catch (Exception e)
        {
            throw new Exception("Could not download the sheet. Check your connection, and that the sheet is shared as " +
                                $"\"Anyone with the link can view\". ({e.Message})");
        }

        // A private sheet answers with a sign-in page instead of a file.
        if (file.Length < 2 || file[0] != 'P' || file[1] != 'K')
            throw new Exception("The sheet is private. Share it as \"Anyone with the link can view\".");
        return file;
    }

    private static EnemyCatalogSO FindCatalog()
    {
        string[] found = AssetDatabase.FindAssets("t:EnemyCatalogSO");
        if (found.Length == 0) throw new Exception("There is no enemy catalog in the project.");
        return AssetDatabase.LoadAssetAtPath<EnemyCatalogSO>(AssetDatabase.GUIDToAssetPath(found[0]));
    }
}

/// <summary>Adds the import button to a level file's inspector.</summary>
[CustomEditor(typeof(LevelSO))]
public class LevelSOEditor : Editor
{
    private string _report;
    private bool   _worked;

    public override void OnInspectorGUI()
    {
        if (GUILayout.Button("Import from Google Sheet", GUILayout.Height(28)))
        {
            serializedObject.ApplyModifiedProperties();
            _worked = LevelImporter.Import((LevelSO)target, out _report);
            serializedObject.Update();
        }
        if (!string.IsNullOrEmpty(_report)) EditorGUILayout.HelpBox(_report, _worked ? MessageType.Info : MessageType.Error);

        EditorGUILayout.Space();
        DrawDefaultInspector();
    }
}
