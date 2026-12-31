// Provar webbsidan i Chromium: bygger den mot en låtsad GitHub och går igenom den som en besökare. Tar omkring en minut.
//
//     node webb/prov.js                     # säger vad som är fel, om något är det
//     node webb/prov.js --bilder mapp/      # och sparar sidan i bild: dator, telefon och liggande telefon
//
// Kräver Playwright.
"use strict";
const { chromium } = require("playwright");
const { execFile } = require("child_process");
const fs = require("fs"), http = require("http"), os = require("os"), path = require("path");

const ROOT = path.dirname(__dirname);
const val = namn => { const i = process.argv.indexOf(namn); return i < 0 ? null : process.argv[i + 1]; };
const bilder = val("--bilder");
const TYPER = { html: "text/html; charset=utf-8", css: "text/css", js: "text/javascript", jpg: "image/jpeg", png: "image/png", webp: "image/webp", woff2: "font/woff2", mp4: "video/mp4", pdf: "application/pdf" };

const fel = [];
let antal = 0;
function ska(sant, vad) { antal++; if (!sant) { fel.push(vad); console.log("  FEL  " + vad); } }

const REPO = "https://github.com/jerrhagen/hallonkriget";
const fil = (slut, mb) => ({ name: "Hallonkriget-1.2.3-" + slut, size: mb * 1e6, browser_download_url: `${REPO}/releases/download/v1.2.3/Hallonkriget-1.2.3-${slut}` });
const ANDRINGAR = path.join(ROOT, "CHANGELOG.md");
const utgava = (...filer) => ({ tag_name: "v1.2.3", published_at: "2027-01-02T10:00:00Z", html_url: `${REPO}/releases/tag/v1.2.3`, assets: [...filer, fil("handbok.pdf", 6), { name: "kontrollsummor.txt", size: 400, browser_download_url: `${REPO}/releases/download/v1.2.3/kontrollsummor.txt` }] });
const TRE = [fil("windows.zip", 187), fil("mac.zip", 207), fil("linux.tar.gz", 160)];

// Det GitHub svarar på /<fall>. Ett fall som inte finns här svarar 404, som GitHub gör när ingen utgåva är publicerad.
const SVAR = { alla: utgava(...TRE, fil("android.apk", 210)), datorer: utgava(...TRE), halv: utgava(TRE[0]), annans: utgava(...TRE.map(f => ({ ...f, browser_download_url: "https://example.com/" + f.name }))) };
// Samma utgåva med en annan version. 1.2.3 står inte i CHANGELOG.md: de andra fallen är sidan utan lista
const version = v => JSON.parse(JSON.stringify(SVAR.alla).replaceAll("1.2.3", v));
Object.assign(SVAR, { "v0.9.1": version("0.9.1"), "v0.9.2": version("0.9.2") });

// En påhittad CHANGELOG.md med allt som kan gå sönder på vägen till html
const KNEPIG = `# Ändringar

Inledningen ska inte med.

## 1.10.0

- **Hemligt.** Inte utgiven än.

## 1.2.3

Ett stycke
på två rader.

### Under <rubriken>

- **Räfsa & hö.** 3 < 4 <script>alert(1)</script> och \`dotnet test <x> {version}\`.
  Raden går vidare <!--slut--> här.
- *Lutat*, 2 * 3 * 4 och **fet \`kod\` i**.
- Se [hjälpen](https://jerrhagen.github.io/hallonkriget/?a=1&b=2), [koden](https://github.com/jerrhagen/hallonkriget/pull/1), [filen](docs/beslut.md) och [knepet](javascript:alert).

## 1.2.0

## 1.1.0

- Äldst.
`;

const AGENT = {
  windows: "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Safari/537.36",
  mac: "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Safari/605.1.15",
  linux: "Mozilla/5.0 (X11; Linux x86_64; rv:140.0) Gecko/20100101 Firefox/140.0",
  android: "Mozilla/5.0 (Linux; Android 10; K) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/140.0.0.0 Mobile Safari/537.36",
  iphone: "Mozilla/5.0 (iPhone; CPU iPhone OS 18_0 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.0 Mobile/15E148 Safari/604.1",
};

