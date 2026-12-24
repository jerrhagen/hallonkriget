# Commands

Alla kommandon en spelare kan ge, och deras serialisering (CommandCodec). Samma format i nätverket och i reprisfiler.

Vad varje kommando betyder och vad A, B och C är står i `CommandType`. Ett nytt kommando läggs sist, så att numren inte ändras, och ett ogiltigt kommando ska inte göra någonting.

Två är särskilda för flera spelare. `SendGoods` skickar varor till en lagkamrat och gör ingenting utan lag. `ComputerTakeover` och `HumanReturns` byter vem som sköter en gård, och ges bara av värden (`net/`), aldrig av ett klick.
