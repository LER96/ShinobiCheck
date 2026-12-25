using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using static Constants;

/// <summary>Run from Window > General > Test Runner, Edit Mode.</summary>
public class LevelSheetTests
{
    private static readonly Dictionary<char, Color?> Fills = new()
        { ['.'] = Color.white, ['#'] = Color.black, ['P'] = Color.green, ['R'] = Color.red, ['y'] = Color.yellow, ['?'] = Color.magenta };

    private static BaseEnemySO Enemy(string id)
    {
        var enemy = ScriptableObject.CreateInstance<BaseEnemySO>();
        Set(enemy, "_enemyID", p => p.stringValue = id);
        return enemy;
    }

    private static readonly BaseEnemySO Guard = Enemy("guard"), Scout = Enemy("scout");

    private static void Set(Object target, string property, System.Action<SerializedProperty> set)
    {
        var data = new SerializedObject(target);
        set(data.FindProperty(property));
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    // Cells are separated by spaces: a colour letter, then the cell's text.
    private static LevelSheet Parse(string[] rows, params EnemySpawn[] previous)
    {
        var catalog = ScriptableObject.CreateInstance<EnemyCatalogSO>();
        Set(catalog, "_fallback", p => p.objectReferenceValue = Guard);
        Set(catalog, "_archetypes", p =>
        {
            p.arraySize = 2;
            p.GetArrayElementAtIndex(0).objectReferenceValue = Guard;
            p.GetArrayElementAtIndex(1).objectReferenceValue = Scout;
        });

        var cells = new SheetCell[rows.Length, rows[0].Split(' ').Length];
        for (int r = 0; r < rows.Length; r++)
        {
            string[] row = rows[r].Split(' ');
            for (int c = 0; c < row.Length; c++)
                cells[r, c] = new SheetCell { fill = Fills[row[c][0]], text = row[c].Substring(1) };
        }
        return LevelSheet.Parse(cells, catalog, previous);
    }

    private static Vector2Int V(int x, int y) => new(x, y);

    [Test] public void ReadsWallsSpawnsAndPatrolInOrder()
    {
        LevelSheet s = Parse(new[] { "RE1:scout . yE1_10", "# . yE1_2", "PKage . PHikaru" });

        Assert.IsEmpty(s.problems);
        Assert.AreEqual(V(3, 3), s.size);
        Assert.AreEqual(TileType.Block, s.tiles[1 * 3 + 0]);
        Assert.AreEqual(1, s.tiles.Count(t => t == TileType.Block));
        Assert.AreEqual(Scout, s.enemies[0].archetype);
        Assert.AreEqual(V(0, 2), s.enemies[0].cell);
        CollectionAssert.AreEqual(new[] { V(2, 1), V(2, 2) }, s.enemies[0].patrolPath);
        Assert.AreEqual(V(2, 0), s.brothers.Single(b => b.brother == BrotherId.Light).cell);
        Assert.AreEqual(V(0, 0), s.brothers.Single(b => b.brother == BrotherId.Shadow).cell);
    }

    [Test] public void OneGreenCell_PutsTheOtherBrotherBesideHim()
    {
        LevelSheet s = Parse(new[] { "# RE1 #", ". PKage #" });
        Assert.IsEmpty(s.problems);
        Assert.AreEqual(V(1, 0), s.brothers.Single(b => b.brother == BrotherId.Shadow).cell);
        Assert.AreEqual(V(0, 0), s.brothers.Single(b => b.brother == BrotherId.Light).cell);
    }

    [Test] public void EnemyWithoutType_KeepsTheOneInTheLevelFile()
    {
        var before = new EnemySpawn { id = "E1", archetype = Scout };
        LevelSheet s = Parse(new[] { "P RE1 RE2" , ". . ." }, before);
        Assert.AreEqual(Scout, s.enemies[0].archetype);
        Assert.AreEqual(Guard, s.enemies[1].archetype);
    }

    [TestCase("P RE1:knight", "B1")]
    [TestCase("P R",          "B1")]
    [TestCase("P y",          "B1")]
    [TestCase("P yE9_1",      "E9")]
    [TestCase(". RE1",        "green")]
    [TestCase("PKage PKage",  "Kage")]
    public void Mistakes_AreReportedWithTheirPlace(string row, string mention)
    {
        LevelSheet s = Parse(new[] { row, ". ." });
        Assert.AreEqual(1, s.problems.Count, string.Join(" | ", s.problems));
        StringAssert.Contains(mention, s.problems[0]);
    }

    [Test] public void UnknownColour_IsFloorAndNoted()
    {
        LevelSheet s = Parse(new[] { "P ?", ". ." });
        Assert.IsEmpty(s.problems);
        Assert.IsTrue(s.notes.Any(n => n.Contains("B1")));
    }

    [Test] public void MistakeInTheSheet_LeavesTheLevelFileAlone()
    {
        var level = ScriptableObject.CreateInstance<LevelSO>();
        level.gridSize = V(4, 4);
        level.FillWalkable();

        UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;      // the refusal is logged as an error
        Assert.IsFalse(LevelImporter.Apply(Parse(new[] { "P RE1 RE1", ". . ." }), level, out string report));
        Assert.AreEqual(V(4, 4), level.gridSize);
        StringAssert.Contains("E1", report);
    }

    [Test] public void Workbook_ReadsColoursTextAndThemeColours()
    {
        const string ns = "xmlns=\"http://schemas.openxmlformats.org/spreadsheetml/2006/main\"";
        byte[] file = Zip(
            ("xl/workbook.xml", $"<workbook {ns} xmlns:r=\"http://schemas.openxmlformats.org/officeDocument/2006/relationships\"><sheets><sheet name=\"A\" r:id=\"r1\"/><sheet name=\"Map\" r:id=\"r2\"/></sheets></workbook>"),
            ("xl/_rels/workbook.xml.rels", "<Relationships><Relationship Id=\"r1\" Target=\"worksheets/sheet1.xml\"/><Relationship Id=\"r2\" Target=\"worksheets/sheet2.xml\"/></Relationships>"),
            ("xl/styles.xml", $"<styleSheet {ns}><fills><fill><patternFill patternType=\"none\"/></fill><fill><patternFill patternType=\"solid\"><fgColor rgb=\"FFFF0000\"/></patternFill></fill><fill><patternFill patternType=\"solid\"><fgColor theme=\"1\"/></patternFill></fill></fills><cellXfs><xf fillId=\"0\"/><xf fillId=\"1\"/><xf fillId=\"2\"/></cellXfs></styleSheet>"),
            ("xl/theme/theme1.xml", "<a:theme xmlns:a=\"http://schemas.openxmlformats.org/drawingml/2006/main\"><a:clrScheme><a:dk1><a:srgbClr val=\"000000\"/></a:dk1><a:lt1><a:srgbClr val=\"FFFFFF\"/></a:lt1></a:clrScheme></a:theme>"),
            ("xl/sharedStrings.xml", $"<sst {ns}><si><r><t>E</t></r><r><t>1</t></r></si></sst>"),
            ("xl/worksheets/sheet1.xml", $"<worksheet {ns}/>"),
            ("xl/worksheets/sheet2.xml", $"<worksheet {ns}><sheetData><row r=\"2\"><c r=\"B2\" s=\"1\" t=\"s\"><v>0</v></c><c r=\"C2\" s=\"2\"/><c r=\"AA9\" s=\"0\"/></row></sheetData></worksheet>"));

        SheetCell[,] cells = SheetWorkbook.Read(file, "map");
        Assert.AreEqual((2, 3), (cells.GetLength(0), cells.GetLength(1)));      // the blank AA9 doesn't stretch the grid
        Assert.AreEqual("E1", cells[1, 1].text);
        Assert.AreEqual(Color.red, cells[1, 1].fill);
        Assert.AreEqual(Color.black, cells[1, 2].fill);
        Assert.IsNull(SheetWorkbook.Read(file, "missing"));
    }

    private static byte[] Zip(params (string path, string text)[] files)
    {
        var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create, true))
            foreach (var (path, text) in files)
            {
                using var writer = new StreamWriter(zip.CreateEntry(path).Open());
                writer.Write(text);
            }
        return stream.ToArray();
    }
}
