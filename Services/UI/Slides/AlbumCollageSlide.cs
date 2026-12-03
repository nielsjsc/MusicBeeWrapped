using System;
using System.Collections.Generic;
using System.Linq;
using MusicBeeWrapped;

namespace MusicBeeWrapped.Services.UI.Slides
{
    /// <summary>
    /// Slide 7: Album Collage (Espresso dark gallery stock).
    /// Displays a visual mosaic of all albums listened to during the period.
    /// Clicking any album cover opens its tracklist and play/skip breakdown.
    /// </summary>
    public class AlbumCollageSlide : SlideComponentBase
    {
        public override string SlideId => "album-collage";
        public override string SlideTitle => "Album Collage";
        public override int SlideOrder => 7;
        public override string AccentTheme => "espresso";

        public override bool CanRender(WrappedStatistics stats, PlayHistory playHistory)
        {
            return base.CanRender(stats, playHistory) &&
                   stats.TotalUniqueAlbums > 0;
        }

        public override string GenerateHTML(WrappedStatistics stats, PlayHistory playHistory, int year)
        {
            var yearPlays = GetYearPlays(playHistory, year);

            var albums = yearPlays
                .Where(p => !string.IsNullOrWhiteSpace(p.Album) &&
                            !string.Equals(p.Album.Trim(), "Unknown Album", StringComparison.OrdinalIgnoreCase))
                .GroupBy(p => $"{p.Album.Trim()}|||{(p.Artist ?? "Unknown").Trim()}", StringComparer.OrdinalIgnoreCase)
                .Select(g =>
                {
                    var first = g.First();
                    return new
                    {
                        Album = first.Album.Trim(),
                        Artist = (first.Artist ?? "Unknown").Trim(),
                        Plays = g.Count(),
                        Minutes = Math.Round(g.Sum(x => GetActualSeconds(x)) / 60.0)
                    };
                })
                .OrderByDescending(a => a.Plays)
                .ThenByDescending(a => a.Minutes)
                .Take(260)
                .ToList();

            var tilesHtml = string.Join("\n", albums.Select((a, idx) =>
            {
                string coverUri = Artwork.GetAlbumArtworkDataUri(yearPlays, a.Artist, a.Album, 110);
                string artInner = !string.IsNullOrEmpty(coverUri)
                    ? $"<img src='{coverUri}' alt='{EscapeHtml(a.Album)}' loading='lazy' />"
                    : $"<div class='collage-monogram'><span>{EscapeHtml(ArtworkService.GetMonogram(a.Album, a.Artist))}</span></div>";

                return $@"
                <button type='button' class='collage-tile'
                        data-expand-album='{EscapeHtml(a.Album)}'
                        data-expand-artist='{EscapeHtml(a.Artist)}'
                        title='{EscapeHtml(a.Album)} — {EscapeHtml(a.Artist)} ({a.Plays:N0} plays)'>
                    {artInner}
                    <div class='collage-tile-overlay'>
                        <span class='collage-tile-title'>{EscapeHtml(a.Album)}</span>
                        <span class='collage-tile-meta'>{EscapeHtml(a.Artist)} · {a.Plays:N0}</span>
                    </div>
                </button>";
            }));

            var content = $@"
                <div class='collage-sheet'>
                    <div class='collage-header'>
                        <div>
                            <div class='liner-kicker'>ALBUM ARCHIVE</div>
                            <h2 class='collage-title'>Every album in rotation.</h2>
                        </div>
                        <div class='collage-count-group'>
                            <span class='collage-count-num'>{stats.TotalUniqueAlbums:N0}</span>
                            <span class='mono-label'>UNIQUE ALBUMS · CLICK ANY COVER</span>
                        </div>
                    </div>

                    <div id='album-collage-grid' class='collage-grid' data-album-count='{albums.Count}'>
                        {tilesHtml}
                    </div>
                </div>";

            return WrapInSlideContainer(content);
        }

