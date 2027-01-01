// Runs inside music.youtube.com: reports what is playing and carries out the app's commands.
// It only reads the player and presses its buttons. Nothing is sent anywhere but to the app itself.
(() => {
  'use strict';
  if (window.top !== window || location.hostname !== 'music.youtube.com' || window.__tacet) return;

  const $ = (s) => document.querySelector(s);
  const video = () => $('#movie_player video') || $('video');
  const api = () => {
    const p = document.getElementById('movie_player');
    return p && typeof p.getCurrentTime === 'function' ? p : null;
  };
  const bar = () => $('ytmusic-player-bar');
  const num = (v) => (Number.isFinite(v) && v > 0 ? v : 0);
  const txt = (s) => { const e = bar()?.querySelector(s); return e ? (e.textContent || '').trim() : ''; };
  const call = (f, fallback) => { try { const r = f(); return r === undefined ? fallback : r; } catch { return fallback; } };

  // The page's own slider: it has its own loudness curve and the page remembers it between visits.
  const slider = () => { const s = bar()?.querySelector('#volume-slider'); return s && Number.isFinite(s.value) ? s : null; };

  function read() {
    const v = video(), p = api(), m = navigator.mediaSession?.metadata;
    const art = m?.artwork?.length ? m.artwork[m.artwork.length - 1].src : '';
    const title = m?.title || txt('.title');
    const like = bar()?.querySelector('ytmusic-like-button-renderer')?.getAttribute('like-status') || '';
    return {
      title,
      artist: m?.artist || '',
      album: m?.album || '',
      art: art.replace(/=w\d+-h\d+/, '=w544-h544'),
      playing: !!v && !v.paused && !v.ended,
      position: num(call(() => p.getCurrentTime(), v?.currentTime)),
      duration: num(call(() => p.getDuration(), v?.duration)),
      volume: Math.round(slider()?.value ?? call(() => p.getVolume(), (v?.volume ?? 1) * 100)),
      muted: !!call(() => p.isMuted(), v?.muted),
      like,
      ad: !!p?.classList.contains('ad-showing'),
      hasTrack: !!v && !!title && num(call(() => p.getDuration(), v?.duration)) > 0,
    };
  }

  let last = '';
  function report() {
    const s = read();
    s.position = Math.round(s.position * 4) / 4;
    const j = JSON.stringify(s);
    if (j === last) return;
    last = j;
    window.chrome.webview.postMessage(s);
  }

  const press = (s) => { const e = bar()?.querySelector(s); if (e) e.click(); return !!e; };

  const commands = {
    toggle() { const v = video(); if (!v) return; v.paused ? commands.play() : commands.pause(); },
    play() { const p = api(); p?.playVideo ? p.playVideo() : video()?.play(); },
    pause() { const p = api(); p?.pauseVideo ? p.pauseVideo() : video()?.pause(); },
    next() { press('.next-button') || api()?.nextVideo?.(); },
    previous() { press('.previous-button') || api()?.previousVideo?.(); },
    seek(t) { const p = api(); if (p?.seekTo) p.seekTo(t, true); else if (video()) video().currentTime = t; },
    volume(v) {
      const p = api(), s = slider();
      if (s) {
        if (v > 0 && p?.isMuted?.()) p.unMute();
        s.value = v;
        s.dispatchEvent(new CustomEvent('change', { bubbles: true, composed: true }));
      } else if (p?.setVolume) { if (v > 0 && p.isMuted?.()) p.unMute(); p.setVolume(v); }
      else if (video()) video().volume = v / 100;
    },
    mute() { const p = api(); if (p?.isMuted) p.isMuted() ? p.unMute() : p.mute(); },
    like() {
      press('ytmusic-like-button-renderer #button-shape-like button') ||
        press('ytmusic-like-button-renderer .like button') ||
        press('ytmusic-like-button-renderer .like');
    },
  };

  window.__tacet = Object.freeze({
    cmd(name, arg) { if (Object.hasOwn(commands, name)) { commands[name](arg); setTimeout(report, 60); } },
  });

  // Thin dark scroll bars instead of the browser's wide ones.
  try {
    const css = new CSSStyleSheet();
    css.replaceSync('* { scrollbar-width: thin; scrollbar-color: #5a5a5a transparent; }');
    document.adoptedStyleSheets = [...document.adoptedStyleSheets, css];
  } catch { /* only looks */ }

  // Media events do not bubble, but they can be captured.
  for (const e of ['play', 'pause', 'ended', 'seeked', 'volumechange', 'durationchange'])
    document.addEventListener(e, () => setTimeout(report, 30), true);
  setInterval(report, 500);
})();
