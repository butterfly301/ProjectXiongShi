mergeInto(LibraryManager.library, {
  DownloadPng: function (base64, fileName) {
    var name = UTF8ToString(fileName);
    var link = document.createElement('a');
    link.href = 'data:image/png;base64,' + UTF8ToString(base64);
    link.download = name;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
  }
});
