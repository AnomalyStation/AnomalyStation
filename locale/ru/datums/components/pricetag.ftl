# machine draft
pricetag-sale = Ценник: распродажа { CASE($a1, "gen") }
# machine draft
sale-of-recorded-added-to-account = Продажа { CASE($a1, "gen") } зафиксирована. На счёт зачислено { $a2 } { $a2 ->
        [one] кредит
        [few] кредита
       *[many] кредитов
    }.
