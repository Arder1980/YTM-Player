// Runs inside music.youtube.com: reports what is playing and carries out the app's commands.
// It only reads the player and presses its buttons. Nothing is sent anywhere but to the app itself.
(() => {
  'use strict';
  if (window.top !== window || location.hostname !== 'music.youtube.com' || window.__ytmPlayer) return;

  const $ = (s) => document.querySelector(s);
  const video = () => $('#movie_player video') || $('video');
  const api = () => {
    const p = document.getElementById('movie_player');
    return p && typeof p.getCurrentTime === 'function' ? p : null;
  };
  // Google is moving accounts from the first of these players to the second; both have to work.
  const bar = () => $('ytmusic-player-bar') || $('ytmusic-miniplayer');
  const num = (v) => (Number.isFinite(v) && v > 0 ? v : 0);
  const txt = (s) => { const e = bar()?.querySelector(s); return e ? (e.textContent || '').trim() : ''; };
  const call = (f, fallback) => { try { const r = f(); return r === undefined ? fallback : r; } catch { return fallback; } };

  // The page's own slider: it has its own loudness curve and the page remembers it between visits.
  const slider = () => {
    const s = bar()?.querySelector('#volume-slider') || bar()?.querySelector('slider-shape input');
    return s && Number.isFinite(Number(s.value)) ? s : null;
  };
  const setSlider = (s, v) => {
    if (s instanceof HTMLInputElement) {
      Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value').set.call(s, String(v));
      s.dispatchEvent(new Event('input', { bubbles: true }));
      s.dispatchEvent(new Event('change', { bubbles: true }));
    } else {
      s.value = v;
      s.dispatchEvent(new CustomEvent('change', { bubbles: true, composed: true }));
    }
  };

  const pressed = (s) => bar()?.querySelector(s)?.getAttribute('aria-pressed') === 'true';

  function read() {
    const v = video(), p = api(), m = navigator.mediaSession?.metadata;
    const art = m?.artwork?.length ? m.artwork[m.artwork.length - 1].src : '';
    const title = m?.title || txt('.title');
    const like = bar()?.querySelector('ytmusic-like-button-renderer')?.getAttribute('like-status')
      || (pressed('like-button-view-model button') ? 'LIKE' : pressed('dislike-button-view-model button') ? 'DISLIKE' : '');
    return {
      title,
      artist: m?.artist || '',
      album: m?.album || '',
      art: art.replace(/=w\d+-h\d+/, '=w544-h544'),
      playing: !!v && !v.paused && !v.ended,
      position: num(call(() => p.getCurrentTime(), v?.currentTime)),
      duration: num(call(() => p.getDuration(), v?.duration)),
      volume: Math.round(Number(slider()?.value ?? call(() => p.getVolume(), (v?.volume ?? 1) * 100))),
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
        setSlider(s, v);
      } else if (p?.setVolume) { if (v > 0 && p.isMuted?.()) p.unMute(); p.setVolume(v); }
      else if (video()) video().volume = v / 100;
    },
    mute() { const p = api(); if (p?.isMuted) p.isMuted() ? p.unMute() : p.mute(); },
    like() {
      press('ytmusic-like-button-renderer #button-shape-like button') ||
        press('ytmusic-like-button-renderer .like button') ||
        press('ytmusic-like-button-renderer .like') ||
        press('like-button-view-model button');
    },
    dislike() {
      press('ytmusic-like-button-renderer #button-shape-dislike button') ||
        press('ytmusic-like-button-renderer .dislike button') ||
        press('ytmusic-like-button-renderer .dislike') ||
        press('dislike-button-view-model button');
    },
  };

  window.__ytmPlayer = Object.freeze({
    cmd(name, arg) { if (Object.hasOwn(commands, name)) { commands[name](arg); setTimeout(report, 60); } },
  });

  // ---- Scroll bars ----
  // The page's main scroll bar runs over the player bar. It is replaced by a thin one that ends where the player begins.
  function scrollBars() {
    const css = new CSSStyleSheet();
    css.replaceSync(`
      html { scrollbar-width: none; --ytmusic-scrollbar-width: 0px !important; }
      html, * { scrollbar-color: auto !important; } /* any other value switches the rules below off */
      *:not(html)::-webkit-scrollbar { width: 8px; height: 8px; background: transparent; }
      ul#items::-webkit-scrollbar { display: none; } /* shelves have their own arrows */
      *:not(html)::-webkit-scrollbar-button { display: none; }
      *:not(html)::-webkit-scrollbar-track, *:not(html)::-webkit-scrollbar-corner { background: transparent; }
      *:not(html)::-webkit-scrollbar-thumb { background: #4d4d4d; border-radius: 4px; border: 2px solid transparent; background-clip: padding-box; }
      *:not(html)::-webkit-scrollbar-thumb:hover { background-color: #8a8a8a; }
      #ytmp-scroll { position: fixed; right: 0; width: 12px; z-index: 2000; }
      #ytmp-scroll > div { position: absolute; right: 3px; width: 6px; min-height: 32px; border-radius: 3px; background: #5a5a5a; }
      #ytmp-scroll:hover > div, #ytmp-scroll.held > div { right: 2px; width: 8px; border-radius: 4px; background: #9a9a9a; }`);
    document.adoptedStyleSheets = [...document.adoptedStyleSheets, css];

    const track = document.createElement('div'), thumb = document.createElement('div');
    track.id = 'ytmp-scroll';
    track.append(thumb);
    document.body.append(track);
    const page = document.documentElement;
    let grab = null;

    const edge = (e, side, fallback) => {
      const r = e?.getBoundingClientRect();
      return r && r.height > 0 && r.top < innerHeight && r.bottom > 0 ? r[side] : fallback;
    };
    const measure = () => {
      const top = edge($('ytmusic-nav-bar'), 'bottom', 0), bottom = edge(bar(), 'top', innerHeight);
      const room = Math.max(0, bottom - top), range = page.scrollHeight - innerHeight;
      const size = Math.max(32, room * innerHeight / page.scrollHeight);
      return { top, room, range, size };
    };
    const draw = () => {
      const { top, room, range, size } = measure();
      const show = range > 4 && room > 80 && getComputedStyle(page).overflowY !== 'hidden' && getComputedStyle(document.body).overflowY !== 'hidden';
      track.style.display = show ? '' : 'none';
      if (!show) return;
      track.style.top = top + 'px';
      track.style.height = room + 'px';
      thumb.style.height = size + 'px';
      thumb.style.top = (room - size) * Math.min(1, scrollY / range) + 'px';
    };
    track.addEventListener('pointerdown', (e) => {
      if (e.button !== 0) return;
      e.preventDefault();
      if (e.target === track) { scrollBy({ top: (e.offsetY < thumb.offsetTop ? -0.9 : 0.9) * innerHeight, behavior: 'smooth' }); return; }
      grab = { y: e.clientY, from: scrollY };
      track.setPointerCapture(e.pointerId);
      track.classList.add('held');
    });
    track.addEventListener('pointermove', (e) => {
      if (!grab) return;
      const { room, range, size } = measure();
      scrollTo({ top: grab.from + (e.clientY - grab.y) * range / Math.max(1, room - size), behavior: 'instant' });
    });
    const release = () => { grab = null; track.classList.remove('held'); };
    track.addEventListener('pointerup', release);
    track.addEventListener('lostpointercapture', release);
    addEventListener('scroll', draw, { passive: true });
    addEventListener('resize', draw);
    setInterval(draw, 400); // the page grows and the player bar slides in without any event
    draw();
  }
  const start = () => { try { scrollBars(); } catch (e) { console.warn('YTM Player: scroll bars', e); } };
  if (document.readyState === 'loading') document.addEventListener('DOMContentLoaded', start); else start();

  // Media events do not bubble, but they can be captured.
  for (const e of ['play', 'pause', 'ended', 'seeked', 'volumechange', 'durationchange'])
    document.addEventListener(e, () => setTimeout(report, 30), true);
  setInterval(report, 500);
})();
