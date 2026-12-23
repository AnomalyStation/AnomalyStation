# machine draft
is-in-the-way-remove-it-first = { CAPITALIZE(CASE($a1, "nom")) } мешает, сначала уберите это!
# machine draft
secure-first = Сначала закрепите { CASE($a1, "acc") }!
# machine draft
you-add-to = Вы добавляете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# machine draft
straps = { $a1 ->
        [loosening] Ослабляем ремни...
       *[tightening] Затягиваем ремни...
    }
# machine draft
loosening = ослабление
# machine draft
tightening = затягивание
# machine draft
straps-2 = { $a1 ->
        [tightened] Ремни затянуты
       *[loosened] Ремни ослаблены
    }
# machine draft
tightened = затянуто
# machine draft
loosened = ослаблено
# machine draft
visor-flipped = визор откинут
# machine draft
looses-a-bit-of-its-shimmer-and = { CAPITALIZE(CASE($a1, "nom")) } теряет часть своего мерцания и глянца...
