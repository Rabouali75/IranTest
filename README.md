# IranTest 9.1

**[Download IranTest9.zip for Windows](https://github.com/Rabouali75/IranTest/releases/latest/download/IranTest9.zip)** · [Release notes](https://github.com/Rabouali75/IranTest/releases/latest)

Extract the ZIP into a writable folder and run `IranTest9.exe`. No installer or compiler is needed. The **Code > Download ZIP** menu contains source files only.

IranTest is a portable Windows app for checking whether a public HTTPS page or download works through a proxy listed in Iran. A server can return HTTP 200 and still show a location restriction in Persian. IranTest renders the page, checks its visible content and lets you review a screenshot before opening a browser.

> **Use public links only.** A full scan requests the same URL through many third-party proxies. Never use public proxies for banking, sign-ins, private files or links containing access tokens. Keep certificate checks enabled. Use only services and proxies you have permission to use.

## Quick start

You need Windows with .NET Framework 4.8 and `curl.exe`. Website mode also needs a compatible Chromium browser.

1. Choose **Website** or **Download**.
2. In **Website**, type a domain such as `example.com` or `www.example.com/news`. IranTest 9.1 adds `https://` when you start the scan and keeps the hostname and path you entered. Full HTTPS URLs work too. In **Download**, paste the complete direct HTTPS file link.
3. Enter a proxy such as `socks5://IP:port` to test one endpoint. Leave that field blank to use fresh listings and previously successful download proxies. Select **Start scan**.

The app reads HTTP, HTTPS, SOCKS4 and SOCKS5 listings from ProxySpace, ProxyHub, Proxy5, Proxifly and Litport. **Sources** shows import counts, duplicate entries and errors. Listings can be stale. The optional exit-country check contacts Cloudflare.

## Website checks

IranTest first checks connectivity, then sends promising results to isolated, windowless browser sessions. It checks Persian and English restriction notices, loading indicators, visible controls and resource errors.

| Result | What to check |
| --- | --- |
| Looks ready | Visible content loaded. Interactive features may still fail. |
| Partial | The page appears unfinished or has little usable content. |
| Restricted | The page displayed a restriction notice or returned an HTTP refusal. The cause may be unrelated to geography. |
| Review | The result is ambiguous. Check the preview and destination host. |
| Failed | The connection or browser check failed. See Details. |

Double-click a row to inspect the screenshot and adjust the assessment. **Save reference** records a layout summary for later comparisons. **Read live page** lets you scroll one retained preview. **Open** starts a separate browser connection, which can fail if the proxy has gone offline. Close the interactive window before switching proxies.

| Preset | Connection checks | Browser checks |
| --- | ---: | ---: |
| Eco | 2 | 1 |
| Balanced (default) | 6 | 2 |
| Fast | 10 | 3 |
| Custom | 1–10 | 1–3 |

Start with Balanced. Use Eco on a slower PC. Pause lets active checks finish. The scan has no success cutoff.

In **Settings**, Auto tries the Windows HTTPS browser when recognized. IranTest looks for Edge, Chrome, Brave, Chromium, Vivaldi and Opera. Compatibility varies by build. Use **Check compatibility** to render a local test page. You can select different preview and interactive browsers or choose a trusted executable for the current session.

## Download checks

Four workers request a 256 KiB sample. Each eligible response immediately triggers a normal GET capped at 10 MiB. IranTest compares the first 64 KiB when available and checks reported sizes. Smaller complete files can pass. Samples are discarded. **Copy all working** copies the passing proxies in speed order.

A successful sample cannot establish full-file integrity, future availability or the speed of a long transfer.

## Data and sharing

Preferences, proxy history, reference layouts and interactive browser profiles live in `IranTest9-Data` beside the executable. Profiles can contain cookies and history. Temporary browser profiles use Windows Temp with best-effort cleanup. Close interactive windows before using **Settings > Reset personal data**. Share the original release ZIP and keep your data folder private.

## Build from source (optional)

Choose **Code > Download ZIP**, extract the source and run `build.cmd` in that folder with the .NET Framework 4.8 C# compiler installed. This creates `IranTest9.exe` locally.

## Local checks

**Local test** uses synthetic pages to check rendering, Persian restriction detection and preview isolation. It does not test a live website or authenticate to any account. The application leaves Windows proxy settings unchanged.

