using System.Net;

namespace SwiftGet.Core;

#pragma warning disable SYSLIB0014 // FtpWebRequest is the only FTP client in .NET; it still works fine

/// <summary>FTP support: size probe and reading from an offset (REST), so FTP files get resume and multiple connections too.</summary>
public static class Ftp
{
    public static bool IsFtp(string url) => url.StartsWith("ftp://", StringComparison.OrdinalIgnoreCase);

    static FtpWebRequest Create(string url, string method)
    {
        var uri = new Uri(url);
        var req = (FtpWebRequest)WebRequest.Create(uri);
        req.Method = method;
        req.UseBinary = true;
        req.UsePassive = true;
        req.KeepAlive = false;
        req.Proxy = null;
        req.Timeout = 30000;
        req.ReadWriteTimeout = 30000;
        req.Credentials = Http.CredentialsFor(uri) ?? new NetworkCredential("anonymous", "swiftget@");
        return req;
    }

    public static async Task<ProbeResult> ProbeAsync(string url, CancellationToken ct)
    {
        long size = -1;
        var req = Create(url, WebRequestMethods.Ftp.GetFileSize);
        using (ct.Register(req.Abort))
        using (var resp = (FtpWebResponse)await req.GetResponseAsync())
            size = resp.ContentLength;

        DateTimeOffset? modified = null;
        try
        {
            var req2 = Create(url, WebRequestMethods.Ftp.GetDateTimestamp);
            using (ct.Register(req2.Abort))
            using (var resp2 = (FtpWebResponse)await req2.GetResponseAsync())
                modified = resp2.LastModified;
        }
        catch { /* MDTM isn't supported by every server */ }

        var name = Format.FileNameFromUrl(url);
        return new ProbeResult(name, size, size > 0, null, LastModified: modified);
    }

    /// <summary>Opens the file at <paramref name="offset"/>. Dispose the result to close the connection.</summary>
    public static async Task<(Stream Stream, IDisposable Owner)> OpenAsync(string url, long offset, CancellationToken ct)
    {
        var req = Create(url, WebRequestMethods.Ftp.DownloadFile);
        req.ContentOffset = offset;
        var reg = ct.Register(req.Abort);
        var resp = (FtpWebResponse)await req.GetResponseAsync();
        var net = resp.GetResponseStream();
        return (new DataStream(net, req), new Owner(resp, reg, req));
    }

    /// <summary>
    /// Closing an FTP stream before the end of the file (a finished part) waits for the server's answer, up to 30 seconds
    /// with servers that send none. Aborting first closes it at once.
    /// </summary>
    sealed class DataStream(Stream inner, FtpWebRequest req) : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override int Read(byte[] buffer, int offset, int count) => inner.Read(buffer, offset, count);
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default) => inner.ReadAsync(buffer, ct);
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct) => inner.ReadAsync(buffer, offset, count, ct);
        public override void Flush() { }
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                try { req.Abort(); } catch { }
                try { inner.Dispose(); } catch { }
            }
            base.Dispose(disposing);
        }
    }

    sealed class Owner(FtpWebResponse resp, CancellationTokenRegistration reg, FtpWebRequest req) : IDisposable
    {
        public void Dispose()
        {
            reg.Dispose();
            // Abort instead of a polite close: we may stop reading before the end of the file (segment finished).
            try { req.Abort(); } catch { }
            try { resp.Dispose(); } catch { }
        }
    }
}
