# Trin 4 – Opfølgende verifikation

Lokale, sekventielle enkeltmålinger af en frisk build af kildekoden fra commit `395ecab` (.NET 10.0.402, Polly.Core 8.6.5). Tjenesterne kørte i separate processer med midlertidige lokale porte. Testen måler klientens samlede svartid mod CheckoutService og værdien af svarheaderen `X-Recommendation-Attempts`. Tælleren registrerer påbegyndte HTTP-forsøg før `GetAsync`. Den måler ikke med sikkerhed antallet af forespørgsler modtaget i RecommendationService.

## Testforløb

1. Start begge services og vælg `mode=CircuitBreaker`. Send et normalt kald, to kald med `fail=true` og et normalt kald inden for samme 20-sekunders målevindue. Forvent fire kald med ét forsøg hver, fordi fejlprocenten er under 100.
2. Genstart CheckoutService for at nulstille circuit breaker. Send to kald med `fail=true` inden for 20 sekunder. Send straks et normalt kald i samme tilstand. Det afvises af Checkout med HTTP 503 og nul forsøg.
3. I de separate tilstande Baseline, Retry og Timeout sendes `delayMs=1500&fail=true`. Derudover sendes `delayMs=-1` med Retry. Dette påvirker ikke den separate circuit-breaker-pipeline.
4. Vent mindst 30 sekunder efter åbningen af kredsløbet, og send to normale kald med `mode=CircuitBreaker`. Prøvekaldet og det efterfølgende kald lykkes.

| Scenarie | HTTP-status | Påbegyndte HTTP-forsøg | Svartid |
| --- | --- | --- | --- |
| Circuit breaker: succes før fejl | 200 | 1 | 25 ms |
| Circuit breaker: første 503 efter succes | 503 | 1 | 6 ms |
| Circuit breaker: anden 503 efter succes | 503 | 1 | 1 ms |
| Circuit breaker: nyt normalt kald efter succes og to fejl | 200 | 1 | 1 ms |
| Circuit breaker: første fejl i frisk proces | 503 | 1 | 22 ms |
| Circuit breaker: anden fejl i frisk proces | 503 | 1 | 2 ms |
| Circuit breaker: normalt kald mens kredsløbet er åbent | 503 | 0 | 6 ms |
| Baseline: forsinkelse og fejl | 503 | 1 | 1505 ms |
| Retry: forsinkelse og fejl | 503 | 3 | 5022 ms |
| Timeout: forsinkelse og fejl | 504 | 1 | 1022 ms |
| Retry: ugyldig forsinkelse | 400 | 1 | 5 ms |
| Circuit breaker: prøvekald efter pause | 200 | 1 | 5 ms |
| Circuit breaker: efterfølgende normalt kald | 200 | 1 | 1 ms |
