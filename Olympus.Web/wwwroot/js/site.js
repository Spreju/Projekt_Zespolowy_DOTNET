(() => {
    const PHASE_FILES = {
        dawn: "/images/olympus-dawn.jpg",
        day: "/images/olympus-day.jpg",
        evening: "/images/olympus-evening.jpg",
        night: "/images/olympus-night.jpg"
    };

    function getPhaseForHour(hour) {
        if (hour >= 5 && hour < 10) return "dawn";
        if (hour >= 10 && hour < 17) return "day";
        if (hour >= 17 && hour < 21) return "evening";
        return "night";
    }

    function applyLayerImage(layer, url) {
        const probe = new Image();
        probe.onload = () => {
            layer.style.backgroundImage = `url("${url}")`;
        };
        probe.onerror = () => {
            if (url.endsWith(".jpg")) {
                applyLayerImage(layer, url.replace(/\.jpg$/i, ".png"));
            } else if (url.endsWith(".png")) {
                applyLayerImage(layer, url.replace(/\.png$/i, ".webp"));
            }
        };
        probe.src = url;
    }

    function initDayNightBackdrop() {
        const layers = document.querySelectorAll(".welcome-bg-layer[data-phase]");
        if (!layers.length) return;

        layers.forEach((layer) => {
            const phase = layer.getAttribute("data-phase");
            const fileUrl = PHASE_FILES[phase];
            if (fileUrl) {
                layer.style.backgroundImage = `url("${fileUrl}")`;
                applyLayerImage(layer, fileUrl);
            }
        });

        const updateActivePhase = () => {
            const currentPhase = getPhaseForHour(new Date().getHours());
            layers.forEach((layer) => {
                const isMatch = layer.getAttribute("data-phase") === currentPhase;
                layer.classList.toggle("is-active", isMatch);
            });
        };

        updateActivePhase();
        window.setInterval(updateActivePhase, 60 * 1000);
    }

    function initWelcomeIntro() {
        const screen = document.getElementById("welcomeScreen");
        const skipBtn = document.getElementById("skipWelcomeAnimation");
        if (!screen || !skipBtn) return;

        const finishIntro = () => {
            screen.classList.add("intro-skipped");
            skipBtn.classList.add("is-hidden");
        };

        skipBtn.addEventListener("click", finishIntro);
        window.setTimeout(() => {
            skipBtn.classList.add("is-hidden");
        }, 2400);
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", () => {
            initDayNightBackdrop();
            initWelcomeIntro();
        });
    } else {
        initDayNightBackdrop();
        initWelcomeIntro();
    }
})();
