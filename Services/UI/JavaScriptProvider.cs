using System;

namespace MusicBeeWrapped.Services.UI
{
    /// <summary>
    /// Provides JavaScript functionality for the MusicBee Wrapped web interface.
    /// Supports both slide-to-slide navigation and smooth intra-slide step transitions on Arrow keys.
    /// </summary>
    public class JavaScriptProvider
    {
        public string GetMainInterfaceJS()
        {
            return @"
        let currentSlide = 0;
        let currentStep = 0;
        let slides = [];
        let totalSlides = 0;

        document.addEventListener('DOMContentLoaded', function() {
            initializeApp();
        });

        function initializeApp() {
            const loading = document.getElementById('loading');
            if (loading) loading.style.display = 'none';

            slides = Array.from(document.querySelectorAll('.slide[data-slide-id]'));
            totalSlides = slides.length;

            buildSlideIndicator();
            initializeNavigation();
            initializeStepSwitchers();
            showSlide(0, 0);
        }

        function getSlideSteps(slideEl) {
            if (!slideEl) return [];
            return Array.from(slideEl.querySelectorAll('.slide-step'));
        }

        function initializeStepSwitchers() {
            slides.forEach((slideEl, sIdx) => {
                const pills = Array.from(slideEl.querySelectorAll('[data-goto-step]'));
                pills.forEach(pill => {
                    pill.addEventListener('click', () => {
                        const targetStep = parseInt(pill.getAttribute('data-goto-step') || '0', 10);
                        showSlide(sIdx, targetStep);
                    });
                });
            });
        }

        function buildSlideIndicator() {
            const indicator = document.getElementById('slide-indicator');
            if (!indicator) return;
            indicator.innerHTML = '';

            slides.forEach((slide, idx) => {
                const btn = document.createElement('button');
                btn.type = 'button';
                btn.className = 'indicator-dot' + (idx === currentSlide ? ' active' : '');
                const title = slide.getAttribute('data-slide-title') || `Slide ${idx + 1}`;
                btn.title = `${idx + 1}. ${title}`;
                btn.setAttribute('aria-label', title);
                btn.addEventListener('click', () => showSlide(idx, 0));
                indicator.appendChild(btn);
            });
        }

        function initializeNavigation() {
            const prevBtn = document.getElementById('prev-btn');
            const nextBtn = document.getElementById('next-btn');

            if (prevBtn) prevBtn.addEventListener('click', () => previousSlide());
            if (nextBtn) nextBtn.addEventListener('click', () => nextSlide());

            document.addEventListener('keydown', (e) => {
                if (e.key === 'Escape' && window.WrappedDrawer && window.WrappedDrawer.isOpen()) {
                    e.preventDefault();
                    window.WrappedDrawer.close();
                    return;
                }
                if (window.WrappedDrawer && window.WrappedDrawer.isOpen()) return;
                if (e.target && (e.target.tagName === 'INPUT' || e.target.tagName === 'TEXTAREA')) return;
                if (e.key === 'ArrowRight') {
                    e.preventDefault();
                    nextSlide();
                } else if (e.key === 'ArrowLeft') {
                    e.preventDefault();
                    previousSlide();
                } else if (e.key === 'Home') {
                    e.preventDefault();
                    showSlide(0, 0);
                } else if (e.key === 'End') {
                    e.preventDefault();
                    showSlide(totalSlides - 1, 0);
                }
            });

            let startX = 0;
            document.addEventListener('touchstart', (e) => {
                if (e.touches && e.touches.length > 0) startX = e.touches[0].clientX;
            }, { passive: true });

            document.addEventListener('touchend', (e) => {
                if (!e.changedTouches || e.changedTouches.length === 0) return;
                const diff = startX - e.changedTouches[0].clientX;
                if (Math.abs(diff) > 50) {
                    if (diff > 0) nextSlide();
                    else previousSlide();
                }
            }, { passive: true });
        }

        function showSlide(index, stepIndex) {
            if (index < 0 || index >= totalSlides) return;

            currentSlide = index;
            slides.forEach((slide, i) => {
                if (i === index) {
                    slide.classList.add('active');
                    slide.style.display = 'block';
                } else {
                    slide.classList.remove('active');
                    slide.style.display = 'none';
                }
            });

            const activeSlide = slides[index];
            const steps = getSlideSteps(activeSlide);
            if (steps.length > 0) {
                if (typeof stepIndex !== 'number' || stepIndex < 0) stepIndex = 0;
                if (stepIndex >= steps.length) stepIndex = steps.length - 1;
                currentStep = stepIndex;

                steps.forEach((st, idx) => {
                    st.classList.toggle('active', idx === currentStep);
                });

                const pills = Array.from(activeSlide.querySelectorAll('[data-goto-step]'));
                pills.forEach(p => {
                    const pStep = parseInt(p.getAttribute('data-goto-step') || '0', 10);
                    p.classList.toggle('active', pStep === currentStep);
                });
            } else {
                currentStep = 0;
            }

            if (activeSlide) {
                const accent = activeSlide.getAttribute('data-accent') || 'parchment';
                document.body.setAttribute('data-theme', accent);

                const titleEl = document.getElementById('topbar-slide-title');
                if (titleEl) {
                    const stepTitle = steps[currentStep] && steps[currentStep].getAttribute('data-step-title');
                    titleEl.textContent = stepTitle || activeSlide.getAttribute('data-slide-title') || '';
                }
            }

            const counterEl = document.getElementById('topbar-slide-counter');
            if (counterEl) {
                const cur = String(index + 1).padStart(2, '0');
                const tot = String(totalSlides).padStart(2, '0');
                counterEl.textContent = `${cur} / ${tot}`;
            }

            const appContainer = document.getElementById('app');
            if (appContainer) appContainer.scrollTop = 0;

            updateNavigationButtons();
            updateSlideIndicator();

            const slideChangedEvent = new CustomEvent('slideChanged', {
                detail: { slideIndex: index, stepIndex: currentStep, slideElement: activeSlide }
            });
            document.dispatchEvent(slideChangedEvent);
        }

        function nextSlide() {
            const activeSlide = slides[currentSlide];
            const steps = getSlideSteps(activeSlide);
            if (steps.length > 0 && currentStep < steps.length - 1) {
                showSlide(currentSlide, currentStep + 1);
                return;
            }
            if (currentSlide < totalSlides - 1) {
                showSlide(currentSlide + 1, 0);
            }
        }

        function previousSlide() {
            const activeSlide = slides[currentSlide];
            const steps = getSlideSteps(activeSlide);
            if (steps.length > 0 && currentStep > 0) {
                showSlide(currentSlide, currentStep - 1);
                return;
            }
            if (currentSlide > 0) {
                const prevSlideEl = slides[currentSlide - 1];
                const prevSteps = getSlideSteps(prevSlideEl);
                const lastStep = prevSteps.length > 0 ? prevSteps.length - 1 : 0;
                showSlide(currentSlide - 1, lastStep);
            }
        }

        function updateNavigationButtons() {
            const prevBtn = document.getElementById('prev-btn');
            const nextBtn = document.getElementById('next-btn');
            const activeSlide = slides[currentSlide];
            const steps = getSlideSteps(activeSlide);
            const atFirstStep = currentStep <= 0;
            const atLastStep = steps.length === 0 || currentStep >= steps.length - 1;

            if (prevBtn) prevBtn.disabled = currentSlide <= 0 && atFirstStep;
            if (nextBtn) nextBtn.disabled = currentSlide >= totalSlides - 1 && atLastStep;
        }

        function updateSlideIndicator() {
            const dots = document.querySelectorAll('#slide-indicator .indicator-dot');
            dots.forEach((dot, idx) => {
                dot.classList.toggle('active', idx === currentSlide);
            });
        }

        function exportTop50Playlist(year) {
            const topTracks = window.top50Tracks || [];
            if (!topTracks || topTracks.length === 0) {
                alert('No track file paths found to export.');
                return;
            }
            let m3u = '#EXTM3U\n';
            topTracks.forEach(track => {
                const dur = track.duration || -1;
                const artist = track.artist || 'Unknown Artist';
                const title = track.title || 'Unknown Track';
                m3u += `#EXTINF:${dur},${artist} - ${title}\n${track.filePath}\n`;
            });
            const blob = new Blob([m3u], { type: 'audio/x-mpegurl;charset=utf-8' });
            const url = URL.createObjectURL(blob);
            const a = document.createElement('a');
            a.href = url;
            a.download = `MusicBeeWrapped_Top50_${year}.m3u`;
            document.body.appendChild(a);
            a.click();
            setTimeout(() => {
                document.body.removeChild(a);
                URL.revokeObjectURL(url);
            }, 150);
        }
        window.exportTop50Playlist = exportTop50Playlist;

        (function initDetailDrawer() {
            const historyStack = [];
            const MONTHS_SHORT = ['J','F','M','A','M','J','J','A','S','O','N','D'];
            const MONTHS_FULL = ['January','February','March','April','May','June','July','August','September','October','November','December'];

            function esc(str) {
                if (str === null || str === undefined) return '';
                return String(str)
                    .replace(/&/g, '&amp;')
                    .replace(/</g, '&lt;')
                    .replace(/>/g, '&gt;')
                    .replace(/'/g, '&#39;')
                    .replace(/""/g, '&quot;');
            }

            function getPlays() {
                return (window.WRAPPED_DATA && window.WRAPPED_DATA.plays) ? window.WRAPPED_DATA.plays : [];
            }

            function fmtDate(dStr) {
                if (!dStr) return '—';
                const parts = dStr.split('-');
                if (parts.length !== 3) return dStr;
                const dt = new Date(Number(parts[0]), Number(parts[1]) - 1, Number(parts[2]));
                return dt.toLocaleDateString('en-US', { month: 'short', day: 'numeric', year: 'numeric' });
            }

            function fmtHour(h) {
                const hr = Number(h);
                if (hr === 0) return '12 AM';
                if (hr < 12) return `${hr} AM`;
                if (hr === 12) return '12 PM';
                return `${hr - 12} PM`;
            }

            function renderMonthBars(counts) {
                const max = Math.max(1, ...counts);
                return `<div class='drawer-month-bars'>` + counts.map((c, idx) => {
                    const pct = c > 0 ? Math.max(8, Math.round(c * 100 / max)) : 3;
                    return `<div class='drawer-m-col' title='${MONTHS_FULL[idx]}: ${c} plays'>
                        <div class='drawer-m-bar' style='height:${pct}%;opacity:${c > 0 ? 0.9 : 0.15}'></div>
                        <span class='drawer-m-lbl'>${MONTHS_SHORT[idx]}</span>
                    </div>`;
                }).join('') + `</div>`;
            }

            function openView(kicker, html, pushToStack = true) {
                const drawer = document.getElementById('detail-drawer');
                const body = document.getElementById('drawer-body');
                const kickerEl = document.getElementById('drawer-kicker');
                const backBtn = document.getElementById('drawer-back-btn');
                if (!drawer || !body) return;

                if (pushToStack && drawer.classList.contains('open')) {
                    historyStack.push({ kicker: kickerEl.textContent, html: body.innerHTML });
                }
                kickerEl.textContent = kicker;
                body.innerHTML = html;
                body.scrollTop = 0;
                if (backBtn) backBtn.hidden = historyStack.length === 0;
                drawer.classList.add('open');
                drawer.setAttribute('aria-hidden', 'false');
            }

            function openArtist(artist) {
                if (!artist) return;
                const key = artist.trim().toLowerCase();
                const plays = getPlays().filter(p => (p[3] || '').trim().toLowerCase() === key);
                const mins = Math.round(plays.reduce((s, p) => s + (p[6] || 0), 0) / 60);
                const months = new Array(12).fill(0);
                const songs = {}, albums = {}, days = {};
                let firstDate = null;

                plays.forEach(p => {
                    const d = p[0];
                    if (!firstDate || d < firstDate) firstDate = d;
                    const mIdx = parseInt(d.slice(5, 7), 10) - 1;
                    if (mIdx >= 0 && mIdx < 12) months[mIdx]++;

                    const t = p[4] || 'Unknown';
                    songs[t] = (songs[t] || 0) + 1;
                    const al = p[5] || 'Unknown';
                    if (al && al !== 'Unknown' && al !== 'Unknown Album') albums[al] = (albums[al] || 0) + 1;
                    if (!days[d]) days[d] = { plays: 0, sec: 0 };
                    days[d].plays++;
                    days[d].sec += (p[6] || 0);
                });

                const topSongs = Object.entries(songs).sort((a, b) => b[1] - a[1]).slice(0, 12);
                const topAlbums = Object.entries(albums).sort((a, b) => b[1] - a[1]).slice(0, 8);
                const bestDay = Object.entries(days).sort((a, b) => b[1].plays - a[1].plays)[0];

                const html = `
                    <div>
                        <h2 class='drawer-title'>${esc(artist)}</h2>
                        <div class='drawer-subtitle'>Artist Profile</div>
                    </div>
                    <div class='drawer-stats-grid'>
                        <div class='drawer-stat-cell'><span class='mono-label'>MINUTES</span><div class='drawer-stat-val'>${mins.toLocaleString()}</div></div>
                        <div class='drawer-stat-cell'><span class='mono-label'>PLAYS</span><div class='drawer-stat-val'>${plays.length.toLocaleString()}</div></div>
                        <div class='drawer-stat-cell'><span class='mono-label'>SONGS</span><div class='drawer-stat-val'>${Object.keys(songs).length.toLocaleString()}</div></div>
                    </div>
                    <div class='drawer-meta-strip'>
                        <span>First play: <strong>${fmtDate(firstDate)}</strong></span>
                        ${bestDay ? `<span>Biggest day: <strong class='is-expandable' data-expand-day='${bestDay[0]}'>${fmtDate(bestDay[0])} (${bestDay[1].plays} plays)</strong></span>` : ''}
                    </div>
                    <div>
                        <div class='drawer-section-head'>PLAYS BY MONTH</div>
                        ${renderMonthBars(months)}
                    </div>
                    <div>
                        <div class='drawer-section-head'>TOP SONGS</div>
                        <div class='drawer-list'>
                            ${topSongs.map(([t, c], i) => `
                                <button type='button' class='drawer-list-row is-expandable' data-expand-track='${esc(t)}' data-expand-artist='${esc(artist)}'>
                                    <span class='drawer-row-idx'>${String(i + 1).padStart(2, '0')}</span>
                                    <span class='drawer-row-main'><span class='drawer-row-title'>${esc(t)}</span></span>
                                    <span class='drawer-row-val'>${c} plays</span>
                                </button>`).join('')}
                        </div>
                    </div>
                    ${topAlbums.length ? `<div>
                        <div class='drawer-section-head'>TOP ALBUMS</div>
                        <div class='drawer-list'>
                            ${topAlbums.map(([al, c], i) => `
                                <button type='button' class='drawer-list-row is-expandable' data-expand-album='${esc(al)}' data-expand-artist='${esc(artist)}'>
                                    <span class='drawer-row-idx'>${String(i + 1).padStart(2, '0')}</span>
                                    <span class='drawer-row-main'><span class='drawer-row-title'>${esc(al)}</span></span>
                                    <span class='drawer-row-val'>${c} plays</span>
                                </button>`).join('')}
                        </div>
                    </div>` : ''}`;

                openView('ARTIST', html);
            }

            function openTrack(title, artist) {
                if (!title) return;
                const tKey = title.trim().toLowerCase();
                const aKey = (artist || '').trim().toLowerCase();
                const plays = getPlays().filter(p =>
                    (p[4] || '').trim().toLowerCase() === tKey &&
                    (!aKey || (p[3] || '').trim().toLowerCase() === aKey));

                const resolvedArtist = artist || (plays[0] ? plays[0][3] : 'Unknown');
                const mins = Math.round(plays.reduce((s, p) => s + (p[6] || 0), 0) / 60);
                const skips = plays.filter(p => p[7] === 1).length;
                const skipPct = plays.length ? Math.round(skips * 100 / plays.length) : 0;
                const months = new Array(12).fill(0);
                const days = {}, albums = {};

                plays.forEach(p => {
                    const d = p[0];
                    const mIdx = parseInt(d.slice(5, 7), 10) - 1;
                    if (mIdx >= 0 && mIdx < 12) months[mIdx]++;
                    days[d] = (days[d] || 0) + 1;
                    if (p[5] && p[5] !== 'Unknown Album') albums[p[5]] = (albums[p[5]] || 0) + 1;
                });

                const bestDay = Object.entries(days).sort((a, b) => b[1] - a[1])[0];
                const albumList = Object.entries(albums).sort((a, b) => b[1] - a[1]);

                const html = `
                    <div>
                        <h2 class='drawer-title'>${esc(title)}</h2>
                        <div class='drawer-subtitle is-expandable' data-expand-artist='${esc(resolvedArtist)}'>by <strong>${esc(resolvedArtist)}</strong> →</div>
                    </div>
                    <div class='drawer-stats-grid'>
                        <div class='drawer-stat-cell'><span class='mono-label'>PLAYS</span><div class='drawer-stat-val'>${plays.length.toLocaleString()}</div></div>
                        <div class='drawer-stat-cell'><span class='mono-label'>MINUTES</span><div class='drawer-stat-val'>${mins.toLocaleString()}</div></div>
                        <div class='drawer-stat-cell'><span class='mono-label'>SKIPPED</span><div class='drawer-stat-val'>${skips} <span style='font-size:0.9rem;color:var(--ink-muted)'>(${skipPct}%)</span></div></div>
                    </div>
                    <div class='drawer-meta-strip'>
                        ${bestDay ? `<span>Most played day: <strong class='is-expandable' data-expand-day='${bestDay[0]}'>${fmtDate(bestDay[0])} (${bestDay[1]}×)</strong></span>` : ''}
                    </div>
                    <div>
                        <div class='drawer-section-head'>PLAYS BY MONTH</div>
                        ${renderMonthBars(months)}
                    </div>
                    ${albumList.length ? `<div>
                        <div class='drawer-section-head'>APPEARS ON ALBUM</div>
                        <div class='drawer-list'>
                            ${albumList.map(([al, c], i) => `
                                <button type='button' class='drawer-list-row is-expandable' data-expand-album='${esc(al)}' data-expand-artist='${esc(resolvedArtist)}'>
                                    <span class='drawer-row-idx'>0${i + 1}</span>
                                    <span class='drawer-row-main'><span class='drawer-row-title'>${esc(al)}</span></span>
                                    <span class='drawer-row-val'>${c} plays</span>
                                </button>`).join('')}
                        </div>
                    </div>` : ''}`;

                openView('SONG', html);
            }

            function openAlbum(album, artist) {
                if (!album) return;
                const alKey = album.trim().toLowerCase();
                const arKey = (artist || '').trim().toLowerCase();
                let plays = getPlays().filter(p =>
                    (p[5] || '').trim().toLowerCase() === alKey &&
                    (!arKey || (p[3] || '').trim().toLowerCase() === arKey));
                if (!plays.length) {
                    plays = getPlays().filter(p => (p[5] || '').trim().toLowerCase() === alKey);
                }

                const resolvedArtist = artist || (plays[0] ? plays[0][3] : 'Unknown');
                const mins = Math.round(plays.reduce((s, p) => s + (p[6] || 0), 0) / 60);
                const tracks = {};
                plays.forEach(p => {
                    const t = p[4] || 'Unknown';
                    if (!tracks[t]) tracks[t] = { plays: 0, skips: 0, sec: 0 };
                    tracks[t].plays++;
                    tracks[t].sec += (p[6] || 0);
                    if (p[7] === 1) tracks[t].skips++;
                });

                const sortedTracks = Object.entries(tracks).sort((a, b) => b[1].plays - a[1].plays);

                const html = `
                    <div>
                        <h2 class='drawer-title'>${esc(album)}</h2>
                        <div class='drawer-subtitle is-expandable' data-expand-artist='${esc(resolvedArtist)}'>by <strong>${esc(resolvedArtist)}</strong> →</div>
                    </div>
                    <div class='drawer-stats-grid'>
                        <div class='drawer-stat-cell'><span class='mono-label'>PLAYS</span><div class='drawer-stat-val'>${plays.length.toLocaleString()}</div></div>
                        <div class='drawer-stat-cell'><span class='mono-label'>MINUTES</span><div class='drawer-stat-val'>${mins.toLocaleString()}</div></div>
                        <div class='drawer-stat-cell'><span class='mono-label'>TRACKS HEARD</span><div class='drawer-stat-val'>${sortedTracks.length}</div></div>
                    </div>
                    <div>
                        <div class='drawer-section-head'>TRACKLIST BY PLAY COUNT</div>
                        <div class='drawer-list'>
                            ${sortedTracks.map(([t, info], i) => `
                                <button type='button' class='drawer-list-row is-expandable' data-expand-track='${esc(t)}' data-expand-artist='${esc(resolvedArtist)}'>
                                    <span class='drawer-row-idx'>${String(i + 1).padStart(2, '0')}</span>
                                    <span class='drawer-row-main'>
                                        <span class='drawer-row-title'>${esc(t)}</span>
                                        <span class='drawer-row-sub'>${Math.round(info.sec / 60)} min${info.skips ? ` · ${info.skips} skipped` : ''}</span>
                                    </span>
                                    <span class='drawer-row-val'>${info.plays} plays</span>
                                </button>`).join('')}
                        </div>
                    </div>`;

                openView('ALBUM', html);
            }

            function openDay(dateStr) {
                if (!dateStr) return;
                const plays = getPlays().filter(p => p[0] === dateStr);
                const mins = Math.round(plays.reduce((s, p) => s + (p[6] || 0), 0) / 60);

                const html = `
                    <div>
                        <h2 class='drawer-title'>${fmtDate(dateStr)}</h2>
                        <div class='drawer-subtitle'>Chronological Listening Log</div>
                    </div>
                    <div class='drawer-stats-grid'>
                        <div class='drawer-stat-cell'><span class='mono-label'>MINUTES</span><div class='drawer-stat-val'>${mins.toLocaleString()}</div></div>
                        <div class='drawer-stat-cell'><span class='mono-label'>PLAYS</span><div class='drawer-stat-val'>${plays.length.toLocaleString()}</div></div>
                        <div class='drawer-stat-cell'><span class='mono-label'>ARTISTS</span><div class='drawer-stat-val'>${new Set(plays.map(p => p[3])).size}</div></div>
                    </div>
                    <div>
                        <div class='drawer-section-head'>PLAYS IN ORDER</div>
                        <div class='drawer-list'>
                            ${plays.length ? plays.map(p => `
                                <button type='button' class='drawer-list-row is-expandable' data-expand-track='${esc(p[4])}' data-expand-artist='${esc(p[3])}'>
                                    <span class='drawer-row-idx'>${esc(p[1])}</span>
                                    <span class='drawer-row-main'>
                                        <span class='drawer-row-title'>${esc(p[4])}</span>
                                        <span class='drawer-row-sub'>${esc(p[3])}${p[5] && p[5] !== 'Unknown Album' ? ` · ${esc(p[5])}` : ''}</span>
                                    </span>
                                    <span class='drawer-row-val'>${Math.max(1, Math.round((p[6] || 0) / 60))}m</span>
                                </button>`).join('') : '<p style=""color:var(--ink-muted)"">No plays recorded on this day.</p>'}
                        </div>
                    </div>`;

                openView('DAY LOG', html);
            }

            function openMonth(monthNum) {
                const m = parseInt(monthNum, 10);
                if (!m || m < 1 || m > 12) return;
                const plays = getPlays().filter(p => parseInt(p[0].slice(5, 7), 10) === m);
                const mins = Math.round(plays.reduce((s, p) => s + (p[6] || 0), 0) / 60);

                const artists = {}, songs = {};
                plays.forEach(p => {
                    artists[p[3]] = (artists[p[3]] || 0) + 1;
                    const k = `${p[3]}|||${p[4]}`;
                    songs[k] = (songs[k] || 0) + 1;
                });
                const topArtist = Object.entries(artists).sort((a, b) => b[1] - a[1])[0];
                const topSongs = Object.entries(songs).sort((a, b) => b[1] - a[1]).slice(0, 15);

                const html = `
                    <div>
                        <h2 class='drawer-title'>${MONTHS_FULL[m - 1]}</h2>
                        <div class='drawer-subtitle'>Monthly Breakdown</div>
                    </div>
                    <div class='drawer-stats-grid'>
                        <div class='drawer-stat-cell'><span class='mono-label'>MINUTES</span><div class='drawer-stat-val'>${mins.toLocaleString()}</div></div>
                        <div class='drawer-stat-cell'><span class='mono-label'>PLAYS</span><div class='drawer-stat-val'>${plays.length.toLocaleString()}</div></div>
                        <div class='drawer-stat-cell'><span class='mono-label'>ARTISTS</span><div class='drawer-stat-val'>${Object.keys(artists).length}</div></div>
                    </div>
                    ${topArtist ? `<div class='drawer-meta-strip'>
                        <span>Top artist: <strong class='is-expandable' data-expand-artist='${esc(topArtist[0])}'>${esc(topArtist[0])} (${topArtist[1]} plays)</strong></span>
                    </div>` : ''}
                    <div>
                        <div class='drawer-section-head'>TOP SONGS IN ${MONTHS_FULL[m - 1].toUpperCase()}</div>
                        <div class='drawer-list'>
                            ${topSongs.map(([k, c], i) => {
                                const [ar, ti] = k.split('|||');
                                return `<button type='button' class='drawer-list-row is-expandable' data-expand-track='${esc(ti)}' data-expand-artist='${esc(ar)}'>
                                    <span class='drawer-row-idx'>${String(i + 1).padStart(2, '0')}</span>
                                    <span class='drawer-row-main'>
                                        <span class='drawer-row-title'>${esc(ti)}</span>
                                        <span class='drawer-row-sub'>${esc(ar)}</span>
                                    </span>
                                    <span class='drawer-row-val'>${c} plays</span>
                                </button>`;
                            }).join('')}
                        </div>
                    </div>`;

                openView('MONTH', html);
            }

            function openHour(hourVal) {
                const h = parseInt(hourVal, 10);
                if (isNaN(h) || h < 0 || h > 23) return;
                const plays = getPlays().filter(p => p[2] === h);
                const mins = Math.round(plays.reduce((s, p) => s + (p[6] || 0), 0) / 60);
                const songs = {}, artists = {};
                plays.forEach(p => {
                    artists[p[3]] = (artists[p[3]] || 0) + 1;
                    const k = `${p[3]}|||${p[4]}`;
                    songs[k] = (songs[k] || 0) + 1;
                });
                const topArtist = Object.entries(artists).sort((a, b) => b[1] - a[1])[0];
                const topSongs = Object.entries(songs).sort((a, b) => b[1] - a[1]).slice(0, 15);

                const html = `
                    <div>
                        <h2 class='drawer-title'>${fmtHour(h)}</h2>
                        <div class='drawer-subtitle'>What you listen to at this hour</div>
                    </div>
                    <div class='drawer-stats-grid'>
                        <div class='drawer-stat-cell'><span class='mono-label'>MINUTES</span><div class='drawer-stat-val'>${mins.toLocaleString()}</div></div>
                        <div class='drawer-stat-cell'><span class='mono-label'>PLAYS</span><div class='drawer-stat-val'>${plays.length.toLocaleString()}</div></div>
                        <div class='drawer-stat-cell'><span class='mono-label'>ARTISTS</span><div class='drawer-stat-val'>${Object.keys(artists).length}</div></div>
                    </div>
                    ${topArtist ? `<div class='drawer-meta-strip'>
                        <span>Top artist at ${fmtHour(h)}: <strong class='is-expandable' data-expand-artist='${esc(topArtist[0])}'>${esc(topArtist[0])} (${topArtist[1]} plays)</strong></span>
                    </div>` : ''}
                    <div>
                        <div class='drawer-section-head'>MOST PLAYED AT ${fmtHour(h)}</div>
                        <div class='drawer-list'>
                            ${topSongs.map(([k, c], i) => {
                                const [ar, ti] = k.split('|||');
                                return `<button type='button' class='drawer-list-row is-expandable' data-expand-track='${esc(ti)}' data-expand-artist='${esc(ar)}'>
                                    <span class='drawer-row-idx'>${String(i + 1).padStart(2, '0')}</span>
                                    <span class='drawer-row-main'>
                                        <span class='drawer-row-title'>${esc(ti)}</span>
                                        <span class='drawer-row-sub'>${esc(ar)}</span>
                                    </span>
                                    <span class='drawer-row-val'>${c} plays</span>
                                </button>`;
                            }).join('')}
                        </div>
                    </div>`;

                openView('HOUR', html);
            }

            function openSummary(kind) {
                const plays = getPlays();
                let title = '', subtitle = '', rowsHtml = '';

                if (kind === 'minutes') {
                    title = 'Top Listening Days';
                    subtitle = `${(window.WRAPPED_DATA.totalMinutes || 0).toLocaleString()} total minutes`;
                    const days = {};
                    plays.forEach(p => {
                        if (!days[p[0]]) days[p[0]] = { plays: 0, sec: 0 };
                        days[p[0]].plays++;
                        days[p[0]].sec += (p[6] || 0);
                    });
                    const sorted = Object.entries(days).sort((a, b) => b[1].sec - a[1].sec).slice(0, 80);
                    rowsHtml = sorted.map(([d, info], i) => `
                        <button type='button' class='drawer-list-row is-expandable' data-expand-day='${d}'>
                            <span class='drawer-row-idx'>${String(i + 1).padStart(2, '0')}</span>
                            <span class='drawer-row-main'>
                                <span class='drawer-row-title'>${fmtDate(d)}</span>
                                <span class='drawer-row-sub'>${info.plays} plays</span>
                            </span>
                            <span class='drawer-row-val'>${Math.round(info.sec / 60).toLocaleString()} min</span>
                        </button>`).join('');
                } else if (kind === 'plays') {
                    title = 'Top Songs Ranked';
                    subtitle = `${plays.length.toLocaleString()} total plays`;
                    const songs = {};
                    plays.forEach(p => {
                        const k = `${p[3]}|||${p[4]}`;
                        if (!songs[k]) songs[k] = { plays: 0, sec: 0 };
                        songs[k].plays++;
                        songs[k].sec += (p[6] || 0);
                    });
                    const sorted = Object.entries(songs).sort((a, b) => b[1].plays - a[1].plays).slice(0, 100);
                    rowsHtml = sorted.map(([k, info], i) => {
                        const [ar, ti] = k.split('|||');
                        return `<button type='button' class='drawer-list-row is-expandable' data-expand-track='${esc(ti)}' data-expand-artist='${esc(ar)}'>
                            <span class='drawer-row-idx'>${String(i + 1).padStart(2, '0')}</span>
                            <span class='drawer-row-main'>
                                <span class='drawer-row-title'>${esc(ti)}</span>
                                <span class='drawer-row-sub'>${esc(ar)} · ${Math.round(info.sec / 60)} min</span>
                            </span>
                            <span class='drawer-row-val'>${info.plays} plays</span>
                        </button>`;
                    }).join('');
                } else if (kind === 'artists') {
                    title = 'All Artists Ranked';
                    const artists = {};
                    plays.forEach(p => {
                        const ar = p[3] || 'Unknown';
                        if (!artists[ar]) artists[ar] = { plays: 0, sec: 0 };
                        artists[ar].plays++;
                        artists[ar].sec += (p[6] || 0);
                    });
                    const sorted = Object.entries(artists).sort((a, b) => b[1].plays - a[1].plays);
                    subtitle = `${sorted.length.toLocaleString()} unique artists`;
                    rowsHtml = sorted.slice(0, 200).map(([ar, info], i) => `
                        <button type='button' class='drawer-list-row is-expandable' data-expand-artist='${esc(ar)}'>
                            <span class='drawer-row-idx'>${String(i + 1).padStart(2, '0')}</span>
                            <span class='drawer-row-main'>
                                <span class='drawer-row-title'>${esc(ar)}</span>
                                <span class='drawer-row-sub'>${Math.round(info.sec / 60).toLocaleString()} min</span>
                            </span>
                            <span class='drawer-row-val'>${info.plays} plays</span>
                        </button>`).join('');
                } else if (kind === 'albums') {
                    title = 'All Albums Ranked';
                    const albums = {};
                    plays.forEach(p => {
                        const al = p[5];
                        if (!al || al === 'Unknown Album' || al === 'Unknown') return;
                        const k = `${p[3]}|||${al}`;
                        if (!albums[k]) albums[k] = { plays: 0, sec: 0 };
                        albums[k].plays++;
                        albums[k].sec += (p[6] || 0);
                    });
                    const sorted = Object.entries(albums).sort((a, b) => b[1].plays - a[1].plays);
                    subtitle = `${sorted.length.toLocaleString()} unique albums`;
                    rowsHtml = sorted.slice(0, 200).map(([k, info], i) => {
                        const [ar, al] = k.split('|||');
                        return `<button type='button' class='drawer-list-row is-expandable' data-expand-album='${esc(al)}' data-expand-artist='${esc(ar)}'>
                            <span class='drawer-row-idx'>${String(i + 1).padStart(2, '0')}</span>
                            <span class='drawer-row-main'>
                                <span class='drawer-row-title'>${esc(al)}</span>
                                <span class='drawer-row-sub'>${esc(ar)} · ${Math.round(info.sec / 60).toLocaleString()} min</span>
                            </span>
                            <span class='drawer-row-val'>${info.plays} plays</span>
                        </button>`;
                    }).join('');
                }

                openView('INDEX', `
                    <div>
                        <h2 class='drawer-title'>${title}</h2>
                        <div class='drawer-subtitle'>${subtitle}</div>
                    </div>
                    <div class='drawer-list'>${rowsHtml}</div>`);
            }

            window.WrappedDrawer = {
                openArtist,
                openTrack,
                openAlbum,
                openDay,
                openMonth,
                openHour,
                openSummary,
                isOpen: () => {
                    const d = document.getElementById('detail-drawer');
                    return !!(d && d.classList.contains('open'));
                },
                close: () => {
                    const d = document.getElementById('detail-drawer');
                    if (d) {
                        d.classList.remove('open');
                        d.setAttribute('aria-hidden', 'true');
                    }
                    historyStack.length = 0;
                },
                back: () => {
                    const prev = historyStack.pop();
                    if (prev) openView(prev.kicker, prev.html, false);
                }
            };

            document.addEventListener('click', (e) => {
                if (e.target.closest('[data-drawer-close]')) {
                    window.WrappedDrawer.close();
                    return;
                }
                if (e.target.closest('#drawer-back-btn')) {
                    window.WrappedDrawer.back();
                    return;
                }

                const el = e.target.closest('[data-expand-track],[data-expand-album],[data-expand-artist],[data-expand-day],[data-expand-month],[data-expand-hour],[data-expand-summary]');
                if (!el) return;

                if (el.hasAttribute('data-expand-track')) {
                    openTrack(el.getAttribute('data-expand-track'), el.getAttribute('data-expand-artist'));
                } else if (el.hasAttribute('data-expand-album')) {
                    openAlbum(el.getAttribute('data-expand-album'), el.getAttribute('data-expand-artist'));
                } else if (el.hasAttribute('data-expand-artist')) {
                    openArtist(el.getAttribute('data-expand-artist'));
                } else if (el.hasAttribute('data-expand-day')) {
                    openDay(el.getAttribute('data-expand-day'));
                } else if (el.hasAttribute('data-expand-month')) {
                    openMonth(el.getAttribute('data-expand-month'));
                } else if (el.hasAttribute('data-expand-hour')) {
                    openHour(el.getAttribute('data-expand-hour'));
                } else if (el.hasAttribute('data-expand-summary')) {
                    openSummary(el.getAttribute('data-expand-summary'));
                }
            });
        })();";
        }

        public string GetYearSelectorJS()
        {
            return @"
        document.addEventListener('DOMContentLoaded', function() {
            const cards = Array.from(document.querySelectorAll('.year-card'));
            cards.forEach((card) => {
                card.addEventListener('keydown', (e) => {
                    if (e.key === 'Enter' || e.key === ' ') {
                        e.preventDefault();
                        card.click();
                    }
                });
            });
        });";
        }
    }
}
