# machine draft
it-has-the-blood-of-fallen-cultist = На нём кровь { $a1 ->
    [one] { $a1 } павшего культиста
   *[other] { $a1 } павших культистов
    }. <b>Поднесение</b> его в дар Нар'Си превратит его в { $a3 ->
    [powerful] мощное
   *[other] обычное
    } оружие культа.
# machine draft
glows-an-unholy-red-and-begins-to = { CAPITALIZE(CASE($a1, "nom")) } вспыхивает нечестивым красным светом и начинает преображаться...
# machine draft
the-blood-of-fallen-cultist-is-absorbed = { CAPITALIZE($a1) } Кровь { $a2 } { $a2 ->
        [one] павшего культиста
       *[many] павших культистов
    } впитывается в { CASE($a4, "acc") }!
