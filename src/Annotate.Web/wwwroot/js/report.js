(function () {
  function save(blob, fileName) {
    const url = URL.createObjectURL(blob);
    const anchor = document.createElement("a");
    anchor.href = url;
    anchor.download = fileName;
    document.body.appendChild(anchor);
    anchor.click();
    anchor.remove();
    URL.revokeObjectURL(url);
  }

  async function download(html, fileName) {
    try {
      if (window.annotateDiagrams?.embed) html = await window.annotateDiagrams.embed(html);
      save(new Blob([html], { type: "text/html;charset=utf-8" }), fileName);
      return null;
    } catch (error) {
      return error && error.message ? error.message : String(error);
    }
  }

  // Saves bytes exactly as given: the server sends them as base64.
  function downloadFile(base64, fileName, contentType) {
    try {
      const binary = atob(base64);
      const bytes = new Uint8Array(binary.length);
      for (let i = 0; i < binary.length; i++) bytes[i] = binary.charCodeAt(i);
      save(new Blob([bytes], { type: contentType }), fileName);
      return null;
    } catch (error) {
      return error && error.message ? error.message : String(error);
    }
  }

  function close() {
    window.close();
  }

  window.annotateReport = { download: download, downloadFile: downloadFile, close: close };
})();
