using FeedForge.Application.Security;
using FeedForge.Infrastructure.Storage;
using Microsoft.Extensions.Options;

namespace FeedForge.Tests;

[TestClass]
public class SecurityBasicsTests
{
    [TestMethod]
    public void UrlSafety_BlocksPrivateHostsAndRanges()
    {
        Assert.ThrowsException<InvalidOperationException>(() => UrlSafety.EnsureSafeHttpUrl("http://127.0.0.1/x"));
        Assert.ThrowsException<InvalidOperationException>(() => UrlSafety.EnsureSafeHttpUrl("http://10.1.2.3/x"));
        Assert.ThrowsException<InvalidOperationException>(() => UrlSafety.EnsureSafeHttpUrl("http://172.16.5.1/x"));
        Assert.ThrowsException<InvalidOperationException>(() => UrlSafety.EnsureSafeHttpUrl("http://192.168.0.10/x"));
        Assert.ThrowsException<InvalidOperationException>(() => UrlSafety.EnsureSafeHttpUrl("http://169.254.169.254/latest"));
        Assert.ThrowsException<InvalidOperationException>(() => UrlSafety.EnsureSafeHttpUrl("file:///etc/passwd"));

        UrlSafety.EnsureSafeHttpUrl("https://example.com/audio.mp3");
    }

    [TestMethod]
    public void LocalBlobStorage_RejectsPathTraversal()
    {
        var root = Path.Combine(Path.GetTempPath(), $"ff-root-{Guid.NewGuid():N}");
        Directory.CreateDirectory(root);
        try
        {
            var storage = new LocalBlobStorage(Options.Create(new LocalBlobStorageOptions
            {
                RootPath = root,
                PublicBaseUrl = "http://localhost/media"
            }));

            Assert.ThrowsException<InvalidOperationException>(() => storage.GetFullPath("../secret.txt"));
            Assert.ThrowsException<InvalidOperationException>(() => storage.GetFullPath("../../etc/passwd"));

            var ok = storage.GetFullPath("episodes/a/audio.mp3");
            StringAssert.StartsWith(ok, Path.GetFullPath(root));
        }
        finally
        {
            if (Directory.Exists(root))
            {
                Directory.Delete(root, recursive: true);
            }
        }
    }
}
