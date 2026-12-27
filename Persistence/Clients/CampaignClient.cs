using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Application.Interfaces.Campaigns;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace Persistence.Clients;

// The campaign service (Laravel JSON-RPC, flat parameters), called with the user's token: it only tells of their campaigns.
// Without RpcServices:CampaignService the schedule knows what campaign-member-changed brings, and no more.
public sealed class CampaignClient(HttpClient http, IConfiguration configuration, ILogger<CampaignClient> logger) : ICampaigns
{
    private const int PageSize = 100;
    private const int PagesAtMost = 20;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private sealed record Page(List<ICampaigns.Campaign> Items, bool HasNextPage);

    public async Task<IReadOnlyList<ICampaigns.Campaign>?> Mine(string token, CancellationToken ct)
    {
        var all = new List<ICampaigns.Campaign>();
        for (var number = 1; number <= PagesAtMost; number++)
        {
            // Half a list would look like campaigns deleted.
            if (await Call<Page>("ListMyCampaigns", new { page = number, pageSize = PageSize }, token, ct) is not { } page) return null;
            all.AddRange(page.Items);
            if (!page.HasNextPage) return all;
        }
        return null;
    }

    public Task<ICampaigns.Membership?> MembershipOf(Guid campaignId, string token, CancellationToken ct)
        => Call<ICampaigns.Membership>("GetMembershipSnapshot", new { campaignId }, token, ct);

    private async Task<T?> Call<T>(string method, object parameters, string token, CancellationToken ct) where T : class
    {
        if (configuration["RpcServices:CampaignService"] is not { Length: > 0 } url) return null;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = JsonContent.Create(new { jsonrpc = "2.0", id = Guid.NewGuid(), method, @params = parameters }, options: Json),
            };
            // With a Content-Length: PHP's own server doesn't read a chunked body.
            await request.Content.LoadIntoBufferAsync(ct);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            using var response = await http.SendAsync(request, ct);
            var answer = JsonNode.Parse(await response.Content.ReadAsStringAsync(ct));
            if (answer?["result"] is { } result) return result.Deserialize<T>(Json);
            logger.LogWarning("{Method} was refused by the campaign service: {Error}", method, answer?["error"]?["message"]);
        }
        catch (Exception e) when (e is HttpRequestException or JsonException || (e is OperationCanceledException && !ct.IsCancellationRequested))
        {
            logger.LogWarning("{Method}: the campaign service didn't answer: {Error}", method, e.Message);
        }
        return null;
    }
}
