"""Planungstest vom leeren Inventar bis zur Hütte mit Feuer, kein Spielcode."""

import argparse
from collections import Counter
from dataclasses import dataclass


@dataclass(frozen=True)
class Schritt:
    ergebnis: str
    verbrauch: dict[str, int]
    voraussetzungen: tuple[str, ...] = ()


# Eine Musterhütte, keine Vorgabe für die Platzierungsreihenfolge im Spiel.
FAHNENFUNDAMENT = 2 + 5
HUETTE = {"Wände": 4 * 3, "Türöffnung": 0, "Tür": 0, "Flachdach": 0}

# Konfigurierbare Startwerte. Ein Schritt erzeugt eine Einheit.
ROUTE = (
    Schritt("Steinwerkzeug", {"Kiesel": 2}),
    Schritt("Stiel", {"Ast": 1}, ("Steinwerkzeug",)),
    Schritt("Spitzhacke", {"Stiel": 1, "Kiesel": 2, "Faser": 2}),
    Schritt("Stiel", {"Ast": 1}, ("Steinwerkzeug",)),
    Schritt("Axt", {"Stiel": 1, "Bruchstein": 3, "Faser": 1}),
    Schritt("Flaggenplan", {}),
    Schritt("Anspruch", {"Holz": FAHNENFUNDAMENT, "Faser": 3, "Flaggenplan": 1}),
    Schritt("Feuerplan", {}, ("Anspruch",)),
    Schritt("Feuer", {"Bruchstein": 4, "Holz": 3, "Feuerplan": 1}, ("Anspruch",)),
    Schritt("Raumplan", {}, ("Anspruch",)),
    Schritt("Hütte", {"Holz": sum(HUETTE.values()), "Raumplan": 1}, ("Anspruch",)),
)
EINRICHTUNG = (
    Schritt("Truhenplan", {}, ("Anspruch",)),
    Schritt("Holztruhe", {"Holz": 5, "Truhenplan": 1}, ("Anspruch",)),
    Schritt("Schlafsackplan", {}, ("Anspruch",)),
    Schritt("Schlafsack", {"Holz": 2, "Faser": 6, "Schlafsackplan": 1}, ("Anspruch",)),
)

# Leeres Tupel: von Hand sammelbar. Es wird nur der tatsächliche Bedarf geholt.
ABBAU = {
    "Kiesel": (),
    "Ast": (),
    "Faser": (),
    "Bruchstein": ("Spitzhacke",),
    "Holz": ("Axt",),
}


def pruefen(route=ROUTE):
    bestand = Counter()
    bedarf = Counter()

    def verlange(aktion, voraussetzungen):
        for name in voraussetzungen:
            if bestand[name] < 1:
                raise ValueError(f"{aktion}: {name} fehlt")

    for schritt in route:
        verlange(schritt.ergebnis, schritt.voraussetzungen)
        for name, anzahl in schritt.verbrauch.items():
            if anzahl <= 0:
                raise ValueError(f"{schritt.ergebnis}: ungültige Menge für {name}")
            fehlt = anzahl - bestand[name]
            if fehlt > 0:
                if name not in ABBAU:
                    raise ValueError(f"{schritt.ergebnis}: {name} fehlt")
                verlange(f"Abbau von {name}", ABBAU[name])
                bedarf[name] += fehlt
                bestand[name] += fehlt
            bestand[name] -= anzahl
        bestand[schritt.ergebnis] += 1

    verlange("Endzustand", ("Steinwerkzeug", "Spitzhacke", "Axt", "Anspruch", "Feuer", "Hütte"))
    return bedarf


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--spieler", type=int, default=2, help="Getrennte Lager (Standard: 2)")
    parser.add_argument("--einrichtung", action="store_true", help="Mit Holztruhe und Schlafsack")
    args = parser.parse_args()
    if args.spieler < 1:
        parser.error("--spieler muss mindestens 1 sein")
    bedarf = pruefen(ROUTE + EINRICHTUNG if args.einrichtung else ROUTE)
    print("Hütte auf Fahnenfundament mit Feuer" + (", Holztruhe und Schlafsack:" if args.einrichtung else ":"))
    for name, menge in bedarf.items():
        print(f"{name}: {menge} pro Person, {menge * args.spieler} für {args.spieler} Lager")
