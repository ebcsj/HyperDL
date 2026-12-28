"use strict";

/**
 * HyperDL Chrome bridge.
 *
 * The extension deliberately has no content scripts and makes no network
 * requests. It hands links to the local HyperDL desktop app through native
 * messaging (with hyperdl:// fallback for manual sends), and can optionally
 * intercept browser downloads via chrome.downloads.onCreated.
 */

importScripts("i18n.js");

const MENU_ID = "hyperdl-download-link";
const CONNECTIONS = ["auto", "1", "2", "4", "8", "16", "32", "64"];
const DEFAULT_SETTINGS = Object.freeze({
  connections: "auto",
  confirmInApp: true,
  hyperdlLanguage: "auto",
  autoTakeover: false,
  notifyOnTakeover: true,
});

function isHttpUrl(value) {
  if (typeof value !== "string" || value.length === 0) {
    return false;
  }

  try {
    const url = new URL(value);
    return url.protocol === "http:" || url.protocol === "https:";
  } catch {
    return false;
  }
}

function normalizeSettings(value) {
  const stored = value && typeof value === "object" ? value : {};
  return {
    connections: CONNECTIONS.includes(stored.connections)
      ? stored.connections
      : DEFAULT_SETTINGS.connections,
    confirmInApp:
      typeof stored.confirmInApp === "boolean"
        ? stored.confirmInApp
        : DEFAULT_SETTINGS.confirmInApp,
    hyperdlLanguage: ["auto", "en", "zh-TW"].includes(stored.hyperdlLanguage)
      ? stored.hyperdlLanguage
      : DEFAULT_SETTINGS.hyperdlLanguage,
    autoTakeover:
      typeof stored.autoTakeover === "boolean"
        ? stored.autoTakeover
        : DEFAULT_SETTINGS.autoTakeover,
    notifyOnTakeover:
      typeof stored.notifyOnTakeover === "boolean"
        ? stored.notifyOnTakeover
        : DEFAULT_SETTINGS.notifyOnTakeover,
  };
}

async function loadSettings() {
  try {
    const stored = await chrome.storage.sync.get(DEFAULT_SETTINGS);
    return normalizeSettings(stored);
  } catch (error) {
    console.warn("HyperDL: could not read settings, using defaults.", error);
    return { ...DEFAULT_SETTINGS };
  }
}

async function menuTitle() {
  const settings = await loadSettings();
  const language = self.hyperdlI18n.normalizeLanguage(settings.hyperdlLanguage);
  try {
    self.hyperdlI18n.messages = await self.hyperdlI18n.loadMessages(language);
  } catch (error) {
    console.warn("HyperDL: context menu falls back to English.", error);
    self.hyperdlI18n.messages = {};
  }
  return self.hyperdlI18n.t("menuTitle");
}

function buildProtocolUrl(url, settings) {
  const confirm = settings.confirmInApp ? "1" : "0";
  const encodedUrl = encodeURIComponent(url);
  const encodedConnections = encodeURIComponent(settings.connections);
  return `hyperdl://add?url=${encodedUrl}&connections=${encodedConnections}&confirm=${confirm}`;
}

function createContextMenu() {
  return menuTitle().then((title) =>
    new Promise((resolve) => {
      chrome.contextMenus.removeAll(() => {
        const removeError = chrome.runtime.lastError;
        if (removeError) {
          console.warn(
            "HyperDL: could not clear old context menus.",
            removeError.message
          );
        }

        chrome.contextMenus.create(
          {
            id: MENU_ID,
            title,
            contexts: ["link"],
          },
          () => {
            const createError = chrome.runtime.lastError;
            if (createError) {
              console.warn(
                "HyperDL: could not create the context menu.",
                createError.message
              );
            }
            resolve();
          }
        );
      });
    })
  );
}

// The worker can start and receive onInstalled/onStartup at the same time.
// Sharing a single task avoids removeAll/create calls racing each other.
let contextMenuTask = null;

function ensureContextMenu() {
  if (!contextMenuTask) {
    contextMenuTask = createContextMenu().finally(() => {
      contextMenuTask = null;
    });
  }
  return contextMenuTask;
}

async function ensureDefaultSettings() {
  try {
    const stored = await chrome.storage.sync.get(null);
    const patch = {};

    if (!CONNECTIONS.includes(stored.connections)) {
      patch.connections = DEFAULT_SETTINGS.connections;
    }
    if (typeof stored.confirmInApp !== "boolean") {
      patch.confirmInApp = DEFAULT_SETTINGS.confirmInApp;
    }
    if (!["auto", "en", "zh-TW"].includes(stored.hyperdlLanguage)) {
      patch.hyperdlLanguage = DEFAULT_SETTINGS.hyperdlLanguage;
    }
    if (typeof stored.autoTakeover !== "boolean") {
      patch.autoTakeover = DEFAULT_SETTINGS.autoTakeover;
    }
    if (typeof stored.notifyOnTakeover !== "boolean") {
      patch.notifyOnTakeover = DEFAULT_SETTINGS.notifyOnTakeover;
    }
    if (Object.keys(patch).length > 0) {
      await chrome.storage.sync.set(patch);
    }
  } catch (error) {
    console.warn("HyperDL: could not initialize settings.", error);
  }
}

/**
 * Try native messaging first (no external-protocol prompt, works even when
 * no tab is available). Returns true when the app accepted the download.
 */
