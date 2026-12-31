// Känner igen besökarens apparat och lägger rätt fil först. Utan JavaScript syns alla filer och alla beskrivningar.
(function () {
  "use strict";
  var om = navigator.userAgent, fingrar = navigator.maxTouchPoints > 1;

  // En iPad säger att den är en Mac, och en surfplatta med Android kan säga att den är Linux. Då gissar sidan inte.
  var system = /Android/.test(om) ? "android"
    : /iPhone|iPad|iPod/.test(om) || fingrar && /Macintosh|Linux/.test(om) ? ""
    : /Windows/.test(om) ? "windows"
    : /Macintosh/.test(om) ? "mac"
    : /Linux/.test(om) ? "linux" : "";

  document.querySelectorAll('details[id^="starta-"]').forEach(function (d) { d.open = d.id === "starta-" + system; });

  var din = system && document.querySelector('[data-system="' + system + '"]');
  if (din) {
    din.classList.add("din");
    din.parentNode.prepend(din);
    var fil = din.querySelector("a"), namn = fil.querySelector("b"), genvag = document.getElementById("genvag");
    genvag.href = fil.href;
    genvag.textContent = namn.textContent = "Hämta till " + namn.textContent;
    genvag.addEventListener("click", function () { visa(system); });
  }

  document.querySelectorAll("[data-system]").forEach(function (rad) {
    rad.querySelector("a").addEventListener("click", function () { visa(rad.dataset.system); });
  });

  // Filen hämtas i bakgrunden. Under tiden visar sidan vad man gör med den.
  function visa(vilket) {
    var hur = document.getElementById("starta-" + vilket);
    hur.open = true;
    hur.scrollIntoView();
  }
})();
