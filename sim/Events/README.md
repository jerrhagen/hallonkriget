# Events

Det som hände i det senaste ticket, för den som tittar: vyn, ljudet och prov. `GameState.Events` töms när ett tick börjar och fylls medan det körs. Läs listan efter varje tick (`IMatch.Ticked`).

- Slagen står i `GameEventKind`, med vilka fält som gäller för varje slag.
- Händelserna är inte en del av tillståndet: inget i simuleringen läser dem, och de ingår inte i `Hash()`. De är ändå desamma på alla datorer, eftersom de följer av tillståndet och kommandona (`sim.tests/Events`).
- Den som börjar titta mitt i en match har inte sett de tidigare händelserna. Det som håller i sig ska därför stå i tillståndet, som `Building.CaptureBy`.

Ett nytt slag: lägg det i `GameEventKind`, anropa `Emit` där det händer och skriv ett test.
