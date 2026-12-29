using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: AssemblyTitle("练迹")]
[assembly: AssemblyDescription("离线健身日记")]
[assembly: AssemblyProduct("练迹")]
[assembly: AssemblyVersion("1.2.0.0")]
[assembly: AssemblyFileVersion("1.2.0.0")]

namespace LianjiDesktop
{
    static class Program
    {
        private const int DefaultPort = 41739;
        private const string MutexName = "Local\\LianjiDesktopApp_41739";
        private const string CspHeader =
            "default-src 'self'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; " +
            "img-src 'self' data: blob:; connect-src 'none'; object-src 'none'; base-uri 'none'; form-action 'none'";

        private static readonly Dictionary<string, ResourceEntry> Routes = new Dictionary<string, ResourceEntry>(StringComparer.Ordinal);

        private sealed class ResourceEntry
        {
            public readonly string ContentType;
            public readonly byte[] Bytes;

            public ResourceEntry(string contentType, byte[] bytes)
            {
                ContentType = contentType;
                Bytes = bytes;
            }
        }

        private sealed class LocalServer : IDisposable
        {
            private readonly TcpListener _listener;
            private readonly Thread _thread;
            private volatile bool _running;

            public int Port { get; private set; }

            public LocalServer(int port)
            {
                _listener = new TcpListener(IPAddress.Loopback, port);
                _listener.Start();
                Port = ((IPEndPoint)_listener.LocalEndpoint).Port;
                _running = true;
                _thread = new Thread(AcceptLoop);
                _thread.IsBackground = true;
                _thread.Start();
            }

            private void AcceptLoop()
            {
                while (_running)
                {
                    TcpClient client = null;
                    try
                    {
                        client = _listener.AcceptTcpClient();
                    }
                    catch (SocketException)
                    {
                        break;
                    }
                    catch (ObjectDisposedException)
                    {
                        break;
                    }

                    ThreadPool.QueueUserWorkItem(HandleClient, client);
                }
            }

