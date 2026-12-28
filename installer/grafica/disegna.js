// ridisegna le immagini dell'installer (sono già pronte nella cartella: serve solo se si cambia la grafica).
//   node installer/grafica/disegna.js      (vuole playwright con chromium)
// colori e misure sono quelli del tema "Notte" (Theme.cs) e dell'omino (Mascot.xaml). tutto è a 3x: l'installer rimpicciolisce
const { chromium } = require('playwright');
const path = require('path');

const WIN = '#0F0F0F', CARD = '#1F1F1F', PANEL = '#2B2B2B', HOVER = '#494949', ACCENT = '#3A6BFF', ACCENT_HOVER = '#345DDB';
const FG = '#FFFFFF', DIM = '#999999', BODY = '#F4F4F4', EYE = '#222222';
const out = {};

const svg = (w, h, inner, bg) => ({ w, h, s: `<svg xmlns="http://www.w3.org/2000/svg" width="${w}" height="${h}" viewBox="0 0 ${w} ${h}">${bg ? `<rect width="${w}" height="${h}" fill="${bg}"/>` : ''}${inner}</svg>` });
const rr = (x, y, w, h, r, fill, extra = '') => `<rect x="${x}" y="${y}" width="${w}" height="${h}" rx="${r}" fill="${fill}" ${extra}/>`;

// schede, pulsanti e interruttori: trasparenti, lo sfondo lo mette l'installer
out['scheda'] = svg(500, 56, rr(0, 0, 500, 56, 10, CARD), WIN);
out['scheda-alta'] = svg(500, 92, rr(0, 0, 500, 92, 10, CARD), WIN);
for (const [n, c, h] of [['pieno', ACCENT, ACCENT_HOVER], ['grigio', PANEL, HOVER]]) {
  out[`tasto-${n}`] = svg(120, 34, rr(0, 0, 120, 34, 12, c));
  out[`tasto-${n}-su`] = svg(120, 34, rr(0, 0, 120, 34, 12, h));
  out[`scelta-${n}`] = svg(78, 31, rr(0, 0, 78, 31, 8, c));
  out[`scelta-${n}-su`] = svg(78, 31, rr(0, 0, 78, 31, 8, n === 'pieno' ? c : h));
}
const sw = (on, line) => svg(46, 24, on
  ? rr(0, 0, 46, 24, 12, ACCENT) + `<circle cx="35" cy="12" r="6" fill="${BODY}"/>`
  : rr(.75, .75, 44.5, 22.5, 11.25, 'none', `stroke="${line}" stroke-width="1.5"`) + `<circle cx="11" cy="12" r="6" fill="${DIM}"/>`);
out['acceso'] = sw(true);
out['spento'] = sw(false, DIM);
out['spento-su'] = sw(false, FG);
out['punta-piena'] = svg(10, 10, `<circle cx="5" cy="5" r="5" fill="${ACCENT}"/>`, CARD);
out['punta-avanti'] = svg(10, 10, `<path d="M0,0 H5 A5,5 0 0 1 5,10 H0 Z" fill="${ACCENT}"/>`, PANEL);
out['punta-vuota'] = svg(10, 10, `<circle cx="5" cy="5" r="5" fill="${PANEL}"/>`, CARD);

