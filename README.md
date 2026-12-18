# ResiliencePatterns

Projekt til System Integration – E2026 om robust kommunikation mellem CheckoutService og RecommendationService.

## Trin 1

Byg løsningen med `dotnet build ResiliencePatterns.slnx` fra projektmappen.

Start tjenesterne i hver sin terminal:

```sh
dotnet run --project src/CheckoutService --urls http://localhost:8081
dotnet run --project src/RecommendationService --urls http://localhost:8082
```

Alternativt kan begge startes med `docker compose up`. Kontrollér `http://localhost:8081/health` og `http://localhost:8082/health`.

Projektplanen ligger i [docs/Projektplan.md](docs/Projektplan.md). Synopsen placeres også i `docs/`.

## Trin 2

Start RecommendationService på port 8082. Åbn [Swagger UI](http://localhost:8082/swagger/index.html), vælg **GET /recommendations** og klik **Try it out**. Udfyld eventuelt `delayMs` og `fail`, og klik **Execute**. Det genererede API-dokument ligger på `/openapi/v1.json`.

Ruten `/recommendations` returnerer to faste demoanbefalinger. Parametrene gælder kun for det enkelte kald.

| Prøv denne rute | Forventet resultat |
| --- | --- |
| `/recommendations` | HTTP 200 med demoanbefalinger |
| `/recommendations?delayMs=1500` | HTTP 200 efter cirka 1,5 sekund |
| `/recommendations?fail=true` | HTTP 503 med en simuleret fejl |
| `/recommendations?delayMs=1500&fail=true` | HTTP 503 efter cirka 1,5 sekund |
| `/recommendations?delayMs=-1` | HTTP 400. Forsinkelsen skal være mellem 0 og 10.000 ms. |

`/health` viser fortsat, om processen svarer. CheckoutService kobles på i trin 3.

## Trin 3

Start begge tjenester, og åbn [CheckoutService i Swagger](http://127.0.0.1:8081/swagger/index.html).
Prøv **GET /checkout** med de samme parametre som i trin 2. Checkout laver ét HTTP-kald til RecommendationService og returnerer dens statuskode og svar. Hvis forbindelsen fejler, svarer Checkout med HTTP 502.

Checkout bruger adressen fra `RecommendationService:BaseUrl`. På Mac peger den på port 8082. Docker Compose peger den på tjenestenavnet `recommendation` og port 8080. Denne baseline bruger HttpClients standardindstillinger og ingen retry eller circuit breaker.

## Trin 4

Vælg `mode` i Checkout Swagger, og læs `X-Recommendation-Attempts` under **Response headers**. Hver tilstand afprøver ét mønster. Udelad `mode` for at bruge baseline.

| Tilstand | Prøv | Forventet resultat |
| --- | --- | --- |
| `Timeout` | `delayMs=1500` | HTTP 504 efter ca. ét sekund |
| `Retry` | `fail=true` | HTTP 503 efter tre forsøg med 250 ms mellem forsøgene |
| `CircuitBreaker` | Send to kald med `fail=true` inden for 20 sekunder fra lukket tilstand, og send straks et normalt kald i samme tilstand | HTTP 503 fra Checkout med nul forsøg i de næste 30 sekunder. Efter pausen kan et succesfuldt prøvekald lukke kredsløbet igen. |

Retry og circuit breaker reagerer på HTTP 503 og forbindelsesfejl. Circuit breaker deler tilstand mellem kald i samme Checkout-proces.
