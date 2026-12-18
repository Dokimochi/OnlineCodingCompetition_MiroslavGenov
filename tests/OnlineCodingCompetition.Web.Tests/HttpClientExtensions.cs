namespace OnlineCodingCompetition.Web.Tests;

using System.Net;
using System.Text.RegularExpressions;

internal static partial class HttpClientExtensions
{
    /// <summary>Отваря страницата с формата, взима anti-forgery токена и изпраща формата.</summary>
    public static async Task<HttpResponseMessage> PostFormAsync(
        this HttpClient client, string pageUrl, string actionUrl, Dictionary<string, string> fields)
    {
        var page = await client.GetStringAsync(pageUrl);
        var token = TokenRegex().Match(page).Groups[1].Value;
        Assert.False(string.IsNullOrEmpty(token), $"Няма anti-forgery токен на {pageUrl}.");

        fields["__RequestVerificationToken"] = token;
        return await client.PostAsync(actionUrl, new FormUrlEncodedContent(fields));
    }

    public static async Task LoginAsync(this HttpClient client, string email)
    {
        var response = await client.PostFormAsync("/Identity/Account/Login", "/Identity/Account/Login", new Dictionary<string, string>
        {
            ["Input.Email"] = email,
            ["Input.Password"] = TestWebApplicationFactory.DemoPassword,
        });

        // Клиент без автоматично пренасочване получава 302; клиент с него стига до началната страница.
        var loggedIn = response.StatusCode == HttpStatusCode.Redirect || response.RequestMessage?.RequestUri?.AbsolutePath == "/";
        Assert.True(loggedIn, $"Входът с {email} не успя.");
    }

    [GeneratedRegex("name=\"__RequestVerificationToken\" type=\"hidden\" value=\"([^\"]+)\"")]
    private static partial Regex TokenRegex();
}