function servera(mapp) {
  return new Promise(klar => {
    const s = http.createServer((fraga, svar) => {
      const vag = decodeURIComponent(new URL(fraga.url, "http://x").pathname);
      if (vag.startsWith("/github/")) {
        const vad = vag.slice(8);
        svar.writeHead(vad === "trasig" ? 500 : SVAR[vad] ? 200 : 404);
        return svar.end(JSON.stringify(SVAR[vad] || {}));
      }
      const f = path.join(mapp, vag.endsWith("/") ? vag + "index.html" : vag);
      if (!fs.existsSync(f)) { svar.writeHead(404); return svar.end(); }
      const stort = fs.statSync(f).size, del = /bytes=(\d+)-(\d*)/.exec(fraga.headers.range || "");
      const fran = del ? +del[1] : 0, till = del && del[2] ? +del[2] : stort - 1;
      svar.writeHead(del ? 206 : 200, { "Content-Type": TYPER[f.split(".").pop()] || "text/plain", "Content-Length": till - fran + 1, "Accept-Ranges": "bytes", ...(del && { "Content-Range": `bytes ${fran}-${till}/${stort}` }) });
      fs.createReadStream(f, { start: fran, end: till }).on("error", () => svar.destroy()).pipe(svar);
    });
    s.listen(0, "127.0.0.1", () => klar([s, `http://127.0.0.1:${s.address().port}`]));
  });
}

const bygg = (ut, ...mer) => new Promise(klar => execFile("python3", [path.join(__dirname, "bygg.py"), ut, ...mer], { env: { ...process.env, NO_PROXY: "127.0.0.1", no_proxy: "127.0.0.1" } },
  (e, stdout, stderr) => klar({ kod: e ? e.code : 0, text: stdout + stderr })));

