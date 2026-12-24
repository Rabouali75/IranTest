IranTest 10.4 for Windows

Upgrade from 10.0 through 10.3
Close the older application. Extract into a new writable folder and use History > Import to select the old IranTest10-Data\history.tsv, or replace the four program files beside your existing IranTest10-Data folder to keep settings and history. The executable is still named IranTest10.exe. The title bar shows 10.4.

Changes in 10.4
Switch between Download and Website to see the saved proxies for that mode. Each mode ranks, retries and removes its own entries. A successful 256 KiB range check alone cannot qualify a download. The normal GET must also pass the content and size checks for 10 MiB or a complete smaller file.
Both histories remain in history.tsv for compatibility. Existing results appear in their respective modes automatically. Remove, Clear all, Import and Export apply only to the selected mode. Export separately in each mode to back up both histories. Reset personal data still resets both.
Smart scan can rediscover an endpoint in the public lists even if it is only saved in the other mode. History only never adds public listings.
The download ETA estimates scan time from completed proxy checks and elapsed time. It starts after list collection and updates every second. Slow GETs, retries and timeouts can change the estimate.

Automatic sources
Smart scan, Fresh only and Refresh lists now include 19 feeds from 10 providers. No keys or sign-in are required. The new sources use public files hosted on GitHub. All five depend on access to raw.githubusercontent.com. A failed feed leaves the others running. Smart scan can use a previous list for up to 24 hours.

Databay provides separate Iran HTTP, SOCKS4 and SOCKS5 lists. ProxyScrape provides an Iran list with protocols. Hproxy and Monosans provide global JSON lists filtered locally by country code IR. Free Proxy Health provides Iran JSON. The app skips rows in that feed with a specific threat flag, accepting absent, unknown or none. This filter applies only to that feed. Another provider can independently list the same endpoint. No public proxy is guaranteed safe.
For Hproxy and Free Proxy Health, HTTPS capability is interpreted as HTTP CONNECT. Every candidate still needs testing. Sources are refreshed in parallel and results are merged before testing.

Exclusive counts protocol/IP/port combinations listed by just one provider in the current import. Exclusive passes counts those that passed your target check. Multiple rows from one provider can show the same exclusive entry. Do not add rows together. Saved history and manual file imports do not compete for exclusivity. Missing or cached feeds can change these counts.

Provider references
https://github.com/databay-labs/free-proxy-list
https://github.com/hproxy-com/free-proxy-list
https://github.com/xyzs996/free-proxy-health-list
https://github.com/monosans/proxy-list
https://github.com/ProxyScrape/free-proxy-list

Source refresh
In Sources, choose a feed and click Refresh selected to import that list alone. This updates the list for future use. The previous scan keeps its original results. Refresh lists updates all sources.

Smart scan can supplement an incomplete or unavailable feed with its saved entries for up to 24 hours. The report shows cached additions and cache age. Cached entries still need testing. Fresh only skips this fallback. The per-source files in IranTest10-Data are separate from successful proxy history. Keep that folder private.

Proxy5 uses a temporary browser profile when a compatible browser is available. It reads the public table and uses Load More. If a 403 page title indicates a security challenge, automatic import stops for that source. Other sources continue. If access is denied, use Open Proxy5 exports to visit the provider and import a public export if available. ProxyHub now recognizes numbered next-page arrows.

Sources and results
Use Refresh lists to check imports. Start a Smart scan or Fresh only scan to see actual success rates under Sources. History only and single proxy scans are reported separately. A dash means no tests have finished for that row. Shared entries are tested once plus an eligible retry, but each source listing an entry gets credit. Manual website reviews update the totals. Copy report copies counts and statuses without your target link.

ProxyHub uses the combined list plus separate HTTP, HTTPS, SOCKS4 and SOCKS5 pages. For successful responses with dynamic tables or missing rows the app can use an installed Chromium browser with a temporary profile. It follows visible Next or Load more controls, with a 20-page limit and timeout. Source pages use your normal network connection. A provider may advertise more entries than are readable or unique. An OK status means no import issue was detected, not that every entry works.

A 403 means the provider refused access. A 404 means the page was not found. Neither means the proxies were tested. For Proxy5, try https://proxy5.net/free-proxy/iran in your own browser. If the provider offers an export, save the Iran list. In Sources choose Import proxy list and select a public JSON, CSV or TXT file under 3 MB. Use Auto for protocol-tagged rows or select the known protocol for bare IP:port lines. Only recognized public IPv4 rows are imported. The imported list joins Smart and Fresh scans for this session. Clear import removes it from future scans. History is managed separately.

