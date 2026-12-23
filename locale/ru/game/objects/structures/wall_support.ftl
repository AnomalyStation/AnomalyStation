# BandaStation: modular_bandastation/translations/public/ru_verbs.toml
screws = вкручивает
# BandaStation: modular_bandastation/translations/public/ru_verbs.toml
cut = разрезаете
# machine draft
unscrewed = отвинчено
# machine draft
text = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
         [unfastens] откручивает
        *[fastens] прикручивает
    } { CASE($a3, "acc") }.
# machine draft
you-fasten-to-the-floor = Вы крепите { CASE($a1, "acc") } к полу.
# machine draft
you-unfasten-from-the-floor = Вы откручиваете { CASE($a1, "acc") } от пола.
# machine draft
its-secured-in-place-with-the-rods = Закреплено на месте <b>винтами</b>. Прутья, похоже, можно <b>перекусить</b>.
# machine draft
the-anchoring-screws-are-the-rods-look = Крепёжные винты <b>выкручены</b>. Прутья, похоже, можно <b>перекусить</b>.
# machine draft
anchor = Закрепить
# machine draft
deconstruct = Разобрать
# machine draft
unanchor = Открепить
