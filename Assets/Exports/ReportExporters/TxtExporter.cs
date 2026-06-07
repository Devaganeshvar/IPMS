using System.Text;
using IPMS.Core.Utilities;

namespace IPMS.Features.Reports.Exporters;

public class TxtExporter : FileExporter
{
    public override string Format => "TXT";

    public override string Extension => "txt";

    protected override async Task WriteContentAsync(string fullPath, string content)
    {
        await File.WriteAllTextAsync(fullPath, content, Encoding.UTF8);
    }
}