namespace IPMS.Core.Interfaces;

public interface IExporter
{
    Action<string>? OnProgress { get; set; }

    Action<Exception>? OnError { get; set; }

    Task<string> ExportAsync(string content, string fileName);
}