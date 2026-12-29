// Gives a dropped or picked file back to PartPeek.exe, which knows its path and opens the right page for it.
export function handToHost(file) {
  const host = window.chrome && window.chrome.webview;
  if (file && host) host.postMessageWithAdditionalObjects('open', [file]);
}