async function sendViaNativeMessaging(url, settings, suggestedFilename) {
  if (!chrome.runtime.sendNativeMessage) {
    return false;
  }

  const payload = {
    type: "add",
    url: url,
    connections: settings.connections === "auto" ? 0 : Number(settings.connections),
    confirm: settings.confirmInApp ? 1 : 0,
  };
  if (typeof suggestedFilename === "string" && suggestedFilename.trim().length > 0) {
    payload.filename = suggestedFilename.trim();
  }

  try {
    const response = await chrome.runtime.sendNativeMessage(
      "com.ebcsj.hyperdl",
      payload
    );
    return Boolean(response && response.ok);
  } catch (error) {
    console.warn(
      "HyperDL: native messaging unavailable.",
      error
    );
    return false;
  }
}

function extractBasename(filePath) {
  if (typeof filePath !== "string" || filePath.trim().length === 0) {
    return "";
  }

  const parts = filePath.split(/[\\/]/);
  const last = parts[parts.length - 1] || "";
  return last.trim();
}

async function showTakeoverNotification(settings, filename, targetUrl) {
  if (!chrome.notifications || typeof chrome.notifications.create !== "function") {
    return;
  }

  const language = self.hyperdlI18n.normalizeLanguage(settings.hyperdlLanguage);
  try {
    self.hyperdlI18n.messages = await self.hyperdlI18n.loadMessages(language);
  } catch {
    self.hyperdlI18n.messages = {};
  }

  let displayName = filename;
  if (!displayName) {
    try {
      const parsed = new URL(targetUrl);
      displayName = extractBasename(decodeURIComponent(parsed.pathname)) || parsed.hostname;
    } catch {
      displayName = "";
    }
  }

  const title = self.hyperdlI18n.t("takeoverNotifyTitle");
  const message = displayName
    ? self.hyperdlI18n.format("takeoverNotifyMessage", displayName)
    : self.hyperdlI18n.t("takeoverNotifyMessageGeneric");

  try {
    await chrome.notifications.create({
      type: "basic",
      iconUrl: chrome.runtime.getURL("icons/icon128.png"),
      title,
      message,
    });
  } catch (error) {
    console.warn("HyperDL: could not show takeover notification.", error);
  }
}

/**
 * Auto-takeover browser downloads safely via native messaging only.
 * Never falls back to hyperdl:// (to avoid OS protocol prompts/new tabs on
 * every download). Any failure resumes the Chrome download cleanly.
 */
async function handleAutoTakeover(item) {
  if (!item || typeof item.id !== "number") {
    return;
  }
  if (item.byExtensionId && item.byExtensionId === chrome.runtime.id) {
    return;
  }

  const settings = await loadSettings();
  if (!settings.autoTakeover) {
    return;
  }

  const targetUrl = isHttpUrl(item.finalUrl) ? item.finalUrl : item.url;
  if (!isHttpUrl(targetUrl)) {
    return;
  }
  if (item.state !== "in_progress") {
    return;
  }

  try {
    await chrome.downloads.pause(item.id);
  } catch (error) {
    console.warn("HyperDL: could not pause Chrome download, continuing.", error);
  }

  const suggestedFilename = extractBasename(item.filename);
  const accepted = await sendViaNativeMessaging(
    targetUrl,
    settings,
    suggestedFilename || undefined
  );

  if (accepted) {
    try {
      await chrome.downloads.cancel(item.id);
    } catch (error) {
      console.warn("HyperDL: could not cancel Chrome download.", error);
    }
    if (settings.notifyOnTakeover) {
      await showTakeoverNotification(settings, suggestedFilename, targetUrl);
    }
    return;
  }

  try {
    await chrome.downloads.resume(item.id);
  } catch (error) {
    console.warn("HyperDL: could not resume Chrome download.", error);
  }
}

/**
 * Hand the hyperdl:// URL to the operating system. A background service worker
 * has no DOM, so an <a>.click() fallback (as used by popup.js) is unavailable;
 * opening a tab with the protocol URL is the supported way to do this here.
 */
async function openHyperDL(url) {
  try {
    await chrome.tabs.create({ url });
  } catch (error) {
    console.warn("HyperDL: could not launch protocol handler.", error);
  }
}

async function handleLinkClick(info, tab) {
  if (info.menuItemId !== MENU_ID) {
    return;
  }

  const linkUrl = typeof info.linkUrl === "string" ? info.linkUrl : "";
  if (!isHttpUrl(linkUrl)) {
    console.warn("HyperDL: ignored a non-HTTP(S) link.");
    return;
  }

  const settings = await loadSettings();
  if (await sendViaNativeMessaging(linkUrl, settings)) {
    return;
  }

  const protocolUrl = buildProtocolUrl(linkUrl, settings);
  await openHyperDL(protocolUrl);
}

chrome.runtime.onInstalled.addListener((details) => {
  void ensureContextMenu();
  if (details.reason === "install") {
    void ensureDefaultSettings();
  }
});

chrome.runtime.onStartup.addListener(() => {
  void ensureContextMenu();
});

chrome.contextMenus.onClicked.addListener((info, tab) => {
  void handleLinkClick(info, tab);
});

if (chrome.downloads && chrome.downloads.onCreated) {
  chrome.downloads.onCreated.addListener((item) => {
    void handleAutoTakeover(item);
  });
}

// Recreate the menu whenever the service worker starts. Menus persist across
// worker shutdowns, but rebuilding keeps the item available after a reload.
void ensureContextMenu();

// Re-translate the context menu when the user picks a different language.
chrome.storage.onChanged.addListener((changes, area) => {
  if (area === "sync" && changes.hyperdlLanguage) {
    void ensureContextMenu();
  }
});
