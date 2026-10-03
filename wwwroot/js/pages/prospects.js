document.addEventListener("click", function (event) {

    const button = event.target.closest("[data-prospect-menu-button]");

    if (button) {

        event.preventDefault();
        event.stopPropagation();

        const menu = button.closest(".prospect-action-menu");

        if (!menu) {
            return;
        }

        const dropdown = menu.querySelector(".prospect-action-dropdown");

        if (!dropdown) {
            return;
        }

        const wasOpen = menu.classList.contains("open");

        closeAllProspectMenus();

        if (wasOpen) {
            return;
        }

        menu.classList.add("open");
        button.setAttribute("aria-expanded", "true");

        // MASAÜSTÜ
        if (window.innerWidth > 700) {

            const buttonRect = button.getBoundingClientRect();

            dropdown.classList.add("desktop-floating-menu");

            // Önce ölçebilmek için konumlandır
            dropdown.style.top = "0px";
            dropdown.style.left = "0px";
            dropdown.style.right = "auto";
            dropdown.style.bottom = "auto";

            const dropdownRect = dropdown.getBoundingClientRect();

            const menuWidth = dropdownRect.width;
            const menuHeight = dropdownRect.height;

            const gap = 8;
            const edge = 12;

            /*
             * Öncelik:
             * Üç noktanın hemen solunda aç.
             */
            let left = buttonRect.left - menuWidth - gap;

            /*
             * Solda yeterli alan yoksa
             * butonun sağ tarafına geç.
             */
            if (left < edge) {
                left = buttonRect.right + gap;
            }

            /*
             * Sağdan taşmasını engelle.
             */
            if (left + menuWidth > window.innerWidth - edge) {
                left = window.innerWidth - menuWidth - edge;
            }

            /*
             * Menüyü butonun dikey merkezine hizala.
             */
            let top =
                buttonRect.top +
                (buttonRect.height / 2) -
                (menuHeight / 2);

            /*
             * Üstten taşmasın.
             */
            if (top < edge) {
                top = edge;
            }

            /*
             * Alttan taşmasın.
             */
            if (top + menuHeight > window.innerHeight - edge) {
                top = window.innerHeight - menuHeight - edge;
            }

            dropdown.style.left = left + "px";
            dropdown.style.top = top + "px";
        }

        return;
    }

    // Menü içindeki seçeneklere basıldığında hemen kapatma
    if (event.target.closest(".prospect-action-dropdown")) {
        return;
    }

    closeAllProspectMenus();
});


document.addEventListener("keydown", function (event) {

    if (event.key === "Escape") {
        closeAllProspectMenus();
    }

});


window.addEventListener("resize", function () {
    closeAllProspectMenus();
});


window.addEventListener(
    "scroll",
    function () {
        closeAllProspectMenus();
    },
    true
);


function closeAllProspectMenus() {

    document
        .querySelectorAll(".prospect-action-menu.open")
        .forEach(function (menu) {

            menu.classList.remove("open");

            const button =
                menu.querySelector("[data-prospect-menu-button]");

            const dropdown =
                menu.querySelector(".prospect-action-dropdown");

            if (button) {
                button.setAttribute("aria-expanded", "false");
            }

            if (dropdown) {

                dropdown.classList.remove("desktop-floating-menu");

                dropdown.style.top = "";
                dropdown.style.left = "";
                dropdown.style.right = "";
                dropdown.style.bottom = "";
            }
        });
}