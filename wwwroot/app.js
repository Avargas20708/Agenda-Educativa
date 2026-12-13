"use strict";
// El JWT vive solo en memoria; no se escribe en URL ni en almacenamiento del navegador.
const $ = id => document.getElementById(id);
const state = {
  token: "",
  user: "",
  userId: null,
  busy: false,
  loading: false,
  editing: null,
  deleting: null,
  today: "",
  page: 1,
  pageSize: 5,
  total: 0,
  pages: 0,
  items: [],
  sequence: 0
};
let loadController = null,
  searchTimer = null,
  expiryTimer = null;
class ApiError extends Error {
  constructor(message, status = 0, errors = null) {
    super(message);
    this.status = status;
    this.errors = errors;
  }
}

function message(text, error = false) {
  $("message").textContent = text;
  $("message").classList.toggle("error", error);
  $("message").hidden = false;
}

function clearErrors() {
  for (const name of ["Nombre", "Fecha", "Lugar", "Descripcion"]) {
    $("error" + name).textContent = "";
    $(name.toLowerCase()).classList.remove("invalid");
  }
}

function showError(error) {
  if (error.cancelled) return;
  clearErrors();
  message(error.message, true);
  if (error.errors)
    for (const [name, values] of Object.entries(error.errors)) {
      const key = name.charAt(0).toUpperCase() + name.slice(1);
      if ($("error" + key)) {
        $("error" + key).textContent = values.join(" ");
        $(key.toLowerCase()).classList.add("invalid");
      }
    }
}

function controls() {
  const connected = !!state.token;
  $("workspace").hidden = !connected;
  $("loginPanel").hidden = connected;
  $("logout").hidden = !connected;
  $("logout").disabled = state.busy;
  $("loginButton").disabled = state.busy;
  $("eventFields").disabled = state.busy;
  for (const id of ["refresh", "search", "filterDate", "pageSize", "clearFilters"]) $(id).disabled = state.busy;
  $("previous").disabled = state.busy || state.loading || state.page <= 1;
  $("next").disabled = state.busy || state.loading || state.page >= state.pages;
  $("sessionUser").textContent = connected ? "Sesión: " + state.user : "AGENDA EDUCATIVA";
  $("eventsTable").setAttribute("aria-busy", String(state.loading));
  for (const b of document.querySelectorAll("#rows button")) {
    const row = b.closest("tr");
    const item = state.items.find(x => x.id === Number(row?.dataset.id));
    const owner = item != null && item.usuarioCreadorId === state.userId;
    b.hidden = !owner;
    b.disabled = state.busy || state.editing !== null || !owner;
  }
}

function resetForm() {
  state.editing = null;
  $("eventForm").reset();
  $("editorMode").textContent = "NUEVO EVENTO";
  $("formTitle").textContent = "Prepare un encuentro";
  $("save").textContent = "Crear evento";
  $("cancel").hidden = true;
  clearErrors();
}

function clearSession() {
  state.sequence++;
  loadController?.abort();
  clearTimeout(searchTimer);
  clearTimeout(expiryTimer);
  state.token = "";
  state.user = "";
  state.userId = null;
  state.items = [];
  state.total = 0;
  state.pages = 0;
  state.page = 1;
  state.loading = false;
  $("password").value = "";
  $("search").value = "";
  $("filterDate").value = "";
  resetForm();
  if ($("deleteDialog").open) $("deleteDialog").close();
  render();
}
async function request(path, {
  auth = true,
  signal,
  ...options
} = {}) {
  const abort = new AbortController();
  const timer = setTimeout(() => abort.abort(), 12000);
  const onAbort = () => abort.abort();
  signal?.addEventListener("abort", onAbort, {
    once: true
  });
  if (signal?.aborted) abort.abort();
  try {
    const response = await fetch("/api" + path, {
      ...options,
      headers: {
        ...(options.body ? {
          "Content-Type": "application/json"
        } : {}),
        ...(auth ? {
          Authorization: "Bearer " + state.token
        } : {})
      },
      cache: "no-store",
      signal: abort.signal
    });
    const data = response.status === 204 ? null : await response.json().catch(() => null);
    if (!response.ok) {
      if (response.status === 401 && auth) {
        clearSession();
        message("Su sesión venció o no es válida. Inicie sesión nuevamente.", true);
      }
      let text = data?.detail || data?.title || "No fue posible completar la solicitud.";
      if (data?.errors) text += "\n" + [...new Set(Object.values(data.errors).flat())].join("\n");
      throw new ApiError(text, response.status, data?.errors);
    }
    return data;
  } catch (e) {
    if (signal?.aborted) {
      e.cancelled = true;
      throw e;
    }
    if (e instanceof ApiError) throw e;
    throw new ApiError(e.name === "AbortError" ? "La solicitud tardó demasiado. Intente nuevamente." : "No se pudo conectar con el servidor. Compruebe que la aplicación esté ejecutándose.");
  } finally {
    clearTimeout(timer);
    signal?.removeEventListener("abort", onAbort);
  }
}

