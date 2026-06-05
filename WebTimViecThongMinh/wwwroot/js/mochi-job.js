(() => {
    const nav = document.querySelector(".mochi-nav");
    if (nav) {
        const syncNav = () => nav.classList.toggle("scrolled", window.scrollY > 40);
        window.addEventListener("scroll", syncNav);
        syncNav();
    }

    const normalize = value => (value || "")
        .toLowerCase()
        .normalize("NFD")
        .replace(/[\u0300-\u036f]/g, "");

    const skillWords = text => {
        const common = new Set(["va", "hoac", "cac", "cho", "voi", "mot", "nhieu", "kinh", "nghiem", "cong", "viec", "ung", "vien"]);
        return [...new Set(normalize(text).match(/[a-z0-9+#.]{2,}/g) || [])].filter(word => !common.has(word));
    };

    const byId = id => document.getElementById(id);
    const cvInput = byId("smartCvText");
    const jobInput = byId("smartJobText");
    const matchResult = byId("matchResult");
    const atsResult = byId("atsResult");
    const interviewResult = byId("interviewResult");
    const explainResult = byId("explainResult");
    const progress = byId("matchProgress");

    function getSmartData() {
        const cv = cvInput?.value || "";
        const job = jobInput?.value || "";
        const cvSkills = skillWords(cv);
        const jobSkills = skillWords(job);
        const matched = jobSkills.filter(skill => cvSkills.includes(skill));
        const missing = jobSkills.filter(skill => !cvSkills.includes(skill)).slice(0, 8);
        const score = jobSkills.length ? Math.round((matched.length / jobSkills.length) * 100) : 0;
        return { cv, job, cvSkills, jobSkills, matched, missing, score };
    }

    byId("runMatch")?.addEventListener("click", () => {
        const data = getSmartData();
        if (progress) progress.style.width = `${data.score}%`;
        if (matchResult) {
            matchResult.innerHTML = `<strong>Match score: ${data.score}%</strong><br>` +
                `Kỹ năng khớp: ${data.matched.slice(0, 10).join(", ") || "Chưa có"}<br>` +
                `Skill gap: ${data.missing.join(", ") || "Không phát hiện gap lớn"}`;
        }
    });

    byId("runAts")?.addEventListener("click", () => {
        const data = getSmartData();
        const tips = [];
        if (data.cv.length < 400) tips.push("CV hơi ngắn, nên bổ sung thành tựu định lượng.");
        if (!/\d+%|\d+\s*(nam|year|thang|month)|\d+\+/.test(normalize(data.cv))) tips.push("Nên thêm số liệu: % tăng trưởng, số năm kinh nghiệm, số dự án.");
        if (data.missing.length) tips.push(`Thêm keyword liên quan: ${data.missing.slice(0, 5).join(", ")}.`);
        if (!tips.length) tips.push("CV đã có keyword và độ dài ổn cho vòng lọc ATS cơ bản.");
        if (atsResult) atsResult.innerHTML = tips.map(tip => `- ${tip}`).join("<br>");
    });

    byId("runInterview")?.addEventListener("click", () => {
        const data = getSmartData();
        const topic = data.jobSkills.slice(0, 5);
        const questions = topic.length ? topic.map(skill => `Bạn đã dùng ${skill} trong dự án nào và kết quả ra sao?`) : [
            "Hãy giới thiệu kinh nghiệm phù hợp nhất với vị trí này.",
            "Bạn sẽ xử lý thế nào khi yêu cầu công việc thay đổi gấp?",
            "Thành tựu nào chứng minh bạn phù hợp vị trí này?"
        ];
        if (interviewResult) interviewResult.innerHTML = questions.map((q, i) => `${i + 1}. ${q}`).join("<br>");
    });

    byId("runExplain")?.addEventListener("click", () => {
        const data = getSmartData();
        if (explainResult) {
            explainResult.innerHTML = `Ứng viên được đề xuất vì khớp <strong>${data.matched.length}</strong> keyword chính. ` +
                (data.missing.length ? `Cần kiểm tra thêm các điểm: ${data.missing.slice(0, 5).join(", ")}.` : "Không có thiếu hụt keyword nổi bật.");
        }
    });
    document.querySelectorAll(".js-save-job-form").forEach(form => {
        form.addEventListener("submit", async event => {
            const button = form.querySelector("[data-save-job-id]");
            const postJobId = Number(button?.dataset.saveJobId);
            if (!postJobId) return;

            event.preventDefault();
            button.disabled = true;

            try {
                const response = await fetch("/api/saved-jobs", {
                    method: "POST",
                    headers: { "Content-Type": "application/json" },
                    body: JSON.stringify({ postJobId })
                });

                if (!response.ok) {
                    form.submit();
                    return;
                }

                button.classList.add("active");
                button.innerHTML = '<i class="fas fa-check"></i>';
            } catch {
                form.submit();
            } finally {
                button.disabled = false;
            }
        });
    });
})();
