var __defProp = Object.defineProperty;
var __name = (target, value) => __defProp(target, "name", { value, configurable: true });

// index.js
import { DurableObject } from "cloudflare:workers";
var CODICE = /^[0-9a-f]{32}$/;
var PER_INDIRIZZO = 10;
var PER_GIORNO = 1e3;
var ORA = 36e5;
var Contatore = class extends DurableObject {
  static {
    __name(this, "Contatore");
  }
  constructor(ctx, env) {
    super(ctx, env);
    this.sql = ctx.storage.sql;
    this.sql.exec("CREATE TABLE IF NOT EXISTS persone (codice TEXT PRIMARY KEY) WITHOUT ROWID");
    this.sql.exec("CREATE TABLE IF NOT EXISTS oggi (id INTEGER PRIMARY KEY CHECK (id = 1), giorno TEXT, nuove INTEGER)");
    this.totale = this.sql.exec("SELECT COUNT(*) AS n FROM persone").one().n;
    this.recenti = /* @__PURE__ */ new Map();
  }
  quante() {
    return this.totale;
  }
  // false = troppe richieste, l'app riprova al prossimo avvio
  aggiungi(codice, indirizzo) {
    if (this.sql.exec("SELECT 1 FROM persone WHERE codice = ?", codice).toArray().length) return true;
    const ora = Date.now();
    for (const [chi, orari2] of this.recenti) if (ora - orari2.at(-1) > ORA) this.recenti.delete(chi);
    const orari = (this.recenti.get(indirizzo) ?? []).filter((t) => ora - t < ORA);
    if (orari.length >= PER_INDIRIZZO) return false;
    const giorno = new Date(ora).toISOString().slice(0, 10);
    const oggi = this.sql.exec("SELECT giorno, nuove FROM oggi").toArray()[0];
    const nuove = oggi?.giorno === giorno ? oggi.nuove : 0;
    if (nuove >= PER_GIORNO) return false;
    this.sql.exec("INSERT INTO persone (codice) VALUES (?)", codice);
    this.sql.exec("INSERT OR REPLACE INTO oggi (id, giorno, nuove) VALUES (1, ?, ?)", giorno, nuove + 1);
    this.recenti.set(indirizzo, [...orari, ora]);
    this.totale++;
    return true;
  }
  togli(codice) {
    this.totale -= this.sql.exec("DELETE FROM persone WHERE codice = ? RETURNING codice", codice).toArray().length;
  }
};
function connessione(ip) {
  if (!ip.includes(":")) return ip;
  const [prima, dopo] = ip.split("::");
  const a = prima ? prima.split(":") : [], b = dopo ? dopo.split(":") : [];
  const tutti = dopo === void 0 ? a : [...a, ...Array(Math.max(0, 8 - a.length - b.length)).fill("0"), ...b];
  return tutti.slice(0, 4).join(":");
}
__name(connessione, "connessione");
function badge(quante, inglese) {
  const etichetta = inglese ? "users" : "utenti";
  const numero = quante === null ? "?" : quante.toLocaleString(inglese ? "en" : "it");
  const a = 12 + etichetta.length * 6.6, b = 12 + numero.length * 7, tot = Math.round(a + b);
  const scritta = /* @__PURE__ */ __name((x, s) => `<text x="${x}" y="15" fill="#010101" fill-opacity=".3" aria-hidden="true">${s}</text><text x="${x}" y="14">${s}</text>`, "scritta");
  return `<svg xmlns="http://www.w3.org/2000/svg" width="${tot}" height="20" role="img" aria-label="${etichetta}: ${numero}"><title>${etichetta}: ${numero}</title><linearGradient id="s" x2="0" y2="100%"><stop offset="0" stop-color="#bbb" stop-opacity=".1"/><stop offset="1" stop-opacity=".1"/></linearGradient><clipPath id="r"><rect width="${tot}" height="20" rx="3" fill="#fff"/></clipPath><g clip-path="url(#r)"><rect width="${a}" height="20" fill="#555"/><rect x="${a}" width="${tot - a}" height="20" fill="#3a6bff"/><rect width="${tot}" height="20" fill="url(#s)"/></g><g fill="#fff" text-anchor="middle" font-family="Verdana,Geneva,DejaVu Sans,sans-serif" font-size="11">${scritta(a / 2, etichetta)}${scritta(a + (tot - a) / 2, numero)}</g></svg>`;
}
__name(badge, "badge");
var index_default = {
  async fetch(req, env) {
    const url = new URL(req.url);
    const contatore = env.CONTATORE.getByName("persone");
    if (url.pathname === "/badge.svg" && req.method === "GET") {
      let quante = null;
      try {
        quante = await contatore.quante();
      } catch {
      }
      return new Response(badge(quante, url.searchParams.get("lang") === "en"), {
        // senza "no-cache" GitHub terrebbe da parte il numero vecchio
        headers: { "content-type": "image/svg+xml; charset=utf-8", "cache-control": "no-cache, no-store, max-age=0" }
      });
    }
    if (url.pathname !== "/persone") return new Response("non c'\xE8 niente qui", { status: 404 });
    if (req.method === "GET")
      return Response.json({ persone: await contatore.quante() }, { headers: { "access-control-allow-origin": "*", "cache-control": "no-store" } });
    if (req.method !== "POST" && req.method !== "DELETE") return new Response(null, { status: 405 });
    if (!req.headers.get("content-type")?.startsWith("application/json")) return new Response(null, { status: 415 });
    if (Number(req.headers.get("content-length") ?? 9999) > 200) return new Response(null, { status: 413 });
    let codice;
    try {
      codice = (await req.json()).codice;
    } catch {
    }
    if (typeof codice !== "string" || !CODICE.test(codice)) return new Response(null, { status: 400 });
    if (req.method === "DELETE") {
      await contatore.togli(codice);
      return new Response(null, { status: 204 });
    }
    const ok = await contatore.aggiungi(codice, connessione(req.headers.get("cf-connecting-ip") ?? ""));
    return new Response(null, { status: ok ? 204 : 429 });
  }
};

