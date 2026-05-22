// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

// Write your JavaScript code.
document.addEventListener("DOMContentLoaded", () => {

    const counters = document.querySelectorAll(".counter");

    const animateCounter = (counter) => {
        const target = +counter.getAttribute("data-target");
        let current = 0;
        const increment = target / 100;

        const updateCounter = () => {
            current += increment;

            if (current < target) {
                counter.innerText = Math.floor(current);
                requestAnimationFrame(updateCounter);
            } else {
                counter.innerText = target + "+";
            }
        };

        updateCounter();
    };

    const observer = new IntersectionObserver(entries => {
        entries.forEach(entry => {
            if (entry.isIntersecting) {
                animateCounter(entry.target);
                observer.unobserve(entry.target);
            }
        });
    });

    counters.forEach(counter => {
        observer.observe(counter);
    });

});
const reveals = document.querySelectorAll(".reveal");

const revealOnScroll = () => {
    const windowHeight = window.innerHeight;

    reveals.forEach(el => {
        const elementTop = el.getBoundingClientRect().top;

        if (elementTop < windowHeight - 100) {
            el.classList.add("active");
        }
    });
};

window.addEventListener("scroll", revealOnScroll);

// Animated reveal for cards and forms using IntersectionObserver
document.addEventListener('DOMContentLoaded', () => {
    const animated = document.querySelectorAll('.custom-card, .contact-card, .contact-form, .service-card, .feature-box');

    const io = new IntersectionObserver((entries) => {
        entries.forEach(entry => {
            if (entry.isIntersecting) {
                entry.target.classList.add('active');
                io.unobserve(entry.target);
            }
        });
    }, { threshold: 0.15 });

    animated.forEach(el => {
        el.classList.add('reveal');
        io.observe(el);
    });

    // Theme toggle
    const toggle = document.querySelector('.theme-toggle');
    const applyTheme = (theme) => {
        document.body.setAttribute('data-theme', theme);
        if (toggle) toggle.innerText = theme === 'dark' ? '☀️' : '🌙';
    };

    // initialize theme from localStorage or prefers-color-scheme
    const saved = localStorage.getItem('gac-theme');
    if (saved) {
        applyTheme(saved);
    } else if (window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches) {
        applyTheme('dark');
    } else {
        applyTheme('light');
    }

    if (toggle) {
        toggle.addEventListener('click', () => {
            const current = document.body.getAttribute('data-theme') === 'dark' ? 'dark' : 'light';
            const next = current === 'dark' ? 'light' : 'dark';
            applyTheme(next);
            try { localStorage.setItem('gac-theme', next); } catch (e) {}
        });
    }

    // Parallax effect (subtle) for hero images
    const heroImgs = document.querySelectorAll('.hero-img');
    const onScrollParallax = () => {
        const scrolled = window.scrollY;
        heroImgs.forEach(img => {
            img.style.transform = `translateY(${scrolled * 0.03}px) scale(${1 + Math.min(scrolled/10000, 0.06)})`;
        });
    };
    window.addEventListener('scroll', onScrollParallax);

    // Stagger reveal ordering for cards
    const cards = document.querySelectorAll('.cards-section .custom-card');
    cards.forEach((c, i) => {
        c.style.transitionDelay = `${i * 80}ms`;
    });
});

