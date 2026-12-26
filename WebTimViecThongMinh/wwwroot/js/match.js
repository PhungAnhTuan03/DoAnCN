(() => {
    const button = document.querySelector('#check-fit'), input = document.querySelector('#url_cv');
    const output = document.querySelector('#fit-report');
    let pending;
    input.addEventListener('change', () => {
        pending?.abort();
        output.replaceChildren();
        button.disabled = false;
    });
    button.onclick = async () => {
        const file = input.files[0];
        if (!file || file.size > 10485760 || !/\.pdf$/i.test(file.name)) {
            output.textContent = 'Vui lòng chọn tệp PDF tối đa 10 MB.';
            return;
        }
        const body = new FormData();
        body.set('url_cv', file);
        body.set('__RequestVerificationToken', input.form.elements.__RequestVerificationToken.value);
        button.disabled = true;
        output.textContent = 'Đang đọc kỹ năng trong CV…';
        pending = new AbortController();
        try {
            const response = await fetch(button.dataset.url, {method:'POST',body,signal:pending.signal,redirect:'error'});
            if (!response.ok) {
                output.textContent = response.status === 422 ? await response.text() :
                    response.status === 404 ? 'Tin đã đóng hoặc hết hạn.' : 'Không đọc được CV. Vui lòng kiểm tra tệp PDF.';
                return;
            }
            const {score, found, missing} = await response.json();
            const heading = document.createElement('strong');
            heading.textContent = score + '% tương đồng · ' + found.length + '/' + (found.length+missing.length) + ' kỹ năng';
            const bar = document.createElement('progress');
            bar.value = score;
            bar.max = 100;
            bar.setAttribute('aria-label', 'Độ tương đồng kỹ năng');
            output.replaceChildren(heading, bar);
            for (const [name, skills] of [['Đã tìm thấy',found],['Chưa thấy trong CV',missing]]) {
                if (!skills.length) continue;
                const line = document.createElement('div');
                line.textContent = name + ' — ' + skills.join(', ');
                output.append(line);
            }
            const tip = document.createElement('p');
            tip.textContent = missing.length ? 'Nếu đã dùng '+missing[0]+', hãy mô tả dự án và kết quả cụ thể trong CV.' :
                'Hãy bổ sung kết quả cụ thể của các dự án có dùng những kỹ năng này.';
            output.append(tip);
        } catch (e) {
            if (e.name !== 'AbortError') output.textContent = 'Chưa thể đối chiếu. Bạn vẫn có thể nộp hồ sơ.';
        } finally { button.disabled = false; }
    };
})();
