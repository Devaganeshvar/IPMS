using System.Text;
using IPMS.Core.Utilities;

namespace IPMS.Features.Reports.Exporters;

public class WordExporter : FileExporter
{
    public override string Format => "RTF";

    public override string Extension => "rtf";

    protected override async Task WriteContentAsync(string fullPath, string content)
    {
        string formattedContent = content
            .Replace(@"\", @"\\")
            .Replace("{", @"\{")
            .Replace("}", @"\}");

        string rtfContent = $@"{{\rtf1\ansi\deff0{{\fonttbl{{\f0 Courier New;}}}}\f0\fs20 {formattedContent} }}";

        await File.WriteAllTextAsync(fullPath, rtfContent, Encoding.UTF8);
    }
}