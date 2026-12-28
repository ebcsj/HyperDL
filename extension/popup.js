"use strict";

const CONNECTIONS = ["auto", "1", "2", "4", "8", "16", "32", "64"];
const DEFAULT_SETTINGS = Object.freeze({
  connections: "auto",
  confirmInApp: true,
  autoTakeover: false,
});
const RECENT_SENDS_LIMIT = 5;

// Common direct-download extensions. This is only used to decide whether to
// show an advisory warning; non-matching URLs can still be sent.
const DIRECT_EXTENSIONS = new Set([
  "7z", "ace", "apk", "avi", "bin", "bz2", "cab", "csv", "deb", "dmg", "doc",
  "docx", "epub", "exe", "flac", "gif", "gz", "img", "iso", "jar", "jpeg",
  "jpg", "m4a", "m4v", "mkv", "mov", "mp3", "mp4", "mpeg", "mpg", "msi", "odt",
  "ogg", "pdf", "png", "ppt", "pptx", "rar", "rpm", "tar", "tgz", "tif",
  "tiff", "torrent", "txt", "wav", "webm", "webp", "wim", "xls", "xlsx", "xz",
  "zip", "zst",
]);

let confirmInApp = DEFAULT_SETTINGS.confirmInApp;

const elements = {
  form: document.getElementById("download-form"),
  url: document.getElementById("tab-url"),
  notice: document.getElementById("url-notice"),
  connections: document.getElementById("connections"),
  autoTakeover: document.getElementById("auto-takeover"),
  send: document.getElementById("send"),
  status: document.getElementById("status"),
  version: document.getElementById("version"),
  options: document.getElementById("open-options"),
  connection: document.getElementById("connection"),
  connectionDot: document.getElementById("connection-dot"),
  connectionText: document.getElementById("connection-text"),
  recentSection: document.getElementById("recent-section"),
  recentList: document.getElementById("recent-list"),
  recentEmpty: document.getElementById("recent-empty"),
  clearRecent: document.getElementById("clear-recent"),
};

function t(key, ...args) {
  return args.length > 0
    ? self.hyperdlI18n.format(key, ...args)
    : self.hyperdlI18n.t(key);
}

function parseHttpUrl(value) {
  if (typeof value !== "string" || value.length === 0) {
    return null;
  }

  try {
    const url = new URL(value);
    if (url.protocol !== "http:" && url.protocol !== "https:") {
      return null;
    }
    return url;
  } catch {
    return null;
  }
}

function isDirectFileUrl(value) {
  const url = parseHttpUrl(value);
  if (!url) {
    return false;
  }

  const lastSegment = url.pathname.split("/").pop() || "";
  const match = /\.([a-z0-9]{1,8})$/i.exec(lastSegment);
  return Boolean(match && DIRECT_EXTENSIONS.has(match[1].toLowerCase()));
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
      : "auto",
    autoTakeover:
      typeof stored.autoTakeover === "boolean"
        ? stored.autoTakeover
        : DEFAULT_SETTINGS.autoTakeover,
  };
}

async function getSettings() {
  try {
    const stored = await chrome.storage.sync.get(DEFAULT_SETTINGS);
    return normalizeSettings(stored);
  } catch (error) {
    console.warn("HyperDL: could not read settings, using defaults.", error);
    return { ...DEFAULT_SETTINGS };
  }
}

async function getActiveTab() {
  try {
    const tabs = await chrome.tabs.query({ active: true, currentWindow: true });
    return tabs && tabs.length > 0 ? tabs[0] : null;
  } catch (error) {
    console.warn("HyperDL: could not read the active tab.", error);
    return null;
  }
}

function populateConnections() {
  for (const value of CONNECTIONS) {
    const option = document.createElement("option");
    option.value = value;
    option.textContent = value === "auto" ? t("auto") : value;
    elements.connections.appendChild(option);
  }
}

