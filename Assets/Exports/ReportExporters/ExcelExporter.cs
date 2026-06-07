using System.Text;
using IPMS.Core.Utilities;

namespace IPMS.Features.Reports.Exporters;

public class ExcelExporter : FileExporter
{
    public override string Format => "CSV";

    public override string Extension => "csv";

    protected override async Task WriteContentAsync(string fullPath, string content)
    {
        string[] reportLines = content.Split(Environment.NewLine);

        var csvLines = reportLines.Select(line =>
            $"\"{line.Replace("\"", "\"\"")}\"");

        await File.WriteAllLinesAsync(fullPath, csvLines, Encoding.UTF8);
    }
}