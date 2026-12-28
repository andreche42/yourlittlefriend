import { DurableObject } from "cloudflare:workers";

// conta le persone che hanno detto sì a "contami" nell'app. gira su Cloudflare Workers (piano gratis).
//   GET    /persone    quante sono: {"persone": 12}
//   POST   /persone    {"codice": "..."} aggiunge una persona
//   DELETE /persone    {"codice": "..."} la toglie
//   GET    /badge.svg  il badge per la repo (?lang=en per l'inglese)
// di ogni persona si salva solo il codice casuale inventato dall'app: niente indirizzo, data, versione o altro.

const CODICE = /^[0-9a-f]{32}$/;
const PER_INDIRIZZO = 10;    // persone nuove dalla stessa connessione in un'ora
const PER_GIORNO = 1000;     // persone nuove in un giorno, in tutto: un freno a chi volesse gonfiare il numero
const ORA = 3600_000;

export class Contatore extends DurableObject {
  constructor(ctx, env) {
    super(ctx, env);
    this.sql = ctx.storage.sql;
    this.sql.exec("CREATE TABLE IF NOT EXISTS persone (codice TEXT PRIMARY KEY) WITHOUT ROWID");
    this.sql.exec("CREATE TABLE IF NOT EXISTS oggi (id INTEGER PRIMARY KEY CHECK (id = 1), giorno TEXT, nuove INTEGER)");
    this.totale = this.sql.exec("SELECT COUNT(*) AS n FROM persone").one().n;
    this.recenti = new Map();   // indirizzo -> orari delle ultime aggiunte. sta solo in memoria, non viene mai salvato
  }

  quante() { return this.totale; }

  // false = troppe richieste, l'app riprova al prossimo avvio
  aggiungi(codice, indirizzo) {
    if (this.sql.exec("SELECT 1 FROM persone WHERE codice = ?", codice).toArray().length) return true;

    const ora = Date.now();
    for (const [chi, orari] of this.recenti) if (ora - orari.at(-1) > ORA) this.recenti.delete(chi);
    const orari = (this.recenti.get(indirizzo) ?? []).filter(t => ora - t < ORA);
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
}

// chi ha un indirizzo IPv6 ne ha miliardi: vale solo la prima metà, quella della sua connessione
function connessione(ip) {
  if (!ip.includes(":")) return ip;
  const [prima, dopo] = ip.split("::");
  const a = prima ? prima.split(":") : [], b = dopo ? dopo.split(":") : [];
  const tutti = dopo === undefined ? a : [...a, ...Array(Math.max(0, 8 - a.length - b.length)).fill("0"), ...b];
  return tutti.slice(0, 4).join(":");
}

// stesse misure e stesso aspetto degli altri badge del README (shields.io, stile "flat"), con l'icona a sinistra
const LARGHEZZE = { utenti: 32.2, users: 29.7 };   // in Verdana 11, come fa shields
function badge(quante, inglese) {
  const etichetta = inglese ? "users" : "utenti";
  const numero = quante === null ? "?" : quante.toLocaleString(inglese ? "en" : "it");
  const largaE = LARGHEZZE[etichetta], largoN = [...numero].reduce((t, c) => t + (/\d/.test(c) ? 7 : 4), 0);
  const a = Math.round(largaE + 27), tot = a + Math.round(largoN + 10);
  const scritta = (x, s, l) => ["150\" fill=\"#010101\" fill-opacity=\".3\" aria-hidden=\"true", "140"]
    .map(y => `<text x="${x * 10}" y="${y}" transform="scale(.1)" textLength="${l * 10}">${s}</text>`).join("");
  return `<svg xmlns="http://www.w3.org/2000/svg" width="${tot}" height="20" role="img" aria-label="${etichetta}: ${numero}"><title>${etichetta}: ${numero}</title><linearGradient id="s" x2="0" y2="100%"><stop offset="0" stop-color="#bbb" stop-opacity=".1"/><stop offset="1" stop-opacity=".1"/></linearGradient><clipPath id="r"><rect width="${tot}" height="20" rx="3" fill="#fff"/></clipPath><g clip-path="url(#r)"><rect width="${a}" height="20" fill="#555"/><rect x="${a}" width="${tot - a}" height="20" fill="#3a6bff"/><rect width="${tot}" height="20" fill="url(#s)"/></g><g fill="#fff"><circle cx="10" cy="7.2" r="2.7"/><path d="M4.8 15.6a5.2 4.7 0 0 1 10.4 0z"/><path d="M14.2 4.7a2.4 2.4 0 1 1 0 4.7 4 4 0 0 0 0-4.7zM15.2 10.5a4.6 4.4 0 0 1 3.6 4.4h-2a6.6 6.6 0 0 0-1.6-4.4z"/></g><g fill="#fff" text-anchor="middle" font-family="Verdana,Geneva,DejaVu Sans,sans-serif" text-rendering="geometricPrecision" font-size="110">${scritta(21.5 + largaE / 2, etichetta, largaE)}${scritta(a + (tot - a) / 2, numero, largoN)}</g></svg>`;
}

export default {
  async fetch(req, env) {
    const url = new URL(req.url);
    const contatore = env.CONTATORE.getByName("persone");

    if (url.pathname === "/badge.svg" && req.method === "GET") {
      let quante = null;
      try { quante = await contatore.quante(); } catch { }   // il badge si vede lo stesso, con un punto di domanda
      return new Response(badge(quante, url.searchParams.get("lang") === "en"), {
        // senza "no-cache" GitHub terrebbe da parte il numero vecchio
        headers: { "content-type": "image/svg+xml; charset=utf-8", "cache-control": "no-cache, no-store, max-age=0" }
      });
    }

    if (url.pathname !== "/persone") return new Response("non c'è niente qui", { status: 404 });

    if (req.method === "GET")
      return Response.json({ persone: await contatore.quante() }, { headers: { "access-control-allow-origin": "*", "cache-control": "no-store" } });

    if (req.method !== "POST" && req.method !== "DELETE") return new Response(null, { status: 405 });
    // solo json: così la pagina di un altro sito non può far aggiungere persone ai suoi visitatori
    if (!req.headers.get("content-type")?.startsWith("application/json")) return new Response(null, { status: 415 });
    if (Number(req.headers.get("content-length") ?? 9999) > 200) return new Response(null, { status: 413 });
    let codice;
    try { codice = (await req.json()).codice; } catch { }
    if (typeof codice !== "string" || !CODICE.test(codice)) return new Response(null, { status: 400 });

    if (req.method === "DELETE") { await contatore.togli(codice); return new Response(null, { status: 204 }); }
    const ok = await contatore.aggiungi(codice, connessione(req.headers.get("cf-connecting-ip") ?? ""));
    return new Response(null, { status: ok ? 204 : 429 });
  }
};
