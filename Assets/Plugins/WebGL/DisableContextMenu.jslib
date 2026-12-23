mergeInto(LibraryManager.library, {
  LostInFolds_DisableContextMenu: function () {
    if (typeof document === "undefined") {
      return;
    }

    var target = null;
    if (typeof Module !== "undefined" && Module.canvas) {
      target = Module.canvas;
    } else {
      target = document.getElementById("unity-canvas") || document;
    }

    if (!target || target.__lostInFoldsContextMenuDisabled) {
      return;
    }

    target.addEventListener("contextmenu", function (event) {
      event.preventDefault();
    });
    target.__lostInFoldsContextMenuDisabled = true;
  }
});
