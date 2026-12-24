IranTest 10 for Windows

Extract the entire ZIP into a new writable folder and run IranTest10.exe. No installation or desktop shortcut is required. The Windows build uses .NET Framework 4.8 and the system curl.exe. Website checks require a compatible Chromium browser.

Scan modes
Smart scan tests saved proxies first, followed by fresh entries. Duplicate protocol, IP and port combinations are checked once. History only skips public lists. Fresh only checks the new lists. All three update history. Refresh lists by itself does not test proxies or clear history. A single proxy overrides the scan mode. Trusted-only website checks are excluded from shared history.

Upgrade and backup
Place IranTest10.exe beside the existing IranTest9-Data folder before first use. V10 reads history.tsv if its own history does not exist. You can also use History > Import and choose the previous history.tsv. Existing records take priority. Legacy speed starts from the last successful speed because v9 did not keep an average. Use Export to back up your statistics. Keep backups private.

History
Download and Website have separate pass rates, average speed or render time and failure streaks. New proxies enter history on the first pass, including manual Looks ready. A manual decision replaces the original assessment for that scan. Shared history stores no destination URLs or domain preferences. Optional saved reference layouts and browser profiles are separate.
Priority considers past performance, recency, success rate and consecutive failures. Status reflects the selected mode. Live counts show overlap between saved and fresh lists, saved proxies that passed, new successes, retries and removals. See Sources for overlaps among providers.
Saved proxies with at least 50% success and fewer than three consecutive failures in an active mode get one extra try on timeout. A retry counts as part of the same test. Cancelled checks do not count.
Three consecutive failures lower priority. Settings lets you choose 1 to 30 consecutive failures before a mode becomes inactive, default 5. Success resets that mode. The app removes a proxy when every mode in which it has ever passed is inactive. A site restriction or incompatible file can also cause a failed check. Removal is local. A fresh listing can qualify again.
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
Preferences, proxy history, saved reference layouts and interactive profiles are in IranTest10-Data beside the executable. V10 imports only compatible proxy statistics from v9. Browser profiles can contain browsing history and cookies. Temporary headless profiles use Windows Temp and are removed on a best-effort basis. Settings > Reset personal data prompts before clearing this copy's stored data. Close its external browser windows first. Reset does not clear the system clipboard or earlier versions. Share the original ZIP only. The package contains no personal history or settings.

Compilation using the classic .NET Framework compiler
csc.exe /target:winexe /r:System.Management.dll /r:System.Web.Extensions.dll /out:IranTest10.exe IranTest10.cs



