using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using Xunit;
using Xunit.Abstractions;

namespace Sb.Nuget.Tests;

public class UiApiIntegrationTests
{
  private const string UiUsername = "test";
  private const string UiPassword = "test";

  private readonly ITestOutputHelper _output;

  public UiApiIntegrationTests(ITestOutputHelper output)
  {
    _output = output;
  }

  [Fact]
  public async Task UiApi_RequiresLogin()
  {
    using var app = new SbNugetTestApplication(_output);
    using var client = app.CreateClient();

    using var response = await client.GetAsync("/api/ui/packages");

    Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
  }

  [Fact]
  public async Task Login_AllowsUiApiAccess()
  {
    using var app = new SbNugetTestApplication(_output);
    using var client = app.CreateClient();

    await LoginAsync(client);

    using var me = await client.GetAsync("/api/ui/auth/me");
    using var packages = await client.GetAsync("/api/ui/packages");
    using var config = await client.GetAsync("/api/ui/config");

    Assert.Equal(HttpStatusCode.OK, me.StatusCode);
    Assert.Equal(HttpStatusCode.OK, packages.StatusCode);
    Assert.Equal(HttpStatusCode.OK, config.StatusCode);
  }

  [Fact]
  public async Task BatchUpload_UploadsPackageAndSymbol()
  {
    using var app = new SbNugetTestApplication(_output);
    using var client = app.CreateClient();

    await LoginAsync(client);

    using var form = new MultipartFormDataContent();
    using var package = TestResources.GetResourceStream(TestResources.Package);
    using var symbol = TestResources.GetResourceStream(TestResources.SymbolPackage);

    form.Add(
      new ByteArrayContent(ReadAllBytes(package)),
      "files",
      TestResources.Package);
    form.Add(
      new ByteArrayContent(ReadAllBytes(symbol)),
      "files",
      TestResources.SymbolPackage);

    using var response = await client.PostAsync("/api/ui/packages", form);
    var json = await response.Content.ReadAsStringAsync();

    Assert.Equal(HttpStatusCode.Created, response.StatusCode);

    using var document = JsonDocument.Parse(json);
    var results = document.RootElement.GetProperty("results");

    Assert.Equal(2, results.GetArrayLength());
    foreach (var result in results.EnumerateArray())
    {
      Assert.True(result.GetProperty("success").GetBoolean());
    }
  }

  [Fact]
  public async Task UiCookie_AndNuGetCredentials_AreIndependent()
  {
    var config = new Dictionary<string, string>
    {
      ["Authentication:Credentials:0:Username"] = "nuget",
      ["Authentication:Credentials:0:Password"] = "secret",
    };

    using var app = new SbNugetTestApplication(
      _output,
      inMemoryConfiguration: dict =>
      {
        foreach (var pair in config)
        {
          dict[pair.Key] = pair.Value;
        }
      });

    using var uiClient = app.CreateClient();
    await LoginAsync(uiClient);

    using var cookieOnNuGetApi = await uiClient.GetAsync("/v3/search?q=TestData");
    Assert.Equal(HttpStatusCode.Unauthorized, cookieOnNuGetApi.StatusCode);

    using var basicClient = app.CreateClient();
    var basic = Convert.ToBase64String(Encoding.UTF8.GetBytes("nuget:secret"));
    basicClient.DefaultRequestHeaders.Authorization =
      new AuthenticationHeaderValue("Basic", basic);

    using var keyOnUiApi = await basicClient.GetAsync("/api/ui/packages");
    Assert.Equal(HttpStatusCode.Unauthorized, keyOnUiApi.StatusCode);

    using var nugetApiWithKey = await basicClient.GetAsync("/v3/search?q=TestData");
    Assert.Equal(HttpStatusCode.OK, nugetApiWithKey.StatusCode);
  }

  private static async Task LoginAsync(HttpClient client)
  {
    if (!client.DefaultRequestHeaders.Contains("X-Requested-With"))
    {
      client.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
    }

    using var response = await client.PostAsJsonAsync(
      "/api/ui/auth/login",
      new
      {
        username = UiUsername,
        password = UiPassword,
      });

    Assert.Equal(HttpStatusCode.OK, response.StatusCode);
  }

  private static byte[] ReadAllBytes(Stream stream)
  {
    using var buffer = new MemoryStream();
    stream.CopyTo(buffer);
    return buffer.ToArray();
  }
}
