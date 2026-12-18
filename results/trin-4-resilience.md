# Trin 4 · Lokale enkeltmålinger

Kald gennem CheckoutService på Mac, med begge tjenester i gang. Tiden inkluderer det lokale HTTP-kald til Checkout. Forsøg tælles før GetAsync og angiver påbegyndte udgående HTTP-forsøg.

| Scenarie | HTTP-status | Påbegyndte HTTP-forsøg mod Recommendation | Svartid |
| --- | --- | --- | --- |
| Baseline med forsinkelse | 200 | 1 | 1534 ms |
| Timeout med samme forsinkelse | 504 | 1 | 1023 ms |
| Retry ved vedvarende fejl | 503 | 3 | 508 ms |
| Retry ved ugyldig forsinkelse | 400 | 1 | 1 ms |
| Circuit breaker: første fejl | 503 | 1 | 2 ms |
| Circuit breaker: anden fejl | 503 | 1 | 1 ms |
| Circuit breaker: efterfølgende normalt kald mens kredsløbet er åbent | 503 | 0 | 1 ms |
| Circuit breaker: prøvekald efter pausen | 200 | 1 | 2 ms |
| Circuit breaker: normalt kald efter prøvekald | 200 | 1 | 1 ms |
