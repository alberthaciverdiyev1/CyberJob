(function () {
    // Bloqlar: "Daha çox" gizli kartları hissə-hissə açır
    var moreBtn = document.getElementById('blog-more');
    if (moreBtn) {
        moreBtn.addEventListener('click', function () {
            var hidden = Array.prototype.slice.call(document.querySelectorAll('#blog-grid > article[hidden]'));
            var step = Number(moreBtn.dataset.step) || 7;
            hidden.slice(0, step).forEach(function (card) { card.hidden = false; });
            // Klaviatura ilə gələn istifadəçi yeni açılan ilk karta keçir
            var firstLink = hidden[0] && hidden[0].querySelector('a');
            if (firstLink) firstLink.focus({ preventScroll: true });
            if (hidden.length <= step) moreBtn.remove();
        });
    }

    // Məqalə: oxuduqca yuxarıdakı zolaq dolur
    var bar = document.getElementById('read-progress');
    var article = document.querySelector('.article-content');
    if (bar && article) {
        var ticking = false;
        var update = function () {
            ticking = false;
            // Səhifənin başından məqalənin sonu ekranın altına çatana qədər
            var end = article.getBoundingClientRect().bottom + window.scrollY - window.innerHeight;
            var progress = end > 0 ? Math.min(1, Math.max(0, window.scrollY / end)) : 0;
            bar.style.transform = 'scaleX(' + progress + ')';
        };
        var request = function () {
            if (!ticking) { ticking = true; window.requestAnimationFrame(update); }
        };
        window.addEventListener('scroll', request, { passive: true });
        window.addEventListener('resize', request);
        update();
    }

    // Məqalə: linki kopyala (ikon qısa müddət "işarə"yə çevrilir)
    var copyBtn = document.getElementById('copy-link');
    if (copyBtn && navigator.clipboard) {
        var icon = copyBtn.querySelector('iconify-icon');
        var status = document.getElementById('copy-link-status');
        copyBtn.addEventListener('click', function () {
            navigator.clipboard.writeText(window.location.origin + window.location.pathname).then(function () {
                icon.setAttribute('icon', 'ph:check-bold');
                status.textContent = copyBtn.dataset.done;
                setTimeout(function () { icon.setAttribute('icon', 'ph:link-bold'); status.textContent = ''; }, 2000);
            });
        });
    }
})();
