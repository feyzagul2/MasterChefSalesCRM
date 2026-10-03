/* =========================================================
   MASTER CHEF CRM
   DASHBOARD JAVASCRIPT
   ========================================================= */

document.addEventListener("DOMContentLoaded", function () {

    // Controller'dan gerçek veri gelmezse boş kabul edilir.
    const dashboardData = window.masterChefDashboardData || {
        months: [],
        called: [],
        interested: [],
        offers: [],
        customers: [],
        sectors: []
    };

    createConversionChart(dashboardData);
    createSectorChart(dashboardData.sectors || []);
});


/* =========================================================
   ARAMA VE DÖNÜŞÜM GRAFİĞİ
   ========================================================= */

function createConversionChart(data) {

    const canvas = document.getElementById("conversionChart");
    const emptyState = document.getElementById("chartEmptyState");

    if (!canvas) return;

    const months = data.months || [];
    const called = data.called || [];
    const interested = data.interested || [];
    const offers = data.offers || [];
    const customers = data.customers || [];

    const hasData =
        called.some(x => Number(x) > 0) ||
        interested.some(x => Number(x) > 0) ||
        offers.some(x => Number(x) > 0) ||
        customers.some(x => Number(x) > 0);

    if (!hasData || months.length === 0) {

        canvas.style.display = "none";

        if (emptyState) {
            emptyState.style.display = "flex";
        }

        return;
    }

    canvas.style.display = "block";

    if (emptyState) {
        emptyState.style.display = "none";
    }

    new Chart(canvas, {

        type: "bar",

        data: {

            labels: months,

            datasets: [
                {
                    label: "Aranan",
                    data: called,
                    backgroundColor: "#2E90FA",
                    borderRadius: 3,
                    borderSkipped: false
                },
                {
                    label: "İlgilenen",
                    data: interested,
                    backgroundColor: "#12B76A",
                    borderRadius: 3,
                    borderSkipped: false
                },
                {
                    label: "Teklif",
                    data: offers,
                    backgroundColor: "#F79009",
                    borderRadius: 3,
                    borderSkipped: false
                },
                {
                    label: "Müşteri",
                    data: customers,
                    backgroundColor: "#7F56D9",
                    borderRadius: 3,
                    borderSkipped: false
                }
            ]
        },

        options: {

            responsive: true,
            maintainAspectRatio: false,

            interaction: {
                mode: "index",
                intersect: false
            },

            plugins: {

                legend: {
                    display: false
                },

                tooltip: {
                    backgroundColor: "#101828",
                    padding: 10,
                    titleFont: {
                        size: 11
                    },
                    bodyFont: {
                        size: 10
                    }
                }
            },

            scales: {

                x: {

                    grid: {
                        display: false
                    },

                    border: {
                        display: false
                    },

                    ticks: {
                        color: "#98A2B3",
                        font: {
                            size: 9
                        }
                    }
                },

                y: {

                    beginAtZero: true,

                    border: {
                        display: false
                    },

                    grid: {
                        color: "#F2F4F7"
                    },

                    ticks: {
                        precision: 0,
                        color: "#98A2B3",
                        font: {
                            size: 9
                        }
                    }
                }
            }
        }
    });
}


/* =========================================================
   SEKTÖR DAĞILIMI
   ========================================================= */

function createSectorChart(sectors) {

    const canvas = document.getElementById("sectorChart");
    const emptyState = document.getElementById("sectorEmptyState");
    const legend = document.getElementById("sectorLegend");

    if (!canvas || !legend) return;

    const validSectors = sectors.filter(function (sector) {
        return Number(sector.count) > 0;
    });

    if (validSectors.length === 0) {

        canvas.style.display = "none";

        if (emptyState) {
            emptyState.style.display = "flex";
        }

        legend.innerHTML =
            '<div class="empty-sector-message">' +
            'Henüz sektör verisi bulunmuyor.' +
            '</div>';

        return;
    }

    canvas.style.display = "block";

    if (emptyState) {
        emptyState.style.display = "none";
    }

    const colors = [
        "#2E90FA",
        "#12B76A",
        "#F79009",
        "#F04438",
        "#7F56D9",
        "#06AED4",
        "#667085",
        "#D0D5DD"
    ];

    const total = validSectors.reduce(function (sum, sector) {
        return sum + Number(sector.count);
    }, 0);

    new Chart(canvas, {

        type: "doughnut",

        data: {

            labels: validSectors.map(x => x.name),

            datasets: [{
                data: validSectors.map(x => x.count),
                backgroundColor: colors,
                borderWidth: 0,
                hoverOffset: 3
            }]
        },

        options: {

            responsive: true,
            maintainAspectRatio: false,

            cutout: "68%",

            plugins: {

                legend: {
                    display: false
                },

                tooltip: {

                    callbacks: {

                        label: function (context) {

                            const value = Number(context.raw);

                            const percentage =
                                total > 0
                                    ? ((value / total) * 100).toFixed(1)
                                    : 0;

                            return (
                                context.label +
                                ": " +
                                value.toLocaleString("tr-TR") +
                                " (%" +
                                percentage +
                                ")"
                            );
                        }
                    }
                }
            }
        }
    });


    // Sağ taraftaki sektör listesini gerçek veriden oluştur.
    legend.innerHTML = "";

    validSectors.forEach(function (sector, index) {

        const count = Number(sector.count);

        const percentage =
            total > 0
                ? ((count / total) * 100).toFixed(1)
                : "0";

        const item = document.createElement("div");

        item.className = "sector-legend-item";

        item.innerHTML = `
            <span
                class="sector-color"
                style="background:${colors[index % colors.length]}">
            </span>

            <span class="sector-name">
                ${escapeHtml(sector.name)}
            </span>

            <span class="sector-count">
                ${count.toLocaleString("tr-TR")}
            </span>

            <span class="sector-percent">
                %${percentage}
            </span>
        `;

        legend.appendChild(item);
    });
}


/* =========================================================
   GÜVENLİ METİN
   ========================================================= */

function escapeHtml(value) {

    const div = document.createElement("div");

    div.textContent = value || "";

    return div.innerHTML;
}