function showNotice(message, kind) {
  elements.notice.textContent = message;
  elements.notice.className = `notice ${kind}`;
  elements.notice.hidden = false;
}

function hideNotice() {
  elements.notice.textContent = "";
  elements.notice.className = "notice hidden";
  elements.notice.hidden = true;
}

function setStatus(message, kind) {
  elements.status.textContent = message;
  elements.status.className = kind ? `status ${kind}` : "status";
}

/**
 * Pings the native-messaging host so the popup can show whether one-click
 * handoff is available. The desktop app answers {ok, version}.
 */
async function checkConnection() {
  setConnection("checking", t("statusChecking"));
  if (!chrome.runtime.sendNativeMessage) {
    setConnection("offline", t("statusDisconnected"));
    return;
  }

  try {
    const response = await chrome.runtime.sendNativeMessage(
      "com.ebcsj.hyperdl",
      { type: "ping" }
    );
    if (response && response.ok) {
      setConnection(
        "online",
        response.version
          ? `${t("statusConnected")} — v${response.version}`
          : t("statusConnected")
      );
    } else {
      setConnection("offline", t("statusDisconnected"));
    }
  } catch {
    setConnection("offline", t("statusDisconnected"));
  }
}

function setConnection(kind, text) {
  elements.connection.className = `connection ${kind}`;
  elements.connectionDot.className = `dot ${kind}`;
  elements.connectionText.textContent = text;
}

function buildProtocolUrl(url, connections, confirm) {
  const confirmValue = confirm ? "1" : "0";
  const encodedUrl = encodeURIComponent(url);
  const encodedConnections = encodeURIComponent(connections);
  return `hyperdl://add?url=${encodedUrl}&connections=${encodedConnections}&confirm=${confirmValue}`;
}

async function sendViaNativeMessaging(url, connections, confirm) {
  if (!chrome.runtime.sendNativeMessage) {
    return false;
  }

  try {
    const response = await chrome.runtime.sendNativeMessage("com.ebcsj.hyperdl", {
      type: "add",
      url: url,
      connections: connections === "auto" ? 0 : Number(connections),
      confirm: confirm ? 1 : 0,
    });
    return Boolean(response && response.ok);
  } catch (error) {
    console.warn("HyperDL: native messaging unavailable, falling back to hyperdl://.", error);
    return false;
  }
}

/**
 * An <a> click inside the popup is a user gesture, which is the most reliable
 * way for Chrome to hand a custom protocol to the operating system. The popup
 * stays open, but Chrome may suppress its contents while the OS prompt is up.
 */
function launchProtocol(protocolUrl) {
  const anchor = document.createElement("a");
  anchor.href = protocolUrl;
  anchor.rel = "noopener noreferrer";
  anchor.hidden = true;
  document.body.appendChild(anchor);
  try {
    anchor.click();
  }
  finally {
    anchor.remove();
  }
}

async function recordRecentSend(url, ok) {
  try {
    const stored = await chrome.storage.local.get({ recentSends: [] });
    const recent = Array.isArray(stored.recentSends) ? stored.recentSends : [];
    recent.unshift({ url, ok, time: Date.now() });
    await chrome.storage.local.set({
      recentSends: recent.slice(0, RECENT_SENDS_LIMIT),
    });
    await renderRecentSends();
  } catch (error) {
    console.warn("HyperDL: could not record the recent send.", error);
  }
}

