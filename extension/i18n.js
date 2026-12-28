"use strict";

/**
 * Runtime i18n with a manual language override.
 *
 * chrome.i18n can only resolve strings from the browser locale, which cannot
 * honor a user-selected language. Pages therefore load the packaged
 * _locales/<lang>/messages.json files directly (single source of truth with
 * the manifest strings) based on the `hyperdlLanguage` setting:
 * "auto" | "en" | "zh-TW".
 *
 * Loaded both as a page script (popup/options) and via importScripts in the
 * service worker, so everything hangs off `self.hyperdlI18n`.
 */

const I18N_FALLBACK_LANGUAGE = "en";

const hyperdlI18n = {
  language: I18N_FALLBACK_LANGUAGE,
  messages: {},

  normalizeLanguage(value) {
    if (value === "en" || value === "zh-TW") {
      return value;
    }
    if (value === "auto") {
      const ui =
        (typeof chrome !== "undefined" &&
          chrome.i18n &&
          typeof chrome.i18n.getUILanguage === "function" &&
          chrome.i18n.getUILanguage()) ||
        (typeof navigator !== "undefined" ? navigator.language : "") ||
        "";
      return ui.toLowerCase().startsWith("zh") ? "zh-TW" : I18N_FALLBACK_LANGUAGE;
    }
    return I18N_FALLBACK_LANGUAGE;
  },

  async loadMessages(language) {
    const response = await fetch(chrome.runtime.getURL(`_locales/${language}/messages.json`));
    if (!response.ok) {
      throw new Error(`HyperDL i18n: ${language} messages.json not found.`);
    }
    return response.json();
  },

  async init() {
    let stored = "auto";
    try {
      const data = await chrome.storage.sync.get({ hyperdlLanguage: "auto" });
      if (typeof data.hyperdlLanguage === "string") {
        stored = data.hyperdlLanguage;
      }
    } catch (error) {
      console.warn("HyperDL i18n: could not read the language setting.", error);
    }

    this.language = this.normalizeLanguage(stored);
    try {
      this.messages = await this.loadMessages(this.language);
    } catch (error) {
      console.warn("HyperDL i18n: falling back to raw keys.", error);
      this.messages = {};
    }
    this.applyToDocument();
  },

  t(key) {
    const entry = this.messages[key];
    if (entry && typeof entry.message === "string") {
      return entry.message;
    }
    return key;
  },

  /**
   * Substitutes $1, $2, … placeholders, matching the Chrome message format.
   */
  format(key, ...args) {
    let text = this.t(key);
    args.forEach((arg, index) => {
      text = text.split(`$${index + 1}`).join(String(arg));
    });
    return text;
  },

  applyToDocument(root = document) {
    if (!root || typeof root.querySelectorAll !== "function") {
      return;
    }
    root.querySelectorAll("[data-i18n]").forEach((element) => {
      element.textContent = this.t(element.dataset.i18n);
    });
    root.querySelectorAll("[data-i18n-placeholder]").forEach((element) => {
      element.placeholder = this.t(element.dataset.i18nPlaceholder);
    });
    root.querySelectorAll("[data-i18n-tooltip]").forEach((element) => {
      element.title = this.t(element.dataset.i18nTooltip);
    });
    root.querySelectorAll("[data-i18n-aria-label]").forEach((element) => {
      element.setAttribute("aria-label", this.t(element.dataset.i18nAriaLabel));
    });
  },
};

self.hyperdlI18n = hyperdlI18n;
