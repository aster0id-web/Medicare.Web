// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.

window.MediCareTablePager = (() => {
    function create(table, pager, pageSize = 6) {
        const body = table?.tBodies[0];
        if (!body || !pager) return null;

        const rows = [...body.rows].filter(row => !row.dataset.pagerIgnore && !row.classList.contains('no-matching-appointments') && !row.classList.contains('no-doctor-matches'));
        const showing = pager.querySelector('[data-pager-showing]');
        const pageLabel = pager.querySelector('[data-pager-page]');
        const previous = pager.querySelector('[data-pager-previous]');
        const next = pager.querySelector('[data-pager-next]');
        let currentPage = 1;

        function render(matchingRows, resetPage) {
            if (resetPage) currentPage = 1;
            const matching = new Set(matchingRows);
            const total = matchingRows.length;
            const pageCount = Math.max(1, Math.ceil(total / pageSize));
            currentPage = Math.min(currentPage, pageCount);
            const startIndex = (currentPage - 1) * pageSize;
            const visibleRows = new Set(matchingRows.slice(startIndex, startIndex + pageSize));

            for (const row of rows) {
                row.classList.toggle('d-none', !matching.has(row) || !visibleRows.has(row));
            }

            if (showing) {
                const start = total === 0 ? 0 : startIndex + 1;
                const end = Math.min(startIndex + pageSize, total);
                showing.textContent = `Showing ${start}–${end} of ${total}`;
            }
            if (pageLabel) pageLabel.textContent = `Page ${currentPage} of ${pageCount}`;
            if (previous) previous.disabled = currentPage <= 1 || total === 0;
            if (next) next.disabled = currentPage >= pageCount || total === 0;
        }

        previous?.addEventListener('click', () => {
            if (currentPage > 1) {
                currentPage--;
                render(rows.filter(row => row.dataset.pagerMatch === 'true'), false);
            }
        });
        next?.addEventListener('click', () => {
            const matchingRows = rows.filter(row => row.dataset.pagerMatch === 'true');
            if (currentPage < Math.ceil(matchingRows.length / pageSize)) {
                currentPage++;
                render(matchingRows, false);
            }
        });

        function update(matchingRows, resetPage = true) {
            for (const row of rows) row.dataset.pagerMatch = matchingRows.includes(row) ? 'true' : 'false';
            render(matchingRows, resetPage);
        }

        update(rows);
        return { update };
    }

    return { create };
})();