async function renderRecentSends() {
  let recent = [];
  try {
    const stored = await chrome.storage.local.get({ recentSends: [] });
    recent = Array.isArray(stored.recentSends) ? stored.recentSends : [];
  } catch {
    recent = [];
  }

  elements.recentList.textContent = "";
  elements.recentEmpty.classList.toggle("hidden", recent.length > 0);
  elements.recentList.classList.toggle("hidden", recent.length === 0);
  elements.clearRecent.classList.toggle("hidden", recent.length === 0);

  for (const entry of recent) {
    const item = document.createElement("li");
    item.className = `recent-item ${entry.ok ? "ok" : "failed"}`;

    const icon = document.createElement("span");
    icon.className = "recent-icon";
    icon.textContent = entry.ok ? "\u2713" : "\u26A0";
    icon.setAttribute("aria-hidden", "true");

    const link = document.createElement("a");
    link.className = "recent-url";
    link.textContent = entry.url;
    link.href = entry.url;
    link.title = entry.url;
    link.target = "_blank";
    link.rel = "noopener noreferrer";

    item.appendChild(icon);
    item.appendChild(link);
    elements.recentList.appendChild(item);
  }
}

async function clearRecentSends() {
  try {
    await chrome.storage.local.set({ recentSends: [] });
    await renderRecentSends();
  } catch (error) {
    console.warn("HyperDL: could not clear the recent sends.", error);
  }
}

async function handleSubmit(event) {
  event.preventDefault();

  const url = parseHttpUrl(elements.url.value.trim());
  if (!url) {
    setStatus(t("errorInvalidUrl"), "error");
    return;
  }

  const connections = CONNECTIONS.includes(elements.connections.value)
    ? elements.connections.value
    : DEFAULT_SETTINGS.connections;

  elements.send.disabled = true;
  setStatus(t("statusSending"));

  if (await sendViaNativeMessaging(url.href, connections, confirmInApp)) {
    setStatus(t("statusSent"), "success");
    elements.send.disabled = false;
    await recordRecentSend(url.href, true);
    return;
  }

  launchProtocol(buildProtocolUrl(url.href, connections, confirmInApp));
  setStatus(t("statusProtocolFallback"));
  elements.send.disabled = false;
  await recordRecentSend(url.href, false);
}

function validateUrlInput() {
  const raw = elements.url.value.trim();
  const url = parseHttpUrl(raw);
  if (!url) {
    showNotice(t("errorNotHttp"), "error");
    elements.send.disabled = true;
    return;
  }

  elements.send.disabled = false;
  if (!isDirectFileUrl(url.href)) {
    showNotice(t("warningNotDirect"), "warning");
  } else {
    hideNotice();
  }
}

async function initialize() {
  elements.version.textContent = `v${chrome.runtime.getManifest().version}`;
  populateConnections();
  elements.form.addEventListener("submit", handleSubmit);
  elements.url.addEventListener("input", validateUrlInput);
  elements.autoTakeover.addEventListener("change", () => {
    void chrome.storage.sync
      .set({ autoTakeover: elements.autoTakeover.checked })
      .catch((error) => {
        console.warn("HyperDL: could not save auto-takeover setting.", error);
      });
  });
  elements.clearRecent.addEventListener("click", () => void clearRecentSends());
  elements.options.addEventListener("click", () => {
    try {
      const result = chrome.runtime.openOptionsPage();
      if (result && typeof result.catch === "function") {
        result.catch((error) => {
          console.warn("HyperDL: could not open the options page.", error);
        });
      }
    } catch (error) {
      console.warn("HyperDL: could not open the options page.", error);
    }
  });

  const [tab, settings] = await Promise.all([getActiveTab(), getSettings()]);
  elements.connections.value = settings.connections;
  elements.autoTakeover.checked = settings.autoTakeover;
  confirmInApp = settings.confirmInApp;

  // Prefill with the active tab; the field stays editable so users can paste
  // a different direct link before sending.
  if (tab && typeof tab.url === "string" && tab.url.length > 0) {
    elements.url.value = tab.url;
    elements.url.title = tab.url;
    validateUrlInput();
  } else {
    elements.url.value = "";
    showNotice(t("errorUrlUnavailable"), "error");
    elements.send.disabled = true;
  }

  void checkConnection();
  await renderRecentSends();
}

self.hyperdlI18n.init().then(() => void initialize());
