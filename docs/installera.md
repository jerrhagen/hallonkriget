# Installera och spela Hallonkriget

Hallonkriget är gratis och finns för Windows och Mac. Det behövs ingen installation: packa upp och starta.

## Windows

1. Packa upp `Hallonkriget-windows.zip` i en egen mapp, till exempel på skrivbordet.
2. Starta `Hallonkriget.exe`.
3. Första gången kan Windows visa "Windows skyddade datorn". Välj Mer information och sedan Kör ändå. Det beror på att spelet inte är signerat.

## Mac

1. Packa upp `Hallonkriget-mac.zip` och dra `Hallonkriget.app` till Program.
2. Första gången: högerklicka på programmet och välj Öppna, och sedan Öppna igen i rutan som kommer. Det beror på att spelet inte är signerat hos Apple.

## Spela tillsammans

En spelare är värd och de andra ansluter till värden. Alla ska ha samma version av spelet; har någon en annan säger spelet nej redan i lobbyn.

1. Värden väljer Flera spelare och Bli värd, och säger sin adress till de andra.
2. De andra väljer Flera spelare, skriver värdens adress och väljer Anslut.
3. Värden väljer karta, alla väljer läger, och värden startar.

Det finns två sätt att nå värden:

- **Ett gemensamt virtuellt nätverk (enklast).** Alla installerar Tailscale eller ZeroTier, som är gratis för en handfull personer, och går med i samma nätverk. Värdens adress är då den adress värdens dator har i det nätverket (i Tailscale står den i programmets lista över enheter, och börjar på 100).
- **En öppen port.** Värden öppnar port 7958 (UDP) i sin router och pekar den mot sin dator. Värdens adress är då hemmets adress mot internet.

Om någon tappar kontakten väntar spelet i högst 30 sekunder. Kommer spelaren tillbaka räknar spelet ikapp; annars tar datorn över gården.

Försvinner värden blir en av de andra värd, och matchen går vidare. Går värden med flit tar det någon sekund. Kraschar värdens dator väntar de andra i 30 sekunder först. För att det ska fungera måste de andra kunna nå den nya värden, vars port är 7958 plus platsen i lobbyn (7959, 7960 och så vidare). I ett gemensamt virtuellt nätverk går det av sig självt, om Windows brandvägg får släppa in spelet. Med en öppen port i värdens router går det inte: då spelar var och en vidare mot datorn.

Om spelet säger att matchen har gått isär har de två datorerna räknat olika. Då sparas en reprisfil hos var och en. Skicka båda filerna till Aron.

## Att bygga programmen själv

Enklast i GitHub Actions, som har allt som behövs: gå till Actions, välj Export och Run workflow (eller kör `gh workflow run export.yml`). När körningen är klar ligger `Hallonkriget-windows` och `Hallonkriget-mac` som filer under den, och båda är provstartade på var sin plattform.

På egen dator, med Godot 4.4.1 .NET och dess exportmallar installerade (i Godot: Editor, Hantera exportmallar):

```
python tools/exportera.py
```

Resultatet hamnar i `bygge/` som `Hallonkriget-windows.zip` och `Hallonkriget-mac.zip`.
