# HyperDL Chrome Extension Privacy Policy

Effective date: December 4, 2026

This privacy policy applies to the HyperDL Download Bridge browser extension.

## Summary

The extension does not collect, sell, or transmit personal data. It has no
analytics, telemetry, advertising, or remote servers. It sends a URL to the
locally installed HyperDL desktop application only when you explicitly choose
to download it, or when you have explicitly enabled **Auto-takeover browser
downloads**.

## What the extension accesses

- **Current tab URL** - Read only when you open the extension popup, so it can
  be shown to you and sent to HyperDL at your request.
- **Link URL** - Read only for the link you right-click when you choose
  **Download with HyperDL**.
- **Intercepted download URL and filename (opt-in)** - When you enable
  **Auto-takeover browser downloads**, the extension reads the URL and
  suggested filename of newly created HTTP/HTTPS downloads in Chrome so it can
  hand them directly to the local HyperDL app via native messaging.
- **Settings** - The default connection count, confirmation preference,
  language, and auto-takeover preferences are stored with `chrome.storage.sync`.

The extension does not read page content, form fields, cookies, passwords,
browsing history, bookmarks, or files on your computer. It does not inject
content scripts.

## How URLs are used

When you click **Download with HyperDL**, use the link context menu, or trigger
an HTTP/HTTPS download while **Auto-takeover browser downloads** is enabled, the
extension sends the link (and, for auto-takeover, the optional suggested
basename) to the locally installed HyperDL app. For manual sends, it first tries
Chrome/Edge native messaging (`com.ebcsj.hyperdl`), which delivers a small JSON
message containing the URL and the chosen connection settings directly to that
local app, and falls back to a local `hyperdl://add` URL if native messaging is
unavailable. Auto-takeover uses native messaging only and resumes Chrome's
download if HyperDL is unavailable. In all cases the URL goes only to the
HyperDL app on your computer. The developer of the extension does not receive
it.

The extension keeps a short **local** list of the last five links you sent so
the popup can show "Recent sends". That list is stored only with
`chrome.storage.local` on this computer, is never synchronized, and is never
sent anywhere; you can erase it at any time with the **Clear** button in the
popup. Apart from that list, the extension stores only the settings described
above.

## Data collection and sharing

- No personal data is collected by the extension.
- No data is sold or shared with third parties.
- No analytics, crash reporting, tracking pixels, or advertising SDKs are used.
- No remote code is loaded. All code is packaged in the extension.

## Chrome sync

Settings stored with `chrome.storage.sync` may be synchronized across devices
by your browser vendor if you are signed in and have sync enabled. That
synchronization is controlled by your browser account settings, not by the
extension. The developer does not have access to it.

## Permissions

- `contextMenus` - Adds the "Download with HyperDL" link context menu.
- `activeTab` - Allows the popup to read the current tab URL after you open it.
- `nativeMessaging` - Sends the link to the local HyperDL native host when registered.
- `storage` - Saves the extension settings and the local recent-sends list.
- `downloads` - Used only when **Auto-takeover browser downloads** is enabled,
  to pause, hand off via native messaging, and cancel (or resume on failure)
  HTTP/HTTPS downloads started in Chrome.
- `notifications` - Shows an optional local desktop notification confirming
  that HyperDL took over an intercepted download.

No host permissions or content-script access are requested.

## Security

The extension never sends non-HTTP(S) URLs. The HyperDL desktop app is expected
to validate the URL again and show its own confirmation dialog by default. You
can review the extension source in the HyperDL repository under `extension/`.

## Children's privacy

The extension does not collect data from anyone, including children.

## Changes to this policy

If a future version changes how data is handled, this policy will be updated
before the change is released. Material changes will be documented in the
extension README.

## Contact

For questions or security reports, use the HyperDL project's issue tracker or
security policy.
