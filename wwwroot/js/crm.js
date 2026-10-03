document.addEventListener("DOMContentLoaded", function () {

    /* =====================================================
       AKTİF MENÜ
       ===================================================== */

    const currentPath = window.location.pathname.toLowerCase();

    document.querySelectorAll(".sidebar-nav a").forEach(function (link) {

        const href = link.getAttribute("href");

        if (!href) return;

        const linkPath = href.toLowerCase();

        if (
            (currentPath === "/" && linkPath.includes("dashboard")) ||
            (linkPath !== "/" && currentPath.startsWith(linkPath))
        ) {
            link.style.background = "#1d2939";
            link.style.color = "#ffffff";
        }

    });


    /* =====================================================
       MOBİL HAMBURGER MENÜ
       ===================================================== */

    const menuButton = document.getElementById("mobileMenuButton");
    const sidebar = document.querySelector(".sidebar");
    const overlay = document.getElementById("mobileSidebarOverlay");

    function openMobileMenu() {

        if (!sidebar || !overlay) return;

        sidebar.classList.add("mobile-open");
        overlay.classList.add("active");
        document.body.classList.add("mobile-menu-open");

        if (menuButton) {
            menuButton.setAttribute("aria-expanded", "true");
        }
    }


    function closeMobileMenu() {

        if (!sidebar || !overlay) return;

        sidebar.classList.remove("mobile-open");
        overlay.classList.remove("active");
        document.body.classList.remove("mobile-menu-open");

        if (menuButton) {
            menuButton.setAttribute("aria-expanded", "false");
        }
    }


    if (menuButton) {

        menuButton.setAttribute("aria-expanded", "false");

        menuButton.addEventListener("click", function () {

            if (!sidebar) return;

            if (sidebar.classList.contains("mobile-open")) {
                closeMobileMenu();
            }
            else {
                openMobileMenu();
            }

        });
    }


    /* Karanlık alana basınca menüyü kapat */
    if (overlay) {
        overlay.addEventListener("click", closeMobileMenu);
    }


    /* Menüden bir sayfa seçilince menüyü kapat */
    document.querySelectorAll(".sidebar-nav a").forEach(function (link) {

        link.addEventListener("click", function () {

            if (window.innerWidth <= 700) {
                closeMobileMenu();
            }

        });

    });


    /* ESC tuşuyla da kapanabilsin */
    document.addEventListener("keydown", function (event) {

        if (event.key === "Escape") {
            closeMobileMenu();
        }

    });


    /* Telefon görünümünden masaüstüne geçilirse temizle */
    window.addEventListener("resize", function () {

        if (window.innerWidth > 700) {
            closeMobileMenu();
        }

    });

});