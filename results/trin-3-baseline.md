# Trin 3 · Lokal baseline

Enkeltmålinger af HTTP-kald til CheckoutService på Mac. Tiden inkluderer CheckoutService og dens kald til RecommendationService.

| Scenarie | HTTP-status | Målt svartid |
| --- | --- | --- |
| Normal | 200 | 17 ms |
| Forsinkelse | 200 | 1506 ms |
| Fejl | 503 | 4 ms |
| Forsinkelse og fejl | 503 | 1504 ms |
| Ugyldigt interval | 400 | 5 ms |
