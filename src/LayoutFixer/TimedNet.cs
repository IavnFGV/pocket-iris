using System.Diagnostics;
using System.Net;
using System.Net.Http;

namespace LayoutFixer;

/// <summary>Writes how every request to the network has ended and how long it took. The address itself is not written.</summary>
internal sealed class TimedNet(RunLog log) : DelegatingHandler(new SocketsHttpHandler
{
    // As in the common code: a redirect could carry the key to another address.
    AllowAutoRedirect = false, UseCookies = false, ConnectTimeout = TimeSpan.FromSeconds(15),
})
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancel)
    {
        var operation = request.RequestUri?.Host switch
        {
            "api.github.com" => "net_versions",
            "github.com" or "release-assets.githubusercontent.com" or "objects.githubusercontent.com" => "net_download",
            _ => "net_feedback",
        };
        var since = Stopwatch.GetTimestamp();
        if (operation == "net_feedback") log.Add("net_feedback_start", null); // It may take minutes.
        try
        {
            var (answer, delay) = Bench.Of("net");
            if (delay > TimeSpan.Zero) await Task.Delay(delay, cancel).ConfigureAwait(false);
            var response = answer == null ? await base.SendAsync(request, cancel).ConfigureAwait(false)
                : int.TryParse(answer, out var code) ? new HttpResponseMessage((HttpStatusCode)code) { RequestMessage = request, Content = new StringContent("") }
                : throw new HttpRequestException("Bench");
            log.Work(operation, ((int)response.StatusCode).ToString(), since, failed: (int)response.StatusCode >= 400);
            return response;
        }
        catch (Exception error)
        {
            log.Work(operation, error.GetType().Name, since, failed: true);
            throw;
        }
    }
}
