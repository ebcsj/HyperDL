# HyperDL Chrome Extension

This guide explains how to download and load the HyperDL Chrome extension for
browser integration with the HyperDL app.

Extension version: **1.4.3**.

## Download

1. Download `HyperDL-Chrome.zip` from the official GitHub Release assets, or use `artifacts/extension/HyperDL-Chrome.zip` from the source package.
2. Extract the ZIP file to a local folder (keep this folder after loading the extension).

## Load in Chrome (Developer Mode)

1. Open Chrome and go to `chrome://extensions/`.
2. Enable **Developer mode** in the top-right corner.
3. Click **Load unpacked**.
4. Select the extracted folder containing the extension files (`manifest.json` must be present).
5. The HyperDL extension will appear in the extensions list.

## Usage

1. Make sure HyperDL is installed and running.
2. Click the HyperDL extension icon to send supported download links to HyperDL.
3. If native messaging is configured, the extension sends the link directly
   through the local native host. Otherwise it falls back to the `hyperdl://`
   protocol and Windows may ask for confirmation.
4. Confirm the download in HyperDL if the app asks for confirmation.

## Native messaging setup (recommended)

1. Open the extension's options page and copy the **Extension ID**.
2. In HyperDL Settings, enable **Native messaging**, paste the ID, and save.
3. Reload the extension on `chrome://extensions`.
4. The popup and link context menu try native messaging first and automatically
   fall back to `hyperdl://` when the host is unavailable.

The app still enforces its own “confirm downloads opened by the browser
extension” setting.

## Notes

- This extension is not published to the Chrome Web Store. It must be loaded in Developer mode.
- The extension works with Chrome, Chromium-based browsers, and Microsoft Edge (use `edge://extensions/` with Developer mode). HyperDL registers native messaging for Chrome and Edge.
- HyperDL must be installed for native messaging and for the `hyperdl://` fallback.
- If updates are released, download the new ZIP and replace the extension folder, then click **Reload** on `chrome://extensions/`.
- SHA-256 checksums for release assets are published in `SHA256SUMS.txt`.