        public override string GenerateJavaScript(WrappedStatistics stats, int year)
        {
            return @"
        (function initCollageFit() {
            function fitCollageGrid() {
                const grid = document.getElementById('album-collage-grid');
                if (!grid) return;
                const count = parseInt(grid.getAttribute('data-album-count') || '0', 10);
                if (!count) return;

                const rect = grid.getBoundingClientRect();
                const W = rect.width || Math.min(1080, window.innerWidth - 72);
                const H = Math.max(220, window.innerHeight - rect.top - 90);
                const gap = 4;

                let bestSize = 24;
                let bestCols = Math.ceil(Math.sqrt(count));

                for (let cols = 1; cols <= count; cols++) {
                    const rows = Math.ceil(count / cols);
                    const tileW = Math.floor((W - gap * (cols - 1)) / cols);
                    const tileH = Math.floor((H - gap * (rows - 1)) / rows);
                    const size = Math.min(tileW, tileH);
                    if (size > bestSize) {
                        bestSize = size;
                        bestCols = cols;
                    }
                }

                bestSize = Math.max(18, Math.min(140, bestSize));
                grid.style.gridTemplateColumns = `repeat(${bestCols}, ${bestSize}px)`;
                grid.style.gridAutoRows = `${bestSize}px`;
                grid.style.gap = `${gap}px`;
            }

            document.addEventListener('DOMContentLoaded', fitCollageGrid);
            window.addEventListener('resize', fitCollageGrid);
            document.addEventListener('slideChanged', (e) => {
                if (e.detail && e.detail.slideElement && e.detail.slideElement.getAttribute('data-slide-id') === 'album-collage') {
                    setTimeout(fitCollageGrid, 20);
                }
            });
        })();";
        }

        public override string GenerateCSS()
        {
            return @"
        .collage-sheet {
            width: 100%;
            max-width: 1080px;
            display: flex;
            flex-direction: column;
            gap: 18px;
        }

        .collage-header {
            display: flex;
            align-items: flex-end;
            justify-content: space-between;
            gap: 20px;
            border-bottom: 1px solid var(--rule);
            padding-bottom: 14px;
            flex-wrap: wrap;
        }

        .collage-title {
            font-family: var(--font-serif);
            font-size: clamp(2rem, 3.6vw, 3rem);
            font-weight: 400;
            line-height: 1;
            margin-top: 4px;
        }

        .collage-count-group {
            display: flex;
            flex-direction: column;
            align-items: flex-end;
            gap: 2px;
        }

        .collage-count-num {
            font-family: var(--font-serif);
            font-size: 2.3rem;
            line-height: 0.9;
            color: var(--accent);
        }

        .collage-grid {
            display: grid;
            grid-template-columns: repeat(auto-fill, 46px);
            grid-auto-rows: 46px;
            justify-content: center;
            align-content: start;
            gap: 4px;
            overflow: hidden;
        }

        .collage-tile {
            position: relative;
            width: 100%;
            height: 100%;
            border: 1px solid var(--rule);
            background: var(--bg-card);
            padding: 0;
            cursor: pointer;
            overflow: hidden;
            transition: border-color 0.16s ease;
        }

        .collage-tile:hover {
            border-color: var(--accent);
        }

        .collage-tile img {
            width: 100%;
            height: 100%;
            object-fit: cover;
            display: block;
        }

        .collage-monogram {
            width: 100%;
            height: 100%;
            display: flex;
            align-items: center;
            justify-content: center;
            font-family: var(--font-serif);
            font-size: 1.5rem;
            color: var(--ink-muted);
            background: var(--bg-subtle);
        }

        .collage-tile-overlay {
            position: absolute;
            inset: 0;
            background: rgba(20, 18, 16, 0.86);
            color: #ECE6DA;
            padding: 6px;
            display: flex;
            flex-direction: column;
            justify-content: flex-end;
            text-align: left;
            opacity: 0;
            transition: opacity 0.14s ease;
        }

        .collage-tile:hover .collage-tile-overlay {
            opacity: 1;
        }

        .collage-tile-title {
            font-size: 0.68rem;
            font-weight: 600;
            line-height: 1.15;
            display: -webkit-box;
            -webkit-line-clamp: 2;
            -webkit-box-orient: vertical;
            overflow: hidden;
        }

        .collage-tile-meta {
            font-family: var(--font-mono);
            font-size: 0.56rem;
            color: #B8B0A2;
            margin-top: 2px;
            white-space: nowrap;
            overflow: hidden;
            text-overflow: ellipsis;
        }

        @media (max-width: 680px) {
            .collage-tile-overlay {
                display: none;
            }
        }";
        }
    }
}
