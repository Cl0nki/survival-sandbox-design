import unittest
from dataclasses import replace

from startkette import EINRICHTUNG, FAHNENFUNDAMENT, HUETTE, ROUTE, Schritt, pruefen


class StartketteTests(unittest.TestCase):
    def test_bedarf_pro_lager(self):
        self.assertEqual(pruefen(), {
            "Kiesel": 4, "Ast": 2, "Faser": 6, "Bruchstein": 7, "Holz": 22,
        })

    def test_eingerichtetes_lager(self):
        self.assertEqual(pruefen(ROUTE + EINRICHTUNG), {
            "Kiesel": 4, "Ast": 2, "Faser": 12, "Bruchstein": 7, "Holz": 29,
        })

    def test_fahnenfundament_nur_einmal_und_dach_kostenlos(self):
        self.assertEqual(FAHNENFUNDAMENT, 7)
        self.assertEqual(HUETTE["Flachdach"], 0)
        self.assertEqual(HUETTE["Türöffnung"] + HUETTE["Tür"], 0)
        self.assertEqual(FAHNENFUNDAMENT + sum(HUETTE.values()), 19)

    def test_werkzeug_darf_nicht_verbraucht_werden(self):
        route = list(ROUTE)
        route[2] = replace(route[2], verbrauch={**route[2].verbrauch, "Steinwerkzeug": 1})
        with self.assertRaisesRegex(ValueError, "Stiel: Steinwerkzeug fehlt"):
            pruefen(route)

    def test_kein_abbau_ohne_werkzeug(self):
        for material, werkzeug in [("Bruchstein", "Spitzhacke"), ("Holz", "Axt")]:
            with self.subTest(material=material):
                with self.assertRaisesRegex(ValueError, f"{werkzeug} fehlt"):
                    pruefen((Schritt("Test", {material: 1}),))

    def test_flaggenplan_allein_gibt_kein_baurecht(self):
        ohne_anspruch = [s for s in ROUTE if s.ergebnis != "Anspruch"]
        with self.assertRaisesRegex(ValueError, "Feuerplan: Anspruch fehlt"):
            pruefen(ohne_anspruch)

    def test_fertige_objekte_brauchen_plan(self):
        for plan in ("Flaggenplan", "Feuerplan", "Raumplan", "Truhenplan", "Schlafsackplan"):
            with self.subTest(plan=plan):
                with self.assertRaisesRegex(ValueError, f"{plan} fehlt"):
                    pruefen([s for s in ROUTE + EINRICHTUNG if s.ergebnis != plan])