// ../../../../tmp/w/node_modules/wrangler/templates/middleware/middleware-ensure-req-body-drained.ts
var drainBody = /* @__PURE__ */ __name(async (request, env, _ctx, middlewareCtx) => {
  try {
    return await middlewareCtx.next(request, env);
  } finally {
    try {
      if (request.body !== null && !request.bodyUsed) {
        const reader = request.body.getReader();
        while (!(await reader.read()).done) {
        }
      }
    } catch (e) {
      console.error("Failed to drain the unused request body.", e);
    }
  }
}, "drainBody");
var middleware_ensure_req_body_drained_default = drainBody;

// ../../../../tmp/w/node_modules/wrangler/templates/middleware/middleware-miniflare3-json-error.ts
function reduceError(e) {
  return {
    name: e?.name,
    message: e?.message ?? String(e),
    stack: e?.stack,
    cause: e?.cause === void 0 ? void 0 : reduceError(e.cause)
  };
}
__name(reduceError, "reduceError");
var jsonError = /* @__PURE__ */ __name(async (request, env, _ctx, middlewareCtx) => {
  try {
    return await middlewareCtx.next(request, env);
  } catch (e) {
    const error = reduceError(e);
    const body = JSON.stringify(error);
    const headers = {
      "Content-Type": "application/json",
      "MF-Experimental-Error-Stack": "true"
    };
    const encoded = encodeURIComponent(body);
    if (encoded.length <= 8192) {
      headers["MF-Experimental-Error-Stack-Payload"] = encoded;
    }
    return new Response(body, { status: 500, headers });
  }
}, "jsonError");
var middleware_miniflare3_json_error_default = jsonError;

// .wrangler/tmp/bundle-tVZPDi/middleware-insertion-facade.js
var __INTERNAL_WRANGLER_MIDDLEWARE__ = [
  middleware_ensure_req_body_drained_default,
  middleware_miniflare3_json_error_default
];
var middleware_insertion_facade_default = index_default;

// ../../../../tmp/w/node_modules/wrangler/templates/middleware/common.ts
var __facade_middleware__ = [];
function __facade_register__(...args) {
  __facade_middleware__.push(...args.flat());
}
__name(__facade_register__, "__facade_register__");
function __facade_invokeChain__(request, env, ctx, dispatch, middlewareChain) {
  const [head, ...tail] = middlewareChain;
  const middlewareCtx = {
    dispatch,
    next(newRequest, newEnv) {
      return __facade_invokeChain__(newRequest, newEnv, ctx, dispatch, tail);
    }
  };
  return head(request, env, ctx, middlewareCtx);
}
__name(__facade_invokeChain__, "__facade_invokeChain__");
function __facade_invoke__(request, env, ctx, dispatch, finalMiddleware) {
  return __facade_invokeChain__(request, env, ctx, dispatch, [
    ...__facade_middleware__,
    finalMiddleware
  ]);
}
__name(__facade_invoke__, "__facade_invoke__");