function formatDate(date) {
  return new Intl.DateTimeFormat("es-CR", {
    day: "2-digit",
    month: "short",
    year: "numeric",
    timeZone: "UTC"
  }).format(new Date(date + "T00:00:00Z"));
}

function render() {
  $("rows").replaceChildren();
  $("eventsTable").hidden = state.items.length === 0;
  $("empty").hidden = state.items.length !== 0;
  $("empty").textContent = $("search").value || $("filterDate").value ? "No se encontraron eventos con estos filtros." : "Aún no hay eventos. Cree el primero.";
  $("resultCount").textContent = state.total + " evento" + (state.total === 1 ? "" : "s") + " encontrado" + (state.total === 1 ? "" : "s");
  $("pageLabel").textContent = state.pages ? `Página ${state.page} de ${state.pages}` : "Sin páginas";
  for (const event of state.items) {
    const row = document.createElement("tr");
    row.dataset.id = event.id;
    const info = document.createElement("td");
    const name = document.createElement("strong");
    name.className = "event-name";
    name.textContent = event.nombre;
    const description = document.createElement("span");
    description.className = "event-description";
    description.textContent = event.descripcion || "Sin descripción";
    const place = document.createElement("span");
    place.className = "event-place";
    place.textContent = event.lugar || "Lugar por definir";
    info.append(name, description, place);
    const date = document.createElement("td");
    date.className = "event-date";
    date.textContent = formatDate(event.fecha);
    const actions = document.createElement("td");
    const group = document.createElement("div");
    group.className = "row-actions";
    for (const [action, label, style] of [
        ["edit", "Editar", "secondary"],
        ["delete", "Eliminar", "danger"]
      ]) {
      const b = document.createElement("button");
      b.type = "button";
      b.textContent = label;
      b.dataset.action = action;
      b.className = style;
      group.append(b);
    }
    actions.append(group);
    row.append(info, date, actions);
    $("rows").append(row);
  }
  controls();
}
async function config() {
  const data = await request("/configuracion", {
    auth: false
  });
  state.today = data.fechaActual;
  $("fecha").min = state.today;
  $("todayLabel").textContent = formatDate(state.today);
}
async function loadEvents() {
  const seq = ++state.sequence;
  loadController?.abort();
  loadController = new AbortController();
  state.loading = true;
  controls();
  const query = new URLSearchParams({
    page: String(state.page),
    pageSize: String(state.pageSize)
  });
  if ($("search").value.trim()) query.set("nombre", $("search").value.trim());
  if ($("filterDate").value) query.set("fecha", $("filterDate").value);
  try {
    const data = await request("/eventos?" + query, {
      signal: loadController.signal
    });
    if (seq !== state.sequence) return;
    state.items = data.items;
    state.total = data.total;
    state.page = data.page;
    state.pages = data.totalPages;
    $("sync").textContent = "Lista sincronizada mediante Ajax. " + new Date().toLocaleTimeString("es-CR");
    $("message").hidden = true;
    render();
    return true;
  } catch (e) {
    if (seq === state.sequence && !e.cancelled) {
      $("sync").textContent = "No se pudo actualizar la lista. Intente nuevamente.";
      showError(e);
    }
  } finally {
    if (seq === state.sequence) {
      state.loading = false;
      controls();
    }
  }
}
async function run(action) {
  if (state.busy) return;
  state.busy = true;
  $("message").hidden = true;
  controls();
  try {
    await action();
  } catch (e) {
    showError(e);
  } finally {
    state.busy = false;
    controls();
  }
}
$("loginForm").addEventListener("submit", event => {
  event.preventDefault();
  if (!$("usuario").value.trim() || !$("password").value) {
    message("Ingrese su usuario y contraseña.", true);
    return;
  }
  run(async () => {
    const data = await request("/auth/login", {
      auth: false,
      method: "POST",
      body: JSON.stringify({
        usuario: $("usuario").value.trim(),
        password: $("password").value
      })
    });
    state.token = data.accessToken;
    state.user = data.usuario;
    state.userId = data.usuarioId;
    $("password").value = "";
    expiryTimer = setTimeout(() => {
      clearSession();
      message("Su sesión venció. Inicie sesión nuevamente.", true);
    }, Math.max(0, new Date(data.expiresAt).getTime() - Date.now()));
    await config();
    const loaded = await loadEvents();
    if (state.token && loaded) message("Sesión iniciada. Ya puede gestionar sus eventos.");
  });
});
$("logout").addEventListener("click", () => {
  clearSession();
  $("message").hidden = true;
});
$("eventForm").addEventListener("submit", event => {
  event.preventDefault();
  clearErrors();
  const input = {
    nombre: $("nombre").value.trim(),
    fecha: $("fecha").value,
    lugar: $("lugar").value.trim(),
    descripcion: $("descripcion").value.trim()
  };
  const errors = {};
  if (!input.nombre) errors.Nombre = ["El nombre del evento es obligatorio."];
  if (!input.fecha || input.fecha < state.today) errors.Fecha = ["Seleccione hoy o una fecha posterior en Costa Rica."];
  if (input.nombre.length > 120) errors.Nombre = ["El nombre admite como máximo 120 caracteres."];
  if (input.descripcion.length > 2000) errors.Descripcion = ["La descripción admite hasta 2000 caracteres."];
  if (input.lugar.length > 160) errors.Lugar = ["El lugar admite hasta 160 caracteres."];
  if (Object.keys(errors).length) {
    showError(new ApiError("Revise los campos indicados antes de guardar.", 400, errors));
    return;
  }
  const id = state.editing;
  run(async () => {
    await request("/eventos" + (id === null ? "" : "/" + id), {
      method: id === null ? "POST" : "PUT",
      body: JSON.stringify(input)
    });
    resetForm();
    state.page = 1;
    const loaded = await loadEvents();
    if (state.token && loaded) message(id === null ? "Evento creado correctamente." : "Evento actualizado correctamente.");
  });
});
$("cancel").addEventListener("click", () => {
  resetForm();
  $("message").hidden = true;
  controls();
});
$("rows").addEventListener("click", event => {
  const button = event.target.closest("button[data-action]");
  if (!button || state.busy) return;
  const id = Number(button.closest("tr").dataset.id);
  if (button.dataset.action === "edit") run(async () => {
    const data = await request("/eventos/" + id);
    state.editing = id;
    for (const key of ["nombre", "descripcion", "fecha", "lugar"]) $(key).value = data[key];
    $("editorMode").textContent = "EDITAR EVENTO";
    $("formTitle").textContent = "Actualice su encuentro";
    $("save").textContent = "Guardar cambios";
    $("cancel").hidden = false;
    clearErrors();
    $("nombre").focus();
  });
  else {
    state.deleting = id;
    $("deleteName").textContent = state.items.find(x => x.id === id)?.nombre || "Evento seleccionado";
    $("deleteDialog").showModal();
  }
});
$("cancelDelete").addEventListener("click", () => {
  $("deleteDialog").close();
  state.deleting = null;
});
$("confirmDelete").addEventListener("click", () => {
  const id = state.deleting;
  state.deleting = null;
  $("deleteDialog").close();
  if (id === null) return;
  run(async () => {
    await request("/eventos/" + id, {
      method: "DELETE"
    });
    const loaded = await loadEvents();
    if (state.token && loaded) message("Evento eliminado correctamente.");
  });
});
$("refresh").addEventListener("click", () => {
  clearTimeout(searchTimer);
  loadEvents();
});
$("search").addEventListener("input", () => {
  clearTimeout(searchTimer);
  state.page = 1;
  searchTimer = setTimeout(loadEvents, 350);
});
$("filterDate").addEventListener("input", () => {
  clearTimeout(searchTimer);
  state.page = 1;
  loadEvents();
});
$("clearFilters").addEventListener("click", () => {
  $("search").value = "";
  $("filterDate").value = "";
  state.page = 1;
  clearTimeout(searchTimer);
  loadEvents();
});
$("pageSize").addEventListener("change", () => {
  state.pageSize = Number($("pageSize").value);
  state.page = 1;
  loadEvents();
});
$("previous").addEventListener("click", () => {
  if (state.page > 1) {
    state.page--;
    loadEvents();
  }
});
$("next").addEventListener("click", () => {
  if (state.page < state.pages) {
    state.page++;
    loadEvents();
  }
});
render();
config().catch(showError);
