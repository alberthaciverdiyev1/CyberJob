function initSlider() {
    const swiperEl = document.querySelector('.banner-swiper');
    if (!swiperEl) return;
    const slides = [...swiperEl.querySelectorAll('.swiper-slide')];
    const total = slides.length;
    if (total === 0) return;

    let current = 0;
    let timer = null;

    function show(index) {
        current = (index + total) % total;
        slides.forEach((slide, i) => {
            let diff = (i - current + total) % total;
            if (diff > total / 2) diff -= total;
            slide.classList.toggle('slide-main', diff === 0);
            slide.classList.toggle('slide-left', diff === -1 || (total === 2 && diff === 1));
            slide.classList.toggle('slide-right', total > 2 && diff === 1);
        });
    }

    // Avtomatik keçid: istifadəçi reklam seçəndə yenidən sayılır, üstünə gələndə dayanır
    function stop() { clearInterval(timer); timer = null; }
    function start() {
        stop();
        if (total > 1) timer = setInterval(() => show(current + 1), 5000);
    }
    function go(index) { show(index); start(); }

    // Kənardakı reklama basanda link açılmır, o reklam önə gəlir; öndəkinə basanda link açılır
    slides.forEach((slide, i) => {
        slide.addEventListener('click', e => {
            if (i === current) return;
            e.preventDefault();
            go(i);
        });
    });

    // Mobil: barmaqla sürüşdürmək
    let touchX = null;
    swiperEl.addEventListener('touchstart', e => { touchX = e.touches[0].clientX; }, { passive: true });
    swiperEl.addEventListener('touchend', e => {
        if (touchX === null) return;
        const dx = e.changedTouches[0].clientX - touchX;
        touchX = null;
        if (Math.abs(dx) > 40) go(current + (dx < 0 ? 1 : -1));
    });

    swiperEl.addEventListener('mouseenter', stop);
    swiperEl.addEventListener('mouseleave', start);
    swiperEl.addEventListener('focusin', stop);
    swiperEl.addEventListener('focusout', e => { if (!swiperEl.contains(e.relatedTarget)) start(); });

    show(0);
    start();
}

function switchStats(tab) {
    const data = window._statsData;
    if (!data) return;

    document.querySelectorAll('.stat-tab').forEach(btn => {
        btn.className = 'stat-tab px-6 sm:px-10 py-2 text-gray-500 dark:text-gray-400 text-xs sm:text-sm font-semibold hover:text-cyberMain dark:hover:text-white transition-all rounded-lg';
    });

    const activeBtn = document.getElementById('tab-' + tab);
    activeBtn.className = 'stat-tab px-6 sm:px-10 py-2 bg-[#13847A] text-white rounded-lg text-xs sm:text-sm font-semibold shadow-sm';

    if (tab === 'visitor') {
        document.getElementById('stat-daily').textContent = data.visitorDaily;
        document.getElementById('stat-weekly').textContent = data.visitorWeekly;
        document.getElementById('stat-monthly').textContent = data.visitorMonthly;
    } else {
        document.getElementById('stat-daily').textContent = data.vacancyDaily;
        document.getElementById('stat-weekly').textContent = data.vacancyWeekly;
        document.getElementById('stat-monthly').textContent = data.vacancyMonthly;
    }
}

document.addEventListener('DOMContentLoaded', () => {
    initSlider();
});
