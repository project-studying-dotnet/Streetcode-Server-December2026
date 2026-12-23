using System.IO.Compression;
using System.Net;
using System.Net.Sockets;
using System.Text;
using FluentAssertions;
using Streetcode.DAL.Persistence;
using Streetcode.WebApi.Utils;
using Xunit;

namespace Streetcode.XUnitTest.Utils;

public sealed class WebParsingUtilsTests : IDisposable
{
    private readonly string _extractTo = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"))).FullName;

    static WebParsingUtilsTests()
    {
        // The download asks for windows-1251, which .NET provides only after this registration
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public void Dispose() => Directory.Delete(_extractTo, recursive: true);

    [Fact]
    public async Task ParseZipFileFromWebAsync_ValidArchive_ExtractsItAndRemovesTemporaryZip()
    {
        var before = TemporaryArchives();

        await ParseFromLocalServerAsync(HttpStatusCode.OK, CreateArchive("readme.txt"));

        File.Exists(Path.Combine(_extractTo, "readme.txt")).Should().BeTrue();
        TemporaryArchives().Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task ParseZipFileFromWebAsync_CorruptedArchive_RemovesTemporaryZip()
    {
        var before = TemporaryArchives();

        await ParseFromLocalServerAsync(HttpStatusCode.OK, Encoding.ASCII.GetBytes("not a zip"));

        Directory.GetFiles(_extractTo).Should().BeEmpty();
        TemporaryArchives().Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task ParseZipFileFromWebAsync_ServerError_DoesNotThrowOrLeaveFiles()
    {
        var before = TemporaryArchives();

        await ParseFromLocalServerAsync(HttpStatusCode.InternalServerError, Array.Empty<byte>());

        Directory.GetFiles(_extractTo).Should().BeEmpty();
        TemporaryArchives().Should().BeEquivalentTo(before);
    }

    private static string[] TemporaryArchives() => Directory.GetFiles(Path.GetTempPath(), "houses-*.zip");

    private static byte[] CreateArchive(string entryName)
    {
        using var buffer = new MemoryStream();
        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var writer = new StreamWriter(archive.CreateEntry(entryName).Open());
            writer.Write("test");
        }

        return buffer.ToArray();
    }

    private static int FreePort()
    {
        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();
        return port;
    }

    private async Task ParseFromLocalServerAsync(HttpStatusCode status, byte[] body)
    {
        var url = $"http://127.0.0.1:{FreePort()}/";
        using var server = new HttpListener();
        server.Prefixes.Add(url);
        server.Start();

        var serve = Task.Run(async () =>
        {
            var context = await server.GetContextAsync();
            context.Response.StatusCode = (int)status;
            context.Response.ContentType = "application/zip";
            context.Response.ContentLength64 = body.Length;
            await context.Response.OutputStream.WriteAsync(body);
            context.Response.Close();
        });

        await using var dbContext = new StreetcodeDbContext();
        var utils = new WebParsingUtils(dbContext) { FileUrl = url + "houses.zip", ExtractTo = _extractTo };
        await utils.ParseZipFileFromWebAsync();

        // Fails the test if the request never reached the local server
        await serve.WaitAsync(TimeSpan.FromSeconds(5));
    }
}