// .wrangler/tmp/bundle-tVZPDi/middleware-loader.entry.ts
var __Facade_ScheduledController__ = class ___Facade_ScheduledController__ {
  constructor(scheduledTime, cron, noRetry) {
    this.scheduledTime = scheduledTime;
    this.cron = cron;
    this.#noRetry = noRetry;
  }
  scheduledTime;
  cron;
  static {
    __name(this, "__Facade_ScheduledController__");
  }
  #noRetry;
  noRetry() {
    if (!(this instanceof ___Facade_ScheduledController__)) {
      throw new TypeError("Illegal invocation");
    }
    this.#noRetry();
  }
};
function wrapExportedHandler(worker) {
  if (__INTERNAL_WRANGLER_MIDDLEWARE__ === void 0 || __INTERNAL_WRANGLER_MIDDLEWARE__.length === 0) {
    return worker;
  }
  for (const middleware of __INTERNAL_WRANGLER_MIDDLEWARE__) {
    __facade_register__(middleware);
  }
  const fetchDispatcher = /* @__PURE__ */ __name(function(request, env, ctx) {
    if (worker.fetch === void 0) {
      throw new Error("Handler does not export a fetch() function.");
    }
    return worker.fetch(request, env, ctx);
  }, "fetchDispatcher");
  return {
    ...worker,
    fetch(request, env, ctx) {
      const dispatcher = /* @__PURE__ */ __name(function(type, init) {
        if (type === "scheduled" && worker.scheduled !== void 0) {
          const controller = new __Facade_ScheduledController__(
            Date.now(),
            init.cron ?? "",
            () => {
            }
          );
          return worker.scheduled(controller, env, ctx);
        }
      }, "dispatcher");
      return __facade_invoke__(request, env, ctx, dispatcher, fetchDispatcher);
    }
  };
}
__name(wrapExportedHandler, "wrapExportedHandler");
function wrapWorkerEntrypoint(klass) {
  if (__INTERNAL_WRANGLER_MIDDLEWARE__ === void 0 || __INTERNAL_WRANGLER_MIDDLEWARE__.length === 0) {
    return klass;
  }
  for (const middleware of __INTERNAL_WRANGLER_MIDDLEWARE__) {
    __facade_register__(middleware);
  }
  return class extends klass {
    #fetchDispatcher = /* @__PURE__ */ __name((request, env, ctx) => {
      this.env = env;
      this.ctx = ctx;
      if (super.fetch === void 0) {
        throw new Error("Entrypoint class does not define a fetch() function.");
      }
      return super.fetch(request);
    }, "#fetchDispatcher");
    #dispatcher = /* @__PURE__ */ __name((type, init) => {
      if (type === "scheduled" && super.scheduled !== void 0) {
        const controller = new __Facade_ScheduledController__(
          Date.now(),
          init.cron ?? "",
          () => {
          }
        );
        return super.scheduled(controller);
      }
    }, "#dispatcher");
    fetch(request) {
      return __facade_invoke__(
        request,
        this.env,
        this.ctx,
        this.#dispatcher,
        this.#fetchDispatcher
      );
    }
  };
}
__name(wrapWorkerEntrypoint, "wrapWorkerEntrypoint");
var WRAPPED_ENTRY;
if (typeof middleware_insertion_facade_default === "object") {
  WRAPPED_ENTRY = wrapExportedHandler(middleware_insertion_facade_default);
} else if (typeof middleware_insertion_facade_default === "function") {
  WRAPPED_ENTRY = wrapWorkerEntrypoint(middleware_insertion_facade_default);
}
var middleware_loader_entry_default = WRAPPED_ENTRY;
export {
  Contatore,
  __INTERNAL_WRANGLER_MIDDLEWARE__,
  middleware_loader_entry_default as default
};
//# sourceMappingURL=index.js.map
