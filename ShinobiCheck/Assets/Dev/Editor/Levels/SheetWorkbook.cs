using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Xml.Linq;
using UnityEngine;

/// <summary>One cell of the level sheet. No fill means the cell was never coloured.</summary>
public struct SheetCell
{
    public Color? fill;
    public string text;

    public bool IsEmpty => fill == null && string.IsNullOrWhiteSpace(text);
}

/// <summary>
/// Reads text and cell colours out of an .xlsx file, the format Google Sheets exports.
/// Only what a level needs: no formulas, merged cells or conditional colours.
/// </summary>
public static class SheetWorkbook
{
    private static readonly XNamespace Main = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace Rel  = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace Draw = "http://schemas.openxmlformats.org/drawingml/2006/main";

    /// <param name="tab">Tab name, or empty for the first tab.</param>
    /// <returns>Cells as [row, column] from the top left, or null when there is no such tab.</returns>
    public static SheetCell[,] Read(byte[] xlsx, string tab)
    {
        using var zip = new ZipArchive(new MemoryStream(xlsx), ZipArchiveMode.Read);

        XElement sheet = Load(zip, "xl/workbook.xml").Descendants(Main + "sheet")
            .FirstOrDefault(s => string.IsNullOrWhiteSpace(tab) ||
                                 string.Equals((string)s.Attribute("name"), tab.Trim(), System.StringComparison.OrdinalIgnoreCase));
        if (sheet == null) return null;

        string relation = (string)sheet.Attribute(Rel + "id");
        string target   = (string)Load(zip, "xl/_rels/workbook.xml.rels").Elements()
            .First(r => (string)r.Attribute("Id") == relation).Attribute("Target");

        List<Color?> fills   = ReadFills(zip);
        List<string> strings = ReadStrings(zip);

        var found = new Dictionary<Vector2Int, SheetCell>();
        XElement page = Load(zip, target.StartsWith("/") ? target.Substring(1) : "xl/" + target);
        foreach (XElement c in page.Descendants(Main + "c"))
        {
            var cell = new SheetCell { fill = fills[(int?)c.Attribute("s") ?? 0], text = ReadText(c, strings) };
            if (!cell.IsEmpty) found[ParseAddress((string)c.Attribute("r"))] = cell;
        }

        if (found.Count == 0) return new SheetCell[0, 0];
        var cells = new SheetCell[found.Keys.Max(p => p.y) + 1, found.Keys.Max(p => p.x) + 1];
        foreach (var pair in found) cells[pair.Key.y, pair.Key.x] = pair.Value;
        return cells;
    }

    private static string ReadText(XElement cell, List<string> strings)
    {
        string type = (string)cell.Attribute("t");
        if (type == "inlineStr") return string.Concat(cell.Descendants(Main + "t").Select(t => t.Value));

        string value = (string)cell.Element(Main + "v");
        return type == "s" && value != null ? strings[int.Parse(value)] : value;
    }

    private static List<string> ReadStrings(ZipArchive zip) =>
        zip.GetEntry("xl/sharedStrings.xml") == null
            ? new List<string>()
            : Load(zip, "xl/sharedStrings.xml").Elements(Main + "si")
                .Select(s => string.Concat(s.Descendants(Main + "t").Select(t => t.Value))).ToList();

    // One entry per cell style, so a cell's "s" number looks its colour up directly.
    private static List<Color?> ReadFills(ZipArchive zip)
    {
        XElement styles = Load(zip, "xl/styles.xml");
        List<Color> theme = ReadTheme(zip);

        List<Color?> fills = styles.Element(Main + "fills").Elements(Main + "fill").Select(fill =>
        {
            XElement pattern = fill.Element(Main + "patternFill");
            return (string)pattern?.Attribute("patternType") == "solid"
                ? ReadColor(pattern.Element(Main + "fgColor"), theme) : null;
        }).ToList();

        return styles.Element(Main + "cellXfs").Elements(Main + "xf")
            .Select(xf => fills[(int?)xf.Attribute("fillId") ?? 0]).ToList();
    }

    private static Color? ReadColor(XElement color, List<Color> theme)
    {
        string rgb = (string)color?.Attribute("rgb");
        if (rgb != null) return ParseHex(rgb);

        int? index = (int?)color?.Attribute("theme");
        return index < theme.Count ? theme[index.Value] : null;
    }

    private static List<Color> ReadTheme(ZipArchive zip)
    {
        if (zip.GetEntry("xl/theme/theme1.xml") == null) return new List<Color>();

        List<Color> colors = Load(zip, "xl/theme/theme1.xml").Descendants(Draw + "clrScheme").First().Elements()
            .Select(e => e.Elements().First())
            .Select(e => ParseHex((string)e.Attribute("lastClr") ?? (string)e.Attribute("val"))).ToList();

        // The file lists dark before light, but cells number them the other way round.
        for (int i = 0; i + 1 < Mathf.Min(4, colors.Count); i += 2)
            (colors[i], colors[i + 1]) = (colors[i + 1], colors[i]);
        return colors;
    }

    private static Color ParseHex(string hex)
    {
        uint value = uint.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return new Color32((byte)(value >> 16), (byte)(value >> 8), (byte)value, 255);
    }

    // "C8" is column 2, row 7.
    private static Vector2Int ParseAddress(string address)
    {
        int column = 0, i = 0;
        for (; char.IsLetter(address[i]); i++) column = column * 26 + (char.ToUpperInvariant(address[i]) - 'A' + 1);
        return new Vector2Int(column - 1, int.Parse(address.Substring(i)) - 1);
    }

    private static XElement Load(ZipArchive zip, string path)
    {
        using Stream stream = zip.GetEntry(path).Open();
        return XDocument.Load(stream).Root;
    }
}
