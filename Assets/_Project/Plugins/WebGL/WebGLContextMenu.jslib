mergeInto(LibraryManager.library, {
    DisableWebGLContextMenu: function () {
        if (typeof window === "undefined" || window.__swipingContextMenuDisabled) {
            return;
        }
        window.__swipingContextMenuDisabled = true;

        var preventMenu = function (e) {
            if (e) {
                e.preventDefault();
            }
            return false;
        };

        if (typeof document !== "undefined") {
            document.addEventListener("contextmenu", preventMenu, false);
            var canvas = document.querySelector("canvas");
            if (canvas) {
                canvas.addEventListener("contextmenu", preventMenu, false);
            }
        }
    }
});