(async () => {
  const mapp = fs.mkdtempSync(path.join(os.tmpdir(), "webbprov-"));
  const [server, bas] = await servera(mapp);
  const webb = await chromium.launch();
  try {
    // Bygget
    for (const namn of ["alla", "datorer", "ingen"]) {
      const b = await bygg(path.join(mapp, namn), "--svar", `${bas}/github/${namn}`);
      ska(b.kod === 0, `${namn} går att bygga: ${b.text}`);
    }
    for (const namn of ["trasig", "halv", "annans"]) {
      const b = await bygg(path.join(mapp, namn), "--svar", `${bas}/github/${namn}`);
      ska(b.kod === 1 && b.text.includes("::error::") && !fs.existsSync(path.join(mapp, namn)), `${namn} stoppar bygget: ${b.kod} ${b.text}`);
    }

    { // Det nya i versionen: ur den riktiga filen, ur en knepig, och när filen fattas
      fs.writeFileSync(path.join(mapp, "knepig.md"), KNEPIG);
      for (const [namn, svar, ...mer] of [["v0.9.1", "v0.9.1"], ["v0.9.2", "v0.9.2"], ["knepig", "alla", "--andringar", path.join(mapp, "knepig.md")]]) {
        const b = await bygg(path.join(mapp, namn), "--svar", `${bas}/github/${svar}`, ...mer);
        ska(b.kod === 0, `${namn} går att bygga: ${b.text}`);
      }
      const b = await bygg(path.join(mapp, "utan-fil"), "--svar", `${bas}/github/alla`, "--andringar", path.join(mapp, "finns-inte.md"));
      ska(b.kod === 1 && b.text.includes("::error::"), `bygget stoppar när CHANGELOG.md inte finns: ${b.kod} ${b.text}`);
      const flodet = fs.readFileSync(path.join(ROOT, ".github/workflows/webbsidan.yml"), "utf8");
      ska(/sparse-checkout: \|[\s\S]*?^ +\/CHANGELOG\.md$/m.test(flodet), "flödet Webbsidan hämtar CHANGELOG.md");
    }

    { // Filmens fil: det som varje telefon kan spela, och registret först, så att den börjar innan allt är hämtat
      const film = fs.readFileSync(path.join(mapp, "alla", "filmen.mp4")), borjan = film.indexOf("moov"), slut = film.indexOf("mdat"), register = film.subarray(borjan, slut > borjan ? slut : undefined);
      ska(borjan > 0 && borjan < slut, "filmens register ligger först i filen (faststart)");
      ska(register.includes("avc1") && register.includes("mp4a"), "filmen är H.264 och AAC");
    }

    // Öppnar en sida, och håller reda på allt den frågar efter
    async function oppna(namn, val = {}) {
      const plats = await webb.newContext({ viewport: { width: 1280, height: 800 }, acceptDownloads: true, ...val });
      const sida = await plats.newPage(), fragor = [];
      sida.on("request", r => fragor.push(r.url()));
      sida.on("console", m => { if (m.type() === "error") ska(false, `${namn}: webbläsaren säger ${m.text()}`); });
      sida.on("pageerror", e => ska(false, `${namn}: ${e}`));
      sida.on("response", r => ska(r.status() < 400, `${namn}: ${r.url()} svarar ${r.status()}`));
      await plats.route(u => !u.href.startsWith(bas), r => r.fulfill({ status: 200, headers: { "content-type": "application/octet-stream", "content-disposition": "attachment" }, body: "x" }));
      await sida.goto(`${bas}/${namn}/`);
      return { sida, fragor, plats };
    }
    const bara = fragor => fragor.filter(f => !f.startsWith(bas));
    const rulla = sida => sida.evaluate(async () => { for (const i of document.images) { i.loading = "eager"; await i.decode(); } });
    const text = sida => sida.evaluate(() => document.body.innerText);

    // Hela sidan i olika bredder
    const matt = { dator: { viewport: { width: 1280, height: 800 } }, telefon: { viewport: { width: 412, height: 915 }, hasTouch: true, isMobile: true, userAgent: AGENT.android },
      liggande: { viewport: { width: 915, height: 412 }, hasTouch: true, isMobile: true, userAgent: AGENT.android }, smal: { viewport: { width: 320, height: 640 } } };
    for (const [namn, m] of Object.entries(matt)) for (const fall of ["alla", "ingen"]) {
      const { sida, fragor, plats } = await oppna(fall, { ...m, deviceScaleFactor: bilder ? 2 : 1 });
      await rulla(sida);
      ska(await sida.evaluate(() => document.documentElement.scrollWidth <= innerWidth), `${fall}, ${namn}: sidan är bredare än fönstret`);
      ska(await sida.evaluate(() => [...document.fonts].filter(f => f.status === "loaded").length >= 3), `${fall}, ${namn}: spelets typsnitt används`);
      ska(bara(fragor).length === 0, `${fall}, ${namn}: hämtar från en annan server: ${bara(fragor)}`);
      ska((await plats.cookies()).length === 0, `${fall}, ${namn}: inga kakor`);
      if (bilder && namn !== "smal") {
        fs.mkdirSync(bilder, { recursive: true });
        await sida.waitForTimeout(2500);    // ringen över filmen försvinner
        await sida.screenshot({ path: path.join(bilder, `${fall === "alla" ? "med" : "utan"}-utgava-${namn}.jpg`), fullPage: true, quality: 62, type: "jpeg" });
      }
      await plats.close();
    }

    // Det nya i versionen: hopfällt från början, den utgivna överst, de äldre för sig, och inget som inte är utgivet
    const rubriker = [...fs.readFileSync(ANDRINGAR, "utf8").matchAll(/^## (\d+\.\d+\.\d+)$/gm)].map(m => m[1]);
    const punkter = v => fs.readFileSync(ANDRINGAR, "utf8").split(`\n## ${v}\n`)[1].split("\n## ")[0].split("\n").filter(r => r.startsWith("- ")).length;
    for (const [v, aldre] of [["0.9.1", ["0.9.0"]], ["0.9.2", ["0.9.1", "0.9.0"]]]) for (const [namn, m] of Object.entries(matt)) for (const js of [true, false]) {
      const vem = `nyheterna i ${v}, ${namn}${js ? "" : " utan JavaScript"}`;
      const { sida, fragor, plats } = await oppna("v" + v, { ...m, javaScriptEnabled: js, deviceScaleFactor: bilder ? 2 : 1 });
      const nytt = sida.locator("#nytt"), listan = nytt.locator(":scope > ul"), gamla = nytt.locator(":scope > details");
      const bild = async vad => { if (bilder && js && namn !== "smal") await nytt.screenshot({ path: path.join(bilder, `nytt-${v}-${vad}-${namn}.jpg`), quality: 62, type: "jpeg" }); };
      ska((await nytt.count()) === 1 && (await nytt.locator(":scope > summary").innerText()) === `Vad som är nytt i version ${v}`, `${vem}: rubriken säger den utgivna versionen`);
      ska(!await nytt.evaluate(e => e.open) && !await listan.isVisible() && (await nytt.locator("details[open]").count()) === 0, `${vem}: allt är hopfällt från början`);
      if (bilder && js && namn !== "smal") await sida.locator("#hamta").screenshot({ path: path.join(bilder, `hamta-${v}-${namn}.jpg`), quality: 62, type: "jpeg" });
      await nytt.locator(":scope > summary").click();
      ska(await listan.isVisible() && (await listan.locator("li").count()) === punkter(v), `${vem}: ett tryck visar hela listan`);
      ska((await gamla.locator("summary").allInnerTexts()).join() === aldre.map(a => "Version " + a).join(), `${vem}: de äldre ligger under, i ordning`);
      ska((await gamla.locator("li:visible").count()) === 0, `${vem}: de äldre är hopfällda när listan öppnas`);
      await bild("oppen");
      for (const [i, a] of aldre.entries()) {
        await gamla.nth(i).locator("summary").click();
        ska((await gamla.nth(i).locator("li:visible").count()) === punkter(a), `${vem}: ${a} går att fälla ut`);
      }
      const allt = await sida.evaluate(() => document.body.innerText);
      ska(rubriker.filter(x => !aldre.includes(x) && x !== v).every(x => !allt.includes("Version " + x)) && (v !== "0.9.1" || !allt.includes("Slagfältet")), `${vem}: det som inte är utgivet syns inte`);
      ska((await nytt.locator("a").count()) === 0, `${vem}: inga länkar bland nyheterna`);
      ska(await sida.evaluate(() => document.documentElement.scrollWidth <= innerWidth), `${vem}: listan får plats på bredden`);
      ska(bara(fragor).length === 0, `${vem}: hämtar från en annan server: ${bara(fragor)}`);
      await plats.close();
    }
    { // Tecken och markdown blir rätt html
      const { sida, plats } = await oppna("knepig"), nytt = sida.locator("#nytt");
      await nytt.locator(":scope > summary").click();
      const blir = await nytt.evaluate(e => [...e.children].slice(1).map(b => b.outerHTML.replace(/\n/g, "")));
      ska(JSON.stringify(blir) === JSON.stringify(["<p>Ett stycke på två rader.</p>", "<h3>Under &lt;rubriken&gt;</h3>",
        "<ul><li><b>Räfsa &amp; hö.</b> 3 &lt; 4 &lt;script&gt;alert(1)&lt;/script&gt; och <code>dotnet test &lt;x&gt; {version}</code>. Raden går vidare &lt;!--slut--&gt; här.</li>" +
        "<li><i>Lutat</i>, 2 * 3 * 4 och <b>fet <code>kod</code> i</b>.</li>" +
        '<li>Se <a href="https://jerrhagen.github.io/hallonkriget/?a=1&amp;b=2">hjälpen</a>, koden, filen och knepet.</li></ul>',
        "<details><summary>Version 1.1.0</summary><ul><li>Äldst.</li></ul></details>"]), `texten blir rätt html: ${blir.join("\n")}`);
      ska(!(await sida.content()).includes("Hemligt"), "1.10.0 är nyare än 1.2.3 och finns inte i sidan, inte ens dold");
      await plats.close();
    }
    for (const fall of ["alla", "ingen"]) { // Står versionen inte i CHANGELOG.md, eller finns ingen utgåva, blir det ingen lista
      const { sida, plats } = await oppna(fall);
      ska((await sida.locator("#nytt").count()) === 0 && !(await text(sida)).includes("Vad som är nytt"), `${fall}: ingen lista`);
      await plats.close();
    }

    // Rätt fil till rätt apparat, och beskrivningen kommer fram när man hämtar
    const slut = { windows: "windows.zip", mac: "mac.zip", linux: "linux.tar.gz", android: "android.apk" };
    for (const [vem, userAgent] of Object.entries(AGENT)) {
      const { sida, fragor, plats } = await oppna("alla", { userAgent });
      const vantad = slut[vem], forsta = await sida.locator(".system li").first().getAttribute("data-system");
      ska((await sida.locator(".din").count()) === (vantad ? 1 : 0) && (!vantad || forsta === vem), `${vem}: rätt knapp ligger först (${forsta})`);
      ska((await sida.locator("details[open]").count()) === (vantad ? 1 : 0), `${vem}: bara den egna beskrivningen är öppen`);
      if (vantad) {
        const [hamtat] = await Promise.all([sida.waitForEvent("download"), sida.click("#genvag")]);
        ska(hamtat.url() === `${REPO}/releases/download/v1.2.3/Hallonkriget-1.2.3-${vantad}`, `${vem}: ett tryck hämtar ${hamtat.url()}`);
        ska(await sida.locator("#starta-" + vem).evaluate(e => { const r = e.getBoundingClientRect(); return e.open && r.top < innerHeight && r.bottom > 0; }), `${vem}: beskrivningen syns efter trycket`);
        ska(bara(fragor).length === 1, `${vem}: bara filen hämtas utifrån: ${bara(fragor)}`);
      } else {
        await sida.click("#genvag");
        ska(new URL(sida.url()).hash === "#hamta", `${vem}: knappen överst leder till filerna`);
      }
      await plats.close();
    }
    { // En surfplatta som säger att den är en dator
      const { sida, plats } = await oppna("alla", { userAgent: AGENT.mac, hasTouch: true });
      await sida.evaluate(() => navigator.maxTouchPoints).then(async n => ska(n < 2 || (await sida.locator(".din").count()) === 0, "en iPad får ingen Mac-fil"));
      await plats.close();
    }
    { // Varje knapp för sig
      const { sida, plats } = await oppna("alla", { userAgent: AGENT.windows });
      for (const [vem, vantad] of Object.entries(slut)) {
        const [hamtat] = await Promise.all([sida.waitForEvent("download"), sida.click(`[data-system=${vem}] a`)]);
        ska(hamtat.url().endsWith(vantad), `knappen ${vem} hämtar ${hamtat.url()}`);
        ska(await sida.locator("#starta-" + vem).evaluate(e => e.open), `knappen ${vem} öppnar sin beskrivning`);
      }
      const t = await text(sida);
      ska(t.includes("Version 1.2.3.") && t.includes("187 MB"), "version och storlek står på sidan");
      for (const adress of await sida.locator("a").evaluateAll(l => l.map(a => a.href))) {
        const u = new URL(adress);
        if (adress.startsWith(bas)) ska((await fetch(adress)).ok && (!u.hash || await sida.locator(u.hash).count()), `länken ${adress} finns`);
        else {
          ska(adress === REPO || adress.startsWith(REPO + "/"), `länken ${adress} går till projektet`);
          const i_repot = /\/(?:blob|tree)\/main\/(.+)/.exec(u.pathname);
          if (i_repot) ska(fs.existsSync(path.join(ROOT, i_repot[1])), `${i_repot[1]} finns i repot`);
        }
      }
      await plats.close();
    }

    // Utan apk, och utan utgåva
    {
      const { sida, plats } = await oppna("datorer", { userAgent: AGENT.android });
      ska((await sida.locator(".system li").count()) === 3 && (await sida.locator(".din, #starta-android").count()) === 0 && (await text(sida)).includes("finns det inget att hämta än"), "utan apk säger sidan att Android får vänta");
      await plats.close();
    }
    {
      const { sida, plats } = await oppna("ingen");
      ska((await text(sida)).includes("Spelet går att hämta här när den första utgåvan är ute.") && (await sida.locator('.knapp, .system, details, a[href*="/releases"]').count()) === 0, "utan utgåva finns inga knappar");
      await plats.close();
    }

    // Utan JavaScript: allt går att läsa, och knapparna är vanliga länkar
    {
      const { sida, plats } = await oppna("alla", { javaScriptEnabled: false });
      ska((await sida.locator("details[open]").count()) === 4 && (await sida.locator("#genvag").getAttribute("href")) === "#hamta", "utan JavaScript är alla beskrivningar öppna");
      ska((await sida.locator(".system a").getAttribute("href").catch(() => sida.locator(".system a").first().getAttribute("href"))).startsWith(REPO), "utan JavaScript leder knapparna till filerna");
      await plats.close();
    }

    // Filmen: tyst och still tills någon trycker, sedan går den och går att spola i. Också innan någon utgåva finns
    for (const [namn, fall] of [["dator", "alla"], ["telefon", "alla"], ["telefon", "ingen"]]) {
      const { sida, fragor, plats } = await oppna(fall, matt[namn]), vem = `${fall}, ${namn}`, video = sida.locator("video");
      await sida.waitForTimeout(500);
      ska(await video.evaluate(v => v.paused && v.controls && !v.autoplay) && !fragor.some(f => f.endsWith(".mp4")), `${vem}: filmen hämtas inte förrän någon startar den`);
      const ruta = await video.boundingBox();
      ska(Math.abs(ruta.width / ruta.height - 16 / 9) < 0.01 && ruta.x >= 0 && ruta.x + ruta.width <= matt[namn].viewport.width, `${vem}: filmen har rätt form och får plats: ${JSON.stringify(ruta)}`);
      await video.scrollIntoViewIfNeeded();
      if (matt[namn].hasTouch) await video.tap({ position: { x: 24, y: ruta.height - 50 } });    // startknappen, längst ner till vänster i den här webbläsaren
      else { await video.focus(); await sida.keyboard.press("Space"); }
      await sida.waitForFunction(() => document.querySelector("video").currentTime > 1, null, { timeout: 15000 }).catch(() => {});
      const lage = await video.evaluate(v => ({ tid: v.currentTime, langd: v.duration, bredd: v.videoWidth, ljud: v.webkitAudioDecodedByteCount, helskarm: !!document.fullscreenElement, fel: v.error && v.error.message }));
      ska(lage.tid > 1 && lage.bredd > 0 && lage.ljud > 0 && !lage.helskarm, `${vem}: filmen går på sidan, med bild och ljud: ${JSON.stringify(lage)}`);
      if (bilder && fall === "alla") {
        await video.evaluate(v => { v.pause(); v.currentTime = 52.5; });
        await sida.waitForTimeout(1500);
        await sida.screenshot({ path: path.join(bilder, `filmen-spelas-${namn}.jpg`), quality: 62, type: "jpeg" });
      }
      await video.evaluate(v => { v.currentTime = v.duration - 5; return v.play(); });
      await sida.waitForFunction(() => { const v = document.querySelector("video"); return !v.seeking && v.currentTime > v.duration - 5; }, null, { timeout: 15000 }).then(() => ska(true), () => ska(false, `${vem}: det går att spola i filmen`));
      ska(bara(fragor).length === 0, `${vem}: filmen hämtar inget från en annan server: ${bara(fragor)}`);
      await plats.close();
    }
  } finally {
    await webb.close();
    server.close();
    fs.rmSync(mapp, { recursive: true, force: true });
  }
  console.log(fel.length ? `${fel.length} av ${antal} kontroller föll` : `Alla ${antal} kontroller gick`);
  process.exit(fel.length ? 1 : 0);
})();
