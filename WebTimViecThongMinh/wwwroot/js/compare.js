(() => {
    const inputs = [...document.querySelectorAll('[data-compare]')];
    const bar = document.querySelector('.compare-bar');
    if (!bar || !inputs.length) return;
    const key = 'kingjob.compare';
    const go = bar.querySelector('.compare-go');
    const items = bar.querySelector('.compare-items');
    const selected = new Map();
    function paint() {
        bar.hidden = !selected.size;
        document.body.classList.toggle('comparing', !!selected.size);
        go.disabled = selected.size < 2;
        bar.querySelector('.compare-count').textContent = selected.size === 1
            ? 'Chọn thêm 1 tin' : 'Đã chọn ' + selected.size + '/3';
        items.replaceChildren();
        for (const [id, title] of selected) {
            const remove = document.createElement('button');
            remove.type = 'button';
            remove.textContent = title + ' ×';
            remove.title = 'Bỏ ' + title;
            remove.onclick = () => { selected.delete(id); save(); };
            items.append(remove);
        }
        for (const input of inputs) {
            input.parentElement.hidden = false;
            input.checked = selected.has(input.dataset.compare);
            input.disabled = selected.size >= 3 && !input.checked;
        }
    }
    function save() {
        try { sessionStorage.setItem(key, JSON.stringify([...selected])); } catch {}
        paint();
    }
    function restore() {
        try {
            const saved = JSON.parse(sessionStorage.getItem(key) || '[]');
            selected.clear();
            for (const [id, title] of saved.slice(0, 3)) {
                if (/^[1-9]\d*$/.test(id) && typeof title === 'string') selected.set(id, title);
            }
        } catch {}
        paint();
    }
    for (const input of inputs) {
        input.addEventListener('change', () => {
            const id = input.dataset.compare;
            if (!input.checked) selected.delete(id);
            else if (selected.size < 3) selected.set(id, input.dataset.title ||
                input.closest('.opening').querySelector('.mochi-job-title').textContent.trim());
            save();
        });
    }
    bar.querySelector('.compare-clear').onclick = () => { selected.clear(); save(); };
    go.onclick = () => {
        const query = new URLSearchParams();
        for (const id of selected.keys()) query.append('ids', id);
        location.assign('/Home/Compare?' + query);
    };
    window.addEventListener('pageshow', restore);
    restore();
})();
