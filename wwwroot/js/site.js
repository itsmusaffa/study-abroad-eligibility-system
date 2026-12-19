// StudyAbroad — scoped vanilla motion system
(function () {
    'use strict';

    var root = document.documentElement;
    var reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
    var activeParallax = false;
    var parallaxFrame = 0;
    root.classList.add('motion-ready');

    function ready(fn) {
        if (document.readyState === 'loading') {
            document.addEventListener('DOMContentLoaded', fn, { once: true });
        } else {
            fn();
        }
    }

    function setStagger(selector, step) {
        var nodes = document.querySelectorAll(selector);
        nodes.forEach(function (node, index) {
            node.style.setProperty('--motion-delay', (index * step) + 's');
        });
    }

    function showFinalState() {
        document.querySelectorAll('.reveal, .feature-card, .country-card, .process-card, .video-card, .success-panel, .cta-card')
            .forEach(function (node) {
                node.classList.add('is-visible');
            });
        document.querySelectorAll('.process-section, .student-life-section')
            .forEach(function (node) {
                node.classList.add('is-visible');
            });
        document.querySelectorAll('[data-count]')
            .forEach(function (node) {
                node.textContent = node.getAttribute('data-count');
            });
    }

    function observeReveals() {
        var nodes = document.querySelectorAll(
            '.reveal, .feature-card, .country-card, .process-card, .video-card, .success-panel, .cta-card'
        );
        if (!('IntersectionObserver' in window)) {
            nodes.forEach(function (node) { node.classList.add('is-visible'); });
            return;
        }

        var observer = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (!entry.isIntersecting) return;
                entry.target.classList.add('is-visible');
                observer.unobserve(entry.target);
            });
        }, { threshold: 0.14, rootMargin: '0px 0px -8% 0px' });

        nodes.forEach(function (node) { observer.observe(node); });
    }

    function observeSections() {
        var sections = document.querySelectorAll('.process-section, .student-life-section');
        if (!('IntersectionObserver' in window)) {
            sections.forEach(function (section) { section.classList.add('is-visible'); });
            return;
        }
        var observer = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (!entry.isIntersecting) return;
                entry.target.classList.add('is-visible');
                observer.unobserve(entry.target);
            });
        }, { threshold: 0.18 });
        sections.forEach(function (section) { observer.observe(section); });
    }

    function easeOutCubic(progress) {
        return 1 - Math.pow(1 - progress, 3);
    }

    function countNode(node) {
        var value = node.getAttribute('data-count');
        var target = Number(value);
        if (!Number.isFinite(target) || target <= 0) {
            node.textContent = value;
            return;
        }
        if (node.dataset.counted === 'true') return;
        node.dataset.counted = 'true';

        var start = null;
        var duration = 1200;
        function tick(time) {
            if (start === null) start = time;
            var progress = Math.min((time - start) / duration, 1);
            node.textContent = Math.round(target * easeOutCubic(progress));
            if (progress < 1) requestAnimationFrame(tick);
        }
        requestAnimationFrame(tick);
    }

    function observeCounters() {
        var nodes = document.querySelectorAll('.stats-grid [data-count], .success-stats [data-count]');
        if (reducedMotion.matches) {
            nodes.forEach(function (node) {
                node.textContent = node.getAttribute('data-count');
            });
            return;
        }
        if (!('IntersectionObserver' in window)) {
            nodes.forEach(countNode);
            return;
        }
        var observer = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (!entry.isIntersecting) return;
                countNode(entry.target);
                observer.unobserve(entry.target);
            });
        }, { threshold: 0.55 });
        nodes.forEach(function (node) { observer.observe(node); });
    }

    function observeVideo() {
        var video = document.querySelector('.video-card video');
        if (!video) return;

        if (reducedMotion.matches) {
            video.pause();
            return;
        }
        if (!('IntersectionObserver' in window)) {
            video.play().catch(function () {});
            return;
        }
        var observer = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (entry.isIntersecting) {
                    video.play().catch(function () {});
                } else {
                    video.pause();
                }
            });
        }, { threshold: 0.35 });
        observer.observe(video);
    }

    function updateParallax() {
        parallaxFrame = 0;
        if (reducedMotion.matches || window.innerWidth < 768) return;

        var hero = document.querySelector('.hero-image-wrap');
        var video = document.querySelector('.video-card');
        var panel = document.querySelector('.success-panel');
        var viewport = window.innerHeight;

        if (hero) {
            var heroRect = hero.getBoundingClientRect();
            if (heroRect.bottom > 0 && heroRect.top < viewport) {
                var heroOffset = Math.max(-30, Math.min(30, (viewport / 2 - heroRect.top) * -0.045));
                hero.style.setProperty('--hero-parallax', heroOffset.toFixed(2) + 'px');
                hero.classList.add('is-parallax');
            } else {
                hero.classList.remove('is-parallax');
            }
        }

        if (video && panel) {
            var videoRect = video.getBoundingClientRect();
            if (videoRect.bottom > 0 && videoRect.top < viewport) {
                var center = viewport / 2 - videoRect.top;
                video.style.setProperty('--video-parallax', Math.max(-18, Math.min(18, center * -0.025)).toFixed(2) + 'px');
                panel.style.setProperty('--success-parallax', Math.max(-10, Math.min(10, center * -0.014)).toFixed(2) + 'px');
            }
        }
    }

    function requestParallax() {
        if (!activeParallax || parallaxFrame) return;
        parallaxFrame = requestAnimationFrame(updateParallax);
    }

    function initParallax() {
        activeParallax = true;
        window.addEventListener('scroll', requestParallax, { passive: true });
        window.addEventListener('resize', requestParallax, { passive: true });
        requestParallax();
    }

    function initNavbar() {
        var navbar = document.querySelector('.navbar-main');
        if (!navbar) return;
        function update() {
            navbar.classList.toggle('scrolled', window.scrollY > 40);
        }
        update();
        window.addEventListener('scroll', update, { passive: true });
    }

    function initImages() {
        var heroImage = document.querySelector('.hero-img-v2');
        if (heroImage) {
            function loaded() { heroImage.classList.add('is-loaded'); }
            if (heroImage.complete) loaded();
            else heroImage.addEventListener('load', loaded, { once: true });
        }
        var video = document.querySelector('.video-card video');
        if (video) {
            function loaded() { video.classList.add('is-loaded'); }
            if (video.readyState >= 2) loaded();
            else video.addEventListener('loadeddata', loaded, { once: true });
        }
    }

    function initAlerts() {
        document.querySelectorAll('.alert-dismissible').forEach(function (alert) {
            window.setTimeout(function () {
                if (window.bootstrap) {
                    window.bootstrap.Alert.getOrCreateInstance(alert).close();
                }
            }, 6000);
        });
    }

    function initChecklist() {
        var checkboxes = document.querySelectorAll('.checklist-toggle');
        if (!checkboxes.length) return;

        var counter = document.querySelector('.checklist-progress-count');
        var progress = document.querySelector('.checklist-progress-fill');

        function updateSummary() {
            var total = checkboxes.length;
            var done = 0;
            checkboxes.forEach(function (checkbox) {
                if (checkbox.checked) done++;
                var item = checkbox.closest('.checklist-item');
                if (item) item.classList.toggle('done', checkbox.checked);
            });

            var percent = total === 0 ? 0 : Math.round(done * 100 / total);
            if (counter) {
                counter.textContent = done + ' / ' + total + ' done — ' + percent + '%';
                counter.classList.toggle('text-success', percent === 100);
                counter.classList.toggle('text-navy', percent !== 100);
            }
            if (progress) {
                progress.style.width = percent + '%';
                progress.classList.toggle('gold', percent === 100);
            }
        }

        checkboxes.forEach(function (checkbox) {
            checkbox.addEventListener('change', function () {
                var form = checkbox.closest('form');
                if (!form) return;

                var previous = !checkbox.checked;
                updateSummary();

                fetch(form.action, {
                    method: 'POST',
                    body: new FormData(form),
                    credentials: 'same-origin',
                    headers: { 'X-Requested-With': 'XMLHttpRequest' }
                }).then(function (response) {
                    if (!response.ok) throw new Error('Checklist update failed.');
                }).catch(function () {
                    checkbox.checked = previous;
                    updateSummary();
                });
            });
        });

        updateSummary();

        var addedFeedback = document.querySelector('[data-added-document-id]');
        if (addedFeedback) {
            var documentId = addedFeedback.getAttribute('data-added-document-id');
            var addedCheckbox = document.getElementById('doc-' + documentId);
            var addedItem = addedCheckbox && addedCheckbox.closest('.checklist-item');
            if (addedItem) {
                addedItem.classList.add('document-added-highlight');
                addedItem.scrollIntoView({ behavior: 'smooth', block: 'center' });
                window.setTimeout(function () {
                    addedItem.classList.remove('document-added-highlight');
                }, 1800);
            }
        }
    }

    ready(function () {
        var body = document.body;
        requestAnimationFrame(function () { body.classList.add('loaded'); });

        setStagger('.feature-card', 0.09);
        setStagger('.country-card', 0.07);
        setStagger('.process-card', 0.12);

        if (reducedMotion.matches) {
            showFinalState();
        } else {
            observeReveals();
            observeSections();
            observeCounters();
            observeVideo();
            initParallax();
        }

        initNavbar();
        initImages();
        initChecklist();
        initAlerts();
    });
})();
