mergeInto(LibraryManager.library, {
    OpenNewTab: function (url) {
        var urlStr = UTF8ToString(url);
        window.open(urlStr, '_blank');
    }
});