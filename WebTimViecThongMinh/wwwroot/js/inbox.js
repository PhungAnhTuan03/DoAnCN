(() => {
    const root = document.querySelector('.kj-inbox');
    const bell = root.querySelector('.kj-bell'), badge = bell.querySelector('b');
    const panel = root.querySelector('section'), list = panel.querySelector('.kj-items');
    const form = panel.querySelector('form'), toast = root.querySelector('.kj-toast');
    let latest = 0, revision = 0, timer;
    function show(open) {
        panel.hidden = !open;
        bell.setAttribute('aria-expanded', String(open));
        if (open) { toast.hidden = true; refresh(); }
    }
    bell.onclick = () => show(panel.hidden);
    document.addEventListener('click', e => { if (!root.contains(e.target)) show(false); });
    root.addEventListener('keydown', e => { if (e.key === 'Escape') { show(false); bell.focus(); } });
    const link = item => {
        const a = document.createElement('a');
        a.href = root.dataset.target + item.applicationId;
        a.classList.toggle('unread', !item.isRead);
        a.textContent = item.message;
        const info = document.createElement('small');
        info.textContent = (item.job || 'Tin tuyển dụng') + ' · ' +
            new Date(item.createdUtc + 'Z').toLocaleString('vi-VN', {dateStyle:'short',timeStyle:'short'});
        a.append(info);
        return a;
    };
    async function refreshApplication(id, token) {
        const selector = '[data-live-application="' + id + '"]';
        if (!document.querySelector(selector)) return;
        // Refresh only read-only candidate sections. Never replace a form being edited.
        const response = await fetch(location.href, {cache:'no-store', redirect:'error'});
        if (!response.ok) return;
        const doc = new DOMParser().parseFromString(await response.text(), 'text/html');
        if (token !== revision) return;
        const parts = doc.querySelectorAll(selector);
        document.querySelectorAll(selector).forEach((node,i) => {
            if (parts[i]) node.replaceWith(parts[i]);
        });
    }
    async function refresh(live = false) {
        const token = ++revision;
        try {
            const res = await fetch('/inbox', {cache:'no-store',redirect:'error'});
            if (!res.ok) throw Error();
            const {items, unread} = await res.json();
            if (token !== revision) return;
            badge.hidden = !unread;
            badge.textContent = unread > 99 ? '99+' : unread;
            bell.setAttribute('aria-label', 'Thông báo' + (unread ? ', ' + unread + ' chưa đọc' : ''));
            form.querySelector('button').hidden = !unread;
            const first = items[0];
            if (live && first && !first.isRead && first.id > latest && panel.hidden) {
                toast.replaceChildren(link(first));
                toast.hidden = false;
                clearTimeout(timer);
                timer = setTimeout(() => toast.hidden = true, 7000);
            }
            if (live && first && first.id > latest) {
                const ids = new Set(items.filter(n => n.id > latest).map(n => n.applicationId));
                for (const id of ids) refreshApplication(id, token).catch(() => {});
            }
            latest = first?.id || 0;
            list.replaceChildren(...items.map(link));
            if (!items.length) list.textContent = 'Chưa có thông báo.';
        } catch {
            if (token === revision) list.textContent = 'Chưa tải được thông báo. Hãy mở lại sau.';
        }
    }
    form.onsubmit = async e => {
        e.preventDefault();
        const data = new FormData(form);
        data.set('through', latest);
        try {
            const response = await fetch('/inbox/read', {method:'POST', body:data, redirect:'error'});
            if (!response.ok) throw Error();
            await refresh();
        } catch { list.textContent = 'Chưa cập nhật được. Hãy mở lại thông báo.'; }
    };
    refresh();
    const hub = new signalR.HubConnectionBuilder().withUrl('/hiring-hub')
        .withAutomaticReconnect().build();
    hub.on('InboxChanged', () => refresh(true));
    hub.onreconnected(() => refresh(true));
    let retry;
    function reconnect() { clearTimeout(retry); retry = setTimeout(start, 12000); }
    async function start() {
        try { await hub.start(); root.dataset.connected = 'true'; await refresh(); }
        catch { reconnect(); }
    }
    hub.onclose(reconnect);
    start();
})();