            private static void HandleClient(object state)
            {
                using (TcpClient client = (TcpClient)state)
                {
                    client.ReceiveTimeout = 5000;
                    client.SendTimeout = 5000;
                    try
                    {
                        using (NetworkStream stream = client.GetStream())
                        {
                            string requestLine = ReadRequestHeaders(stream);
                            if (string.IsNullOrEmpty(requestLine))
                            {
                                return;
                            }

                            string[] parts = requestLine.Split(' ');
                            if (parts.Length < 2)
                            {
                                WriteResponse(stream, "400 Bad Request", "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("Bad Request"), true);
                                return;
                            }

                            string method = parts[0].ToUpperInvariant();
                            if (method != "GET" && method != "HEAD")
                            {
                                WriteResponse(stream, "405 Method Not Allowed", "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("Method Not Allowed"), method == "HEAD");
                                return;
                            }

                            string rawPath = parts[1];
                            int q = rawPath.IndexOf('?');
                            if (q >= 0) rawPath = rawPath.Substring(0, q);
                            int h = rawPath.IndexOf('#');
                            if (h >= 0) rawPath = rawPath.Substring(0, h);
                            if (rawPath == "") rawPath = "/";

                            ResourceEntry entry;
                            if (!Routes.TryGetValue(rawPath, out entry))
                            {
                                WriteResponse(stream, "404 Not Found", "text/plain; charset=utf-8", Encoding.UTF8.GetBytes("Not Found"), method == "HEAD");
                                return;
                            }

                            WriteResponse(stream, "200 OK", entry.ContentType, entry.Bytes, method == "HEAD");
                        }
                    }
                    catch (IOException)
                    {
                    }
                    catch (SocketException)
                    {
                    }
                }
            }

            private static string ReadRequestHeaders(NetworkStream stream)
            {
                List<byte> buffer = new List<byte>(1024);
                byte[] chunk = new byte[1024];
                int matched = 0;

                while (buffer.Count < 16384)
                {
                    int read = stream.Read(chunk, 0, Math.Min(chunk.Length, 16384 - buffer.Count));
                    if (read <= 0) break;

                    for (int i = 0; i < read; i++)
                    {
                        byte b = chunk[i];
                        buffer.Add(b);
                        if ((matched == 0 && b == 13) ||
                            (matched == 1 && b == 10) ||
                            (matched == 2 && b == 13) ||
                            (matched == 3 && b == 10))
                        {
                            matched++;
                            if (matched == 4)
                            {
                                string text = Encoding.ASCII.GetString(buffer.ToArray());
                                int eol = text.IndexOf("\r\n", StringComparison.Ordinal);
                                return eol > 0 ? text.Substring(0, eol) : string.Empty;
                            }
                        }
                        else
                        {
                            matched = (b == 13) ? 1 : 0;
                        }
                    }
                }
                return string.Empty;
            }

            private static void WriteResponse(NetworkStream stream, string status, string contentType, byte[] body, bool headOnly)
            {
                StringBuilder sb = new StringBuilder();
                sb.Append("HTTP/1.1 ").Append(status).Append("\r\n");
                sb.Append("Content-Type: ").Append(contentType).Append("\r\n");
                sb.Append("Content-Length: ").Append(body.Length).Append("\r\n");
                sb.Append("Cache-Control: no-store\r\n");
                sb.Append("X-Content-Type-Options: nosniff\r\n");
                sb.Append("Referrer-Policy: no-referrer\r\n");
                sb.Append("Content-Security-Policy: ").Append(CspHeader).Append("\r\n");
                sb.Append("Connection: close\r\n\r\n");

                byte[] headers = Encoding.ASCII.GetBytes(sb.ToString());
                stream.Write(headers, 0, headers.Length);
                if (!headOnly && body.Length > 0)
                {
                    stream.Write(body, 0, body.Length);
                }
                stream.Flush();
            }

            public void Dispose()
            {
                _running = false;
                try { _listener.Stop(); } catch { }
            }
        }

        private static byte[] LoadEmbedded(Assembly asm, string name)
        {
            using (Stream s = asm.GetManifestResourceStream(name))
            {
                if (s == null)
                {
                    throw new InvalidOperationException("Missing embedded resource: " + name);
                }
                using (MemoryStream ms = new MemoryStream())
                {
                    byte[] buf = new byte[8192];
                    int n;
                    while ((n = s.Read(buf, 0, buf.Length)) > 0)
                    {
                        ms.Write(buf, 0, n);
                    }
                    return ms.ToArray();
                }
            }
        }

        private static void InitRoutes()
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            byte[] indexBytes = LoadEmbedded(asm, "index.html");
            byte[] manifestBytes = LoadEmbedded(asm, "manifest.webmanifest");
            byte[] icon192Bytes = LoadEmbedded(asm, "icons/icon-192.png");
            byte[] icon512Bytes = LoadEmbedded(asm, "icons/icon-512.png");
            byte[] faviconBytes = LoadEmbedded(asm, "icons/favicon.svg");

            Routes["/"] = new ResourceEntry("text/html; charset=utf-8", indexBytes);
            Routes["/index.html"] = new ResourceEntry("text/html; charset=utf-8", indexBytes);
            Routes["/manifest.webmanifest"] = new ResourceEntry("application/manifest+json; charset=utf-8", manifestBytes);
            Routes["/icons/icon-192.png"] = new ResourceEntry("image/png", icon192Bytes);
            Routes["/icons/icon-512.png"] = new ResourceEntry("image/png", icon512Bytes);
            Routes["/icons/favicon.svg"] = new ResourceEntry("image/svg+xml", faviconBytes);
            Routes["/favicon.ico"] = new ResourceEntry("image/svg+xml", faviconBytes);
        }

        private static string FindAppBrowser()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);