// l'omino, disegnato come in Mascot.xaml
const oval = (cx, cy, rx, ry, f) => `<ellipse cx="${cx}" cy="${cy}" rx="${rx}" ry="${ry}" fill="${f}"/>`;
function mascot({ blink = 1, arm = -35, happy = false, cheeks = 0, maw = null, y = 0, sy = 1, rot = 0, eyeY = 0, bits = '' }) {
  const eyes = happy
    ? `<g fill="none" stroke="${EYE}" stroke-width="3" stroke-linecap="round"><path d="M36,52 Q40,43 44,52"/><path d="M56,52 Q60,43 64,52"/></g>`
    : `<g transform="translate(0 ${eyeY}) translate(0 49) scale(1 ${blink}) translate(0 -49)">${oval(40, 49, 2.5, 4, EYE)}${oval(60, 49, 2.5, 4, EYE)}</g>`;
  const mouth = maw ? `<g transform="translate(50 61) scale(${maw[0]} ${maw[1]}) translate(-50 -61)">${oval(50, 61, 11.5, 8.5, '#4A1420')}${oval(50, 66, 7, 3.2, '#FF7B8E')}</g>` : '';
  return `<g transform="translate(0 ${y}) translate(50 80) rotate(${rot}) scale(1 ${sy}) translate(-50 -80)">
    ${rr(22, 28, 56, 42, 16, BODY)}<circle cx="13" cy="67" r="5" fill="${BODY}"/>
    <g transform="rotate(${arm} 86 29)">${rr(79, 26, 14, 6, 3, BODY)}</g>
    ${eyes}<g opacity="${cheeks}">${oval(31.5, 57.5, 4.5, 2.5, '#FF9DB0')}${oval(68.5, 57.5, 4.5, 2.5, '#FF9DB0')}</g>${mouth}${bits}</g>`;
}
// il notch nero attaccato in alto, con gli angoli bassi tondi, e l'omino dentro
const NOTCH = `<path d="M10,-2 H230 V100 A26,26 0 0 1 204,126 H36 A26,26 0 0 1 10,100 Z" fill="#000" stroke="${PANEL}" stroke-width="1.5"/>`;
const scene = (m, over = '') => svg(240, 130, `${NOTCH}<g transform="translate(57.5 10) scale(1.25)">${m}${over}</g>`, WIN);
const num = i => String(i).padStart(2, '0');

// a riposo: 0 fermo, 1-2 sbatte gli occhi, 3-8 saluta
out['omino-00'] = scene(mascot({}));
out['omino-01'] = scene(mascot({ blink: .45 }));
out['omino-02'] = scene(mascot({ blink: .1 }));
[-50, -72, -88, -70, -48, -30].forEach((a, i) => out[`omino-${num(3 + i)}`] = scene(mascot({ arm: a, happy: true, cheeks: .8, rot: [1, 2, 3, 2, 1, 0][i] })));

// 9-16 il foglio cade e la bocca si apre, 17-24 mastica
const sheet = (y, k) => `<g transform="translate(50 ${y}) scale(${k}) rotate(${(y - 20) / 6})"><path d="M-9,-12 H4 L9,-7 V12 H-9 Z" fill="${ACCENT}"/><path d="M4,-12 V-7 H9 Z" fill="#9DB6FF"/><g fill="${BODY}">${rr(-5.5, -3, 11, 1.8, .9, BODY)}${rr(-5.5, 1.4, 11, 1.8, .9, BODY)}${rr(-5.5, 5.8, 7, 1.8, .9, BODY)}</g></g>`;
for (let i = 0; i < 8; i++) {
  const t = i / 7, o = Math.min(1, .25 + t);
  out[`omino-${num(9 + i)}`] = scene(mascot({ maw: [o, o], eyeY: -3 * o }), sheet(-14 + 72 * t * t, 1 - .55 * t * t));
}
for (let i = 0; i < 8; i++) {
  const open = i % 2, bits = [0, 1, 2].map(j => { const t = (i / 8 + j / 3) % 1, s = j % 2 ? 1 : -1; return `<circle cx="${50 + s * (6 + 18 * t)}" cy="${65 + 24 * t * t}" r="1.8" fill="${ACCENT}" opacity="${t > .8 ? .4 : 1}"/>`; }).join('');
  out[`omino-${num(17 + i)}`] = scene(mascot({ happy: true, cheeks: 1, maw: open ? [.62, .55] : [.5, .14], sy: open ? 1.02 : .95, bits }));
}
// 25-32 contento: saltella col braccio in alto
for (let i = 0; i < 8; i++) {
  const p = Math.sin(Math.PI * i / 7);
  out[`omino-${num(25 + i)}`] = scene(mascot({ happy: true, cheeks: 1, y: -9 * p, sy: i === 0 || i === 7 ? .95 : 1, arm: -40 - 45 * p, rot: 3 * Math.sin(2 * Math.PI * i / 7) }));
}
// l'omino da solo: la finestra che si vede quando si disinstalla
out['omino-piccolo'] = svg(58, 58, `<g transform="translate(1 1) scale(.56)">${mascot({})}</g>`);

(async () => {
  const b = await chromium.launch();
  const p = await b.newPage({ deviceScaleFactor: 3 });
  for (const [name, { w, h, s }] of Object.entries(out)) {
    await p.setViewportSize({ width: w, height: h });
    await p.setContent(`<style>*{margin:0}svg{display:block}</style>${s}`);
    await p.screenshot({ path: path.join(__dirname, name + '.png'), omitBackground: true });
  }
  await b.close();
})();
