// Реклама на вебі (WebGL): Google AdSense for Games і Facebook Instant Games.
// Виклики з C#: AdSenseAdProvider і FacebookAdProvider. onDone — вказівник на статичний C#-метод,
// викликається завжди: після реклами, коли її не було або вона не почалась за timeoutMs.
var WebAds = {
  $WebAdsState: {
    adSenseFailed: false,
    facebookAd: null,
  },

  // Офіційний фрагмент AdSense: adBreak і adConfig складають запити в чергу adsbygoogle (як js/ads.js у прототипі)
  WebAds_InitAdSense: function (clientPtr, isTest, frequencyHintPtr) {
    var client = UTF8ToString(clientPtr);
    var frequencyHint = UTF8ToString(frequencyHintPtr);

    window.adsbygoogle = window.adsbygoogle || [];
    window.adBreak = window.adConfig = function (o) { window.adsbygoogle.push(o); };

    var script = document.createElement('script');
    script.async = true;
    script.crossOrigin = 'anonymous';
    script.src = 'https://pagead2.googlesyndication.com/pagead/js/adsbygoogle.js?client=' + encodeURIComponent(client);
    if (isTest) script.setAttribute('data-adbreak-test', 'on');
    if (frequencyHint) script.setAttribute('data-ad-frequency-hint', frequencyHint);
    // Блокувальник реклами або немає мережі — гра покаже власне вікно
    script.onerror = function () { WebAdsState.adSenseFailed = true; };
    document.head.appendChild(script);

    window.adConfig({ preloadAdBreaks: 'on', sound: 'on' });
  },

  WebAds_IsAdSenseReady: function () {
    return WebAdsState.adSenseFailed || typeof window.adBreak !== 'function' ? 0 : 1;
  },

  WebAds_ShowAdSense: function (typePtr, namePtr, timeoutMs, onDone) {
    var started = false;
    var done = false;
    var finish = function () {
      if (done) return;
      done = true;
      {{{ makeDynCall('v', 'onDone') }}}();
    };

    // Запасний таймер: скрипт Google міг так і не завантажитись
    setTimeout(function () { if (!started) finish(); }, timeoutMs);
    window.adBreak({
      type: UTF8ToString(typePtr),
      name: UTF8ToString(namePtr),
      beforeAd: function () { started = true; },
      adBreakDone: finish,
    });
  },

  // FBInstant підключає й ініціалізує WebGL-шаблон Facebook
  WebAds_IsFacebookAvailable: function () {
    return typeof FBInstant !== 'undefined' ? 1 : 0;
  },

  WebAds_LoadFacebookAd: function (placementPtr) {
    var placement = UTF8ToString(placementPtr);
    WebAdsState.facebookAd = null;
    FBInstant.getInterstitialAdAsync(placement)
      .then(function (ad) {
        return ad.loadAsync().then(function () { WebAdsState.facebookAd = ad; });
      })
      .catch(function (e) { console.warn('FBInstant: interstitial not loaded', e); });
  },

  WebAds_IsFacebookAdReady: function () {
    return WebAdsState.facebookAd ? 1 : 0;
  },

  WebAds_ShowFacebookAd: function (onDone) {
    var ad = WebAdsState.facebookAd;
    WebAdsState.facebookAd = null;
    var finish = function () { {{{ makeDynCall('v', 'onDone') }}}(); };
    if (!ad) {
      finish();
      return;
    }

    ad.showAsync()
      .then(finish)
      .catch(function (e) {
        console.warn('FBInstant: interstitial not shown', e);
        finish();
      });
  },
};

autoAddDeps(WebAds, '$WebAdsState');
mergeInto(LibraryManager.library, WebAds);
