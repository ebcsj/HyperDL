"use strict";

const CONNECTIONS = ["auto", "1", "2", "4", "8", "16", "32", "64"];
const DEFAULT_SETTINGS = Object.freeze({
  connections: "auto",
  confirmInApp: true,
  hyperdlLanguage: "auto",
  autoTakeover: false,
  notifyOnTakeover: true,
});

const elements = {
  form: document.getElementById("settings-form"),
  language: document.getElementById("language"),
  connections: document.getElementById("connections"),
  confirm: document.getElementById("confirm"),
  autoTakeover: document.getElementById("auto-takeover"),
  notifyTakeover: document.getElementById("notify-takeover"),
  save: document.getElementById("save"),
  reset: document.getElementById("reset"),
  status: document.getElementById("status"),
  version: document.getElementById("version"),
  testConnection: document.getElementById("test-connection"),
  connectionState: document.getElementById("connection-state"),
};

function t(key, ...args) {
  return args.length > 0
    ? self.hyperdlI18n.format(key, ...args)
    : self.hyperdlI18n.t(key);
}

function populateConnections() {
  for (const value of CONNECTIONS) {
    const option = document.createElement("option");
    option.value = value;
    option.textContent = value === "auto" ? t("auto") : value;
    elements.connections.appendChild(option);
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

function applySettings(settings) {
  elements.connections.value = settings.connections;
  elements.confirm.checked = settings.confirmInApp;
  elements.language.value = settings.hyperdlLanguage;
  elements.autoTakeover.checked = settings.autoTakeover;
  elements.notifyTakeover.checked = settings.notifyOnTakeover;
}

function setStatus(message, kind) {
  elements.status.textContent = message;
  elements.status.className = kind ? `status ${kind}` : "status";
}

function setBusy(isBusy) {
  elements.save.disabled = isBusy;
  elements.reset.disabled = isBusy;
}

function readForm() {
  return {
    connections: CONNECTIONS.includes(elements.connections.value)
      ? elements.connections.value
      : DEFAULT_SETTINGS.connections,
    confirmInApp: elements.confirm.checked,
    hyperdlLanguage: ["auto", "en", "zh-TW"].includes(elements.language.value)
      ? elements.language.value
      : DEFAULT_SETTINGS.hyperdlLanguage,
    autoTakeover: elements.autoTakeover.checked,
    notifyOnTakeover: elements.notifyTakeover.checked,
  };
}

async function saveSettings(settings) {
  setBusy(true);
  try {
    await chrome.storage.sync.set(settings);
    setStatus(t("saved"), "success");
    return true;
  } catch (error) {
    console.error("HyperDL: could not save settings.", error);
    setStatus(t("saveFailed"), "error");
    return false;
  } finally {
    setBusy(false);
  }
}

/**
 * Pings the HyperDL native-messaging host so users can verify one-click
 * handoff without guessing. The desktop app answers {ok, version}.
 */
async function testConnection() {
  elements.connectionState.textContent = "…";
  elements.testConnection.disabled = true;
  try {
    const response = await chrome.runtime.sendNativeMessage(
      "com.ebcsj.hyperdl",
      { type: "ping" }
    );
    if (response && response.ok) {
      elements.connectionState.textContent = t("testOkFormat", response.version || "?");
      elements.connectionState.classList.add("ok");
      elements.connectionState.classList.remove("failed");
    } else {
      elements.connectionState.textContent = t("testFailed");
      elements.connectionState.classList.add("failed");
      elements.connectionState.classList.remove("ok");
    }
  } catch {
    elements.connectionState.textContent = t("testFailed");
    elements.connectionState.classList.add("failed");
    elements.connectionState.classList.remove("ok");
  } finally {
    elements.testConnection.disabled = false;
  }
}

async function initialize() {
  elements.version.textContent = chrome.runtime.getManifest().version;
  const extensionIdElement = document.getElementById("extension-id");
  if (extensionIdElement) {
    extensionIdElement.textContent = chrome.runtime.id;
  }
  populateConnections();

  let settings = { ...DEFAULT_SETTINGS };
  try {
    const stored = await chrome.storage.sync.get(DEFAULT_SETTINGS);
    settings = normalizeSettings(stored);
  } catch (error) {
    console.warn("HyperDL: could not read settings, showing defaults.", error);
    setStatus(t("loadFailed"), "error");
  }
  applySettings(settings);

  elements.form.addEventListener("submit", (event) => {
    event.preventDefault();
    void saveSettings(readForm());
  });

  elements.reset.addEventListener("click", () => {
    applySettings(DEFAULT_SETTINGS);
    void saveSettings({ ...DEFAULT_SETTINGS });
  });

  elements.testConnection.addEventListener("click", () => void testConnection());
}

self.hyperdlI18n.init().then(() => void initialize());
