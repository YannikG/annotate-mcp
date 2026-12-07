using Microsoft.JSInterop;

namespace Annotate.Web;

public readonly record struct ReportDownload(bool Saved, string Error);

public interface IReportScript
{
    Task<ReportDownload> DownloadAsync(string html, string fileName);

    Task<ReportDownload> DownloadFileAsync(byte[] bytes, string fileName, string contentType);

    Task CloseAsync();
}

internal sealed class JsReportScript(IJSRuntime runtime) : IReportScript
{
    public Task<ReportDownload> DownloadAsync(string html, string fileName) =>
        Invoke("annotateReport.download", html, fileName);

    public Task<ReportDownload> DownloadFileAsync(byte[] bytes, string fileName, string contentType) =>
        Invoke("annotateReport.downloadFile", Convert.ToBase64String(bytes), fileName, contentType);

    private async Task<ReportDownload> Invoke(string identifier, params object[] arguments)
    {
        try
        {
            string? error = await runtime.InvokeAsync<string?>(identifier, arguments);
            return error is null
                ? new ReportDownload(true, "")
                : new ReportDownload(false, error);
        }
        catch (Exception exception)
        {
            return new ReportDownload(false, exception.Message);
        }
    }

    public Task CloseAsync() => runtime.InvokeVoidAsync("annotateReport.close").AsTask();
}