            string[] candidates = new string[]
            {
                Path.Combine(pf86, "Microsoft", "Edge", "Application", "msedge.exe"),
                Path.Combine(pf, "Microsoft", "Edge", "Application", "msedge.exe"),
                Path.Combine(local, "Microsoft", "Edge", "Application", "msedge.exe"),
                Path.Combine(pf, "Google", "Chrome", "Application", "chrome.exe"),
                Path.Combine(pf86, "Google", "Chrome", "Application", "chrome.exe"),
                Path.Combine(local, "Google", "Chrome", "Application", "chrome.exe")
            };

            for (int i = 0; i < candidates.Length; i++)
            {
                if (!string.IsNullOrEmpty(candidates[i]) && File.Exists(candidates[i]))
                {
                    return candidates[i];
                }
            }
            return null;
        }

        private static Process LaunchBrowserApp(string browser, string url)
        {
            string profileDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "Lianji",
                "DesktopProfile"
            );
            Directory.CreateDirectory(profileDir);

            string args = string.Format(
                "--app=\"{0}\" --user-data-dir=\"{1}\" --window-size=480,860 --no-first-run --no-default-browser-check --disable-background-mode",
                url,
                profileDir
            );

            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = browser;
            psi.Arguments = args;
            psi.UseShellExecute = false;
            return Process.Start(psi);
        }

        private static void OpenDefaultBrowser(string url)
        {
            ProcessStartInfo psi = new ProcessStartInfo();
            psi.FileName = url;
            psi.UseShellExecute = true;
            Process.Start(psi);
        }

        private static int RunSelfTest(string reportPath)
        {
            using (LocalServer server = new LocalServer(0))
            {
                string baseUrl = "http://127.0.0.1:" + server.Port;
                byte[] expectedIndex = Routes["/"].Bytes;

                byte[] gotIndex;
                string csp;
                int cIndex = HttpGet(baseUrl + "/", out gotIndex, out csp);
                if (cIndex != 200) throw new Exception("GET / returned " + cIndex);
                if (string.IsNullOrEmpty(csp) || csp.IndexOf("connect-src 'none'", StringComparison.Ordinal) < 0)
                    throw new Exception("Missing or invalid CSP header: " + csp);
                if (!BytesEqual(expectedIndex, gotIndex))
                    throw new Exception("GET / body mismatch");

                byte[] gotManifest;
                string unusedCsp;
                int cManifest = HttpGet(baseUrl + "/manifest.webmanifest", out gotManifest, out unusedCsp);
                if (cManifest != 200 || gotManifest.Length == 0)
                    throw new Exception("GET /manifest.webmanifest returned " + cManifest);

                byte[] gotIcon;
                int cIcon = HttpGet(baseUrl + "/icons/icon-192.png", out gotIcon, out unusedCsp);
                if (cIcon != 200 || gotIcon.Length == 0)
                    throw new Exception("GET /icons/icon-192.png returned " + cIcon);

                byte[] got404;
                int c404 = HttpGet(baseUrl + "/not-found", out got404, out unusedCsp);
                if (c404 != 404)
                    throw new Exception("GET /not-found returned " + c404);

                string summary = string.Format(
                    "SELF_TEST_OK\r\nindex_bytes={0}\r\nmanifest_bytes={1}\r\nicon192_bytes={2}\r\nnot_found_status={3}\r\ncsp={4}\r\n",
                    gotIndex.Length,
                    gotManifest.Length,
                    gotIcon.Length,
                    c404,
                    csp
                );
                File.WriteAllText(reportPath, summary, Encoding.UTF8);
                return 0;
            }
        }

        private static int HttpGet(string url, out byte[] body, out string csp)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.Proxy = null;
            req.Timeout = 5000;
            HttpWebResponse resp = null;
            try
            {
                resp = (HttpWebResponse)req.GetResponse();
            }
            catch (WebException ex)
            {
                resp = ex.Response as HttpWebResponse;
                if (resp == null) throw;
            }

            using (resp)
            {
                csp = resp.Headers["Content-Security-Policy"] ?? string.Empty;
                using (Stream s = resp.GetResponseStream())
                using (MemoryStream ms = new MemoryStream())
                {
                    if (s != null)
                    {
                        byte[] buf = new byte[8192];
                        int n;
                        while ((n = s.Read(buf, 0, buf.Length)) > 0)
                        {
                            ms.Write(buf, 0, n);
                        }
                    }
                    body = ms.ToArray();
                }
                return (int)resp.StatusCode;
            }
        }

        private static bool BytesEqual(byte[] a, byte[] b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
            {
                if (a[i] != b[i]) return false;
            }
            return true;
        }

        private static void ShowFallbackWindow(string url)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            Form form = new Form();
            form.Text = "练迹";
            form.Width = 360;
            form.Height = 180;
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.MaximizeBox = false;
            form.StartPosition = FormStartPosition.CenterScreen;
            form.BackColor = Color.FromArgb(14, 20, 31);
            form.ForeColor = Color.FromArgb(238, 242, 252);

            Label label = new Label();
            label.Text = "练迹正在本地运行（纯离线）\n关闭本窗口即停止服务。";
            label.AutoSize = false;
            label.Left = 20;
            label.Top = 20;
            label.Width = 310;
            label.Height = 48;
            form.Controls.Add(label);

            Button openBtn = new Button();
            openBtn.Text = "重新打开页面";
            openBtn.Left = 20;
            openBtn.Top = 82;
            openBtn.Width = 148;
            openBtn.Height = 36;
            openBtn.Click += delegate { OpenDefaultBrowser(url); };
            form.Controls.Add(openBtn);

            Button exitBtn = new Button();
            exitBtn.Text = "退出";
            exitBtn.Left = 180;
            exitBtn.Top = 82;
            exitBtn.Width = 148;
            exitBtn.Height = 36;
            exitBtn.Click += delegate { form.Close(); };
            form.Controls.Add(exitBtn);

            try { OpenDefaultBrowser(url); } catch { }
            Application.Run(form);
        }

        [STAThread]
        static int Main(string[] args)
        {
            try
            {
                InitRoutes();

                if (args != null && args.Length > 0 && args[0].StartsWith("--self-test=", StringComparison.Ordinal))
                {
                    string reportPath = args[0].Substring("--self-test=".Length);
                    return RunSelfTest(reportPath);
                }

                string url = string.Format("http://127.0.0.1:{0}/", DefaultPort);
                string browser = FindAppBrowser();

                bool createdNew;
                using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
                {
                    if (!createdNew)
                    {
                        if (browser != null)
                        {
                            LaunchBrowserApp(browser, url);
                        }
                        else
                        {
                            OpenDefaultBrowser(url);
                        }
                        return 0;
                    }

                    LocalServer server = null;
                    try
                    {
                        server = new LocalServer(DefaultPort);
                    }
                    catch (SocketException)
                    {
                        MessageBox.Show(
                            string.Format("本地端口 {0} 已被其他程序占用，请关闭占用程序后重试。", DefaultPort),
                            "练迹",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning
                        );
                        return 2;
                    }

                    using (server)
                    {
                        if (browser != null)
                        {
                            Process proc = LaunchBrowserApp(browser, url);
                            if (proc != null)
                            {
                                proc.WaitForExit();
                            }
                        }
                        else
                        {
                            ShowFallbackWindow(url);
                        }
                    }
                }
                return 0;
            }
            catch (Exception ex)
            {
                if (args != null && args.Length > 0 && args[0].StartsWith("--self-test=", StringComparison.Ordinal))
                {
                    string reportPath = args[0].Substring("--self-test=".Length);
                    try { File.WriteAllText(reportPath, "SELF_TEST_FAIL\r\n" + ex.ToString(), Encoding.UTF8); } catch { }
                    return 1;
                }

                MessageBox.Show("启动失败：" + ex.Message, "练迹", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }
        }
    }
}
