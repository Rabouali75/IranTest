# IranTest 10.4

**[Download IranTest10.zip for Windows](https://github.com/Rabouali75/IranTest/releases/download/v10.4/IranTest10.zip)** · [Release notes](https://github.com/Rabouali75/IranTest/releases/tag/v10.4)

Extract the ZIP into a writable folder and run `IranTest10.exe`. No installer or compiler is needed. The **Code > Download ZIP** menu contains source files only.

IranTest is a portable Windows app for checking whether a public HTTPS page or download works through a proxy listed in Iran. A server can return HTTP 200 and still show a location restriction in Persian. IranTest renders the page, checks its visible content and lets you review a screenshot before opening a browser.

> **Use public links only.** A full scan requests the same URL through many third-party proxies. Never use public proxies for banking, sign-ins, private files or links containing access tokens. Keep certificate checks enabled. Use only services and proxies you have permission to use.

[Previous Windows release (v10.3)](https://github.com/Rabouali75/IranTest/releases/tag/v10.3)

## Quick start

You need Windows with .NET Framework 4.8 and `curl.exe`. Website mode also needs a compatible Chromium browser.

1. Choose **Website** or **Download**.
2. In **Website**, type a domain such as `example.com` or `www.example.com/news`. IranTest 10 adds `https://` when you start the scan and keeps the hostname and path you entered. Full HTTPS URLs work too. In **Download**, paste the complete direct HTTPS file link.
3. Enter a proxy such as `socks5://IP:port` to test one endpoint. Leave that field blank to use the selected scan mode. Select **Start scan**.

The app reads HTTP, HTTPS, SOCKS4 and SOCKS5 listings from ProxySpace, ProxyHub, Proxy5, Proxifly and Litport. **Sources** shows import counts, duplicate entries and errors. Listings can be stale. The optional exit-country check contacts Cloudflare.

## Automatic sources

Starting with 10.3, both Website and Download can read 19 feeds from 10 providers. The five additions are [Databay](https://github.com/databay-labs/free-proxy-list), [Hproxy](https://github.com/hproxy-com/free-proxy-list), [Free Proxy Health](https://github.com/xyzs996/free-proxy-health-list), [Monosans](https://github.com/monosans/proxy-list) and [ProxyScrape](https://github.com/ProxyScrape/free-proxy-list). These feeds require access to `raw.githubusercontent.com`. No signup or API key is needed. IranTest filters global lists to Iran locally and skips entries flagged as threats in the Free Proxy Health feed. Other feeds can still list those endpoints.

**Exclusive** counts protocol, IP and port combinations listed by only one provider in the current import. **Exclusive passes** counts how many of those passed your test. Multiple rows from one provider can overlap. History and manual imports are excluded from this comparison.

- **Sources → Refresh selected** updates one provider without repeating the full import. Run a new scan to test the updated list.
- ProxyHub follows numbered next-page arrows. The report shows pages read, entries, completed tests and passes per source. A proxy listed by several providers counts toward each provider's results but is tested once, plus any eligible retry.
- **Smart scan** can fill gaps from a source's last usable list for up to 24 hours. The report labels cached additions. **Fresh only** skips this fallback.
- Proxy5 can require browser verification. IranTest stops that import and continues with the remaining providers. If needed, use **Open Proxy5 exports** and **Import proxy list** for an optional public Iran JSON, CSV or TXT export. The file stays in the current session. Successful proxies can enter history.

**Upgrading from an earlier 10.x release** — Close IranTest and extract the release ZIP beside your existing `IranTest10-Data` folder. Replace the program files to retain your history and settings.

## Separate histories in 10.4

Switch between **Website** and **Download** to see the corresponding history. Each mode selects, ranks, retries and removes its own saved proxies. A proxy needs a successful normal GET to join Download history. Passing the range check alone is insufficient.

Both histories use the existing `history.tsv` file. Older results appear automatically in the modes where they passed. Import, export, remove and clear affect only the selected mode. Export each mode separately to back up both. **Reset personal data** clears both histories.

## Scan modes

| Mode | What gets checked |
| --- | --- |
| Smart scan (default) | Saved proxies for the selected mode first, then current lists and eligible cached additions. Overlaps are checked once. |
| History only | Saved proxies for this mode without fetching public lists. |
| Fresh only | Current public lists, including any saved proxies still listed. |

**Refresh lists** leaves saved history intact. Open **History** to copy, retest, remove, import or export entries. Enter a target in the main window before retesting. Keep exported files private.

IranTest tracks download and website results separately. The selected mode determines priority using past success, speed and recency. A manual website assessment replaces the automatic result for that scan. A timeout on a reliable saved proxy gets one extra try. Both attempts count as a single result.

The default cleanup threshold is five consecutive failures, adjustable from 1 to 30 in **Settings**. A pass resets the streak for that mode. Reaching the threshold removes the entry only from the affected mode. Fresh lists can bring it back.

**Upgrading from v9.1** — Place the executable next to your existing `IranTest9-Data` folder before first use, or use **History > Import** to select its `history.tsv`. The app imports successful proxy records and leaves the original file alone.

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

The scan time estimate updates every second after list collection. It uses elapsed time and completed checks, so slow transfers and retries can change the estimate.

Four workers request a 256 KiB sample. Each eligible response immediately triggers a normal GET capped at 10 MiB. IranTest compares the first 64 KiB when available and checks reported sizes. Smaller complete files can pass. Samples are discarded. **Copy all working** copies the passing proxies in speed order.

A successful sample cannot establish full-file integrity, future availability or the speed of a long transfer.

## Data and sharing

**Browser info** shows browsers detected on the computer running the app. A new copy in a clean folder starts with empty history. Proxy history stores endpoints and performance statistics without target URLs or website preferences. Trusted-only website checks stay out of Website history.

Preferences, source caches, proxy history, reference layouts and interactive browser profiles live in `IranTest10-Data` beside the executable. Profiles can contain cookies and history. Temporary browser profiles use Windows Temp with best-effort cleanup. Close interactive windows before using **Settings > Reset personal data**. Share the original release ZIP and keep your data folder private.

## Build from source (optional)

Choose **Code > Download ZIP**, extract the source and run `build.cmd` in that folder with the .NET Framework 4.8 C# compiler installed. This creates `IranTest10.exe` locally.

## Local checks

**Local test** uses synthetic pages to check rendering, Persian restriction detection and preview isolation. It does not test a live website or authenticate to any account. The application leaves Windows proxy settings unchanged.


