# Zadatak 34

Kreirati Web server koji klijentu omogućava pretragu pitanja za kvizove korišćenjem Open Trivia Database API-a. Pretraga se može vršiti pomoću filtera koji se definišu u okviru query-a. Spisak pitanja, tačnih i netačnih odgovora koji zadovoljavaju uslov se vraćaju kao odgovor klijentu (pretragu vršiti po broju pitanja i tipu). Svi zahtevi serveru se šalju preko browser-a korišćenjem GET metode. Ukoliko navedena pitanja ne postoje, prikazati grešku klijentu.

Ograničenje veličine

# Primer zahteva

## Multiple pitanja

```txt id="zhbr97"
http://localhost:8080/search?amount=15&type=multiple
```

## Boolean pitanja

```txt id="l0v5mw"
http://localhost:8080/search?amount=5&type=boolean
```