Extract the entire ZIP into a new writable folder and run IranTest10.exe. No installation or desktop shortcut is required. The Windows build uses .NET Framework 4.8 and the system curl.exe. Website checks require a compatible Chromium browser.

Scan modes
Smart scan tests saved proxies first, followed by fresh entries. Duplicate protocol, IP and port combinations are checked once. History only skips public lists. Fresh only checks the new lists. All three update history. Refresh lists by itself does not test proxies or clear history. A single proxy overrides the scan mode. Trusted-only website checks are excluded from website history.

Upgrade and backup
Place IranTest10.exe beside the existing IranTest9-Data folder before first use. V10 reads history.tsv if its own history does not exist. You can also use History > Import and choose the previous history.tsv. Existing records take priority. Legacy speed starts from the last successful speed because v9 did not keep an average. Use Export to back up your statistics. Keep backups private.

History
Download and Website have separate pass rates, average speed or render time and failure streaks. New proxies enter history on the first pass, including manual Looks ready. A manual decision replaces the original assessment for that scan. The local file stores no destination URLs or domain preferences. Optional saved reference layouts and browser profiles are separate.
Priority considers past performance, recency, success rate and consecutive failures. Status reflects the selected mode. Live counts show overlap between saved and fresh lists, saved proxies that passed, new successes, retries and removals. See Sources for overlaps among providers.
Saved proxies with at least 50% success and fewer than three consecutive failures in the selected mode get one extra try on timeout. A retry counts as part of the same test. Cancelled checks do not count.
Three consecutive failures lower priority. Settings lets you choose 1 to 30 consecutive failures before a mode becomes inactive, default 5. Success resets that mode. The app removes the entry only from the mode that reached the threshold. A site restriction or incompatible file can also cause a failed check. Removal is local. A fresh listing can qualify again.
Enter a target first, then use History > Retest to check one row. Remove and Clear all affect saved history only.

Website mode
Enter a domain such as example.com, www.example.com or example.com/news. Website mode adds https:// automatically when missing. Full HTTPS addresses also work. Leave the proxy field empty to use the selected scan mode or supply one proxy URL. Never submit credentials, signed links or private information through public proxies. Use your bank's supported access method for banking.

The two numbers on each preset mean simultaneous lightweight requests and simultaneous browser checks. These limits apply to website mode.
Eco           2 / 1
Balanced      6 / 2   default
Fast         10 / 3
Custom        1 to 10 / 1 to 3
The scan time estimate appears after a few results. Slow servers, timeouts, site limits and PC resources affect it. Pause allows active checks to finish. Resume continues with remaining entries. Stop ends the scan without an artificial success limit.

Browser settings
Auto tries a recognized Windows HTTPS browser first when Windows exposes it, then other detected candidates. Detection checks standard locations and Windows registrations for Edge, Chrome, Brave, Chromium, Vivaldi and Opera. Support depends on the installed build. Settings > Browse lets you select a trusted browser executable for this session only. Avoid selecting installers or untrusted programs. Check compatibility renders a local sample page and checks the screenshot. It cannot verify the proxy, destination or interactive launch. An explicitly selected browser that fails its checks does not silently switch to another. In Auto mode, the active preview and interactive browsers appear below the results when the scan begins.

By default the same browser program is used for testing and interactive browsing with separate profiles. Uncheck the matching browser option in Settings to use another preview browser. Each automatic preview uses its own temporary, windowless profile and local diagnostics connection. Up to one read-only page is retained in addition to the active render slots. Embedded preview and interactive browsing do not share cookies. Interactive browsing reconnects to the site. V10 tries to focus a window you already opened within the same run. Close that window before changing proxies. The optional country lookup uses Cloudflare.

Preview shows a screenshot. Double-click a row to review the classification. Read live page allows scrolling the retained page. This page closes with the scan or app. Open launches a separate window. A working snapshot does not guarantee a later connection or a functioning login. The Local test uses synthetic pages.

Download mode
Paste the complete direct HTTPS file link. The four download workers still check the initial sample and immediately request up to 10 MiB for eligible files. Copy all working copies successful entries.

Portable use and privacy
Preferences, source caches, proxy history, saved reference layouts and interactive profiles are in IranTest10-Data beside the executable. V10 imports only compatible proxy statistics from v9. Browser profiles can contain browsing history and cookies. Temporary headless profiles use Windows Temp and are removed on a best-effort basis. Settings > Reset personal data prompts before clearing this copy's stored data. Close its external browser windows first. Reset does not clear the system clipboard or earlier versions. Share the original ZIP only. The package contains no personal history or settings.

Compilation using the classic .NET Framework compiler
csc.exe /target:winexe /r:System.Management.dll /r:System.Web.Extensions.dll /out:IranTest10.exe IranTest10.cs




