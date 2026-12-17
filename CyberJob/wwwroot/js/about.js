(function () {
    const stations = document.querySelectorAll('[data-station]');
    const notices = document.querySelectorAll('[data-notices]');
    const phone = document.getElementById('phone');
    const screen = document.getElementById('phone-screen');

    document.getElementById('phone-time').textContent =
        new Date().toLocaleTimeString('en-GB', { hour: '2-digit', minute: '2-digit' });

    stations.forEach(station => {
        station.addEventListener('click', () => {
            stations.forEach(item => item.setAttribute('aria-pressed', item === station));
            notices.forEach(group => group.hidden = group.dataset.notices !== station.dataset.station);
            screen.scrollTop = 0;

            // Dar ekranda telefon xəritənin altındadır
            if (window.innerWidth < 1024) phone.scrollIntoView({ behavior: 'smooth', block: 'center' });
        });
    });
})();
