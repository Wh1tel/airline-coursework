const endpoint = "/api/flights";
const statuses = ["По расписанию", "Задерживается", "Посадка", "Вылетел", "Прибыл", "Отменён"];
const byId = (id) => document.getElementById(id);
const form = byId("flight-form");
const editor = byId("editor");
let lookups;
let editingId;
let page = 1;

statuses.forEach((label, index) => form.elements.status.add(new Option(label, index)));

async function request(path, method = "GET", data) {
  const options = { method };
  if (data !== undefined) {
    options.headers = { "Content-Type": "application/json" };
    options.body = JSON.stringify(data);
  }
  const response = await fetch(endpoint + path, options);
  if (!response.ok) {
    const error = await response.json().catch(() => ({}));
    throw new Error(error.detail || Object.values(error.errors || {}).flat().join(" ") ||
      error.title || "Ошибка HTTP " + response.status);
  }
  return response.status === 204 ? undefined : response.json();
}

function action(label, handler) {
  const button = document.createElement("button");
  button.type = "button";
  button.textContent = label;
  button.addEventListener("click", async () => {
    try { await handler(); }
    catch (error) { byId("message").textContent = error.message; }
  });
  return button;
}

async function list() {
  const q = byId("search").elements.query.value.trim();
  const result = await request("?" + new URLSearchParams({ q, p: page }));
  page = result.page.number;
  const rows = result.items.map((flight) => {
    const row = document.createElement("tr");
    for (const value of [flight.number, flight.origin + " → " + flight.destination,
      flight.registration, flight.date, statuses[flight.status]]) {
      row.insertCell().textContent = value;
    }
    const actions = row.insertCell();
    actions.append(action("Редактировать", () => edit(flight.id)), " ",
      action("Удалить", () => remove(flight.id, flight.number)));
    return row;
  });
  byId("flights").replaceChildren(...rows);
  byId("pagination").textContent = page + " из " + result.page.totalPages + " · записей " + result.page.totalItems;
  byId("previous").disabled = page <= 1;
  byId("next").disabled = page >= result.page.totalPages;
}

async function edit(id) {
  lookups ??= await request("/lookups");
  const flight = id ? await request("/" + id) : undefined;
  form.reset();
  for (const [field, entries] of [["routeId", lookups.routes], ["aircraftId", lookups.aircraft]]) {
    form.elements[field].replaceChildren(new Option("Выберите значение", ""),
      ...entries.map((item) => new Option(item.label, item.id)));
    if (flight) form.elements[field].value = flight[field];
  }
  form.elements.date.value = flight?.date ?? "";
  form.elements.status.value = flight?.status ?? 0;
  form.elements.actualDeparture.value = flight?.actualDeparture?.slice(0, 16) ?? "";
  form.elements.actualArrival.value = flight?.actualArrival?.slice(0, 16) ?? "";
  editingId = id;
  byId("editor-title").textContent = flight ? "Редактирование " + flight.number : "Новый перелёт";
  byId("editor-error").textContent = "";
  editor.hidden = false;
  form.elements.routeId.focus();
}

async function remove(id, number) {
  if (!window.confirm("Удалить перелёт " + number + "?")) return;
  await request("/" + id, "DELETE");
  if (editingId === id) editor.hidden = true;
  byId("message").textContent = "Перелёт удалён.";
  await list();
}

form.addEventListener("submit", async (event) => {
  event.preventDefault();
  const values = Object.fromEntries(new FormData(form));
  try {
    await request(editingId ? "/" + editingId : "", editingId ? "PUT" : "POST", {
      routeId: Number(values.routeId), aircraftId: Number(values.aircraftId), date: values.date,
      status: Number(values.status), actualDeparture: values.actualDeparture || null,
      actualArrival: values.actualArrival || null
    });
    editor.hidden = true;
    byId("message").textContent = "Перелёт сохранён.";
    await list();
  } catch (error) {
    byId("editor-error").textContent = error.message;
  }
});

function run(task) {
  task().catch((error) => { byId("message").textContent = error.message; });
}

byId("create").addEventListener("click", () => run(() => edit()));
byId("close-editor").addEventListener("click", () => { editor.hidden = true; });
byId("search").addEventListener("submit", (event) => { event.preventDefault(); page = 1; run(list); });
byId("previous").addEventListener("click", () => { page -= 1; run(list); });
byId("next").addEventListener("click", () => { page += 1; run(list); });
run(list);
