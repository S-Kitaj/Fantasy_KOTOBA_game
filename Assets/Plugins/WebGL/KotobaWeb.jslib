// ブラウザから、画面の向き・指で操作する端末かどうか・全画面にできるかを調べる。
// C# 側は WebBrowserInfo.cs から呼ぶ。unityroom のように iframe の中で動いていても、端末の向きを返す。
mergeInto(LibraryManager.library, {

  KotobaWeb_IsPortrait: function () {
    if (window.screen && screen.orientation && screen.orientation.type)
      return screen.orientation.type.indexOf("portrait") === 0 ? 1 : 0;

    // 古い iPhone 向け。
    if (typeof window.orientation === "number")
      return Math.abs(window.orientation) === 90 ? 0 : 1;

    return window.innerHeight > window.innerWidth ? 1 : 0;
  },

  KotobaWeb_IsTouchDevice: function () {
    if (window.matchMedia && window.matchMedia("(pointer: coarse)").matches)
      return 1;

    return 0;
  },


  KotobaWeb_CanFullscreen: function () {
    return (document.fullscreenEnabled ||
            document.webkitFullscreenEnabled) ? 1 : 0;
  },

  SeekWords_CanEnterFullscreen: function () {
    return (document.fullscreenEnabled ||
            document.webkitFullscreenEnabled) ? 1 : 0;
  }
});

