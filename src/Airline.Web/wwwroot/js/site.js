document.querySelectorAll("form[data-confirm]").forEach(form => {
    form.addEventListener("submit", event => {
        if (!window.confirm(form.dataset.confirm)) event.preventDefault();
    });
});

const quote = document.querySelector("[data-quote]");
if (quote) {
    const form = quote.closest("form");
    const showPrice = () => {
        const seat = form.querySelector('input[name="Seat"]:checked');
        if (!seat) {
            quote.textContent = "Выберите место, чтобы узнать стоимость.";
            return;
        }

        const fare = Number(quote.dataset.base) * (seat.dataset.class === "Business" ? 2 : 1);
        const baggage = form.querySelector("#Baggage").checked ? Number(quote.dataset.baggage) : 0;
        const meal = form.querySelector("#Meal").checked ? Number(quote.dataset.meal) : 0;
        quote.textContent = "Итого " + (fare + baggage + meal).toLocaleString("ru-RU") + " ₽";
    };
    form.addEventListener("change", showPrice);
    showPrice();
}
