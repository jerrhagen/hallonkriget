# Commands

Alla kommandon en spelare kan ge, och deras serialisering (CommandCodec). Samma format i nätverket och i reprisfiler.

Vad varje kommando betyder och vad A, B och C är står i `CommandType`. Ett nytt kommando läggs sist, så att numren inte ändras, och ett ogiltigt kommando ska inte göra någonting.
