# machine draft
no-cartridge = нет картриджа!
# machine draft
out-of-ink = закончились чернила!
# machine draft
vomits-out = { CAPITALIZE(CASE($a1, "nom")) } извергает { CASE($a3, "acc") }!
# machine draft
is-trying-to-inhale-toner-from-it = { CAPITALIZE(CASE($a1, "nom")) } пытается вдохнуть тонер из { CASE($a2, "gen") }! Это могло бы быть попыткой самоубийства, если бы у { CASE($a3, "gen") } был тонер.
# machine draft
it-doesnt-have-a-toner-cartridge-install = В нём не установлен картридж с тонером.
# BandaStation: code/modules/clothing/clothing.dm
high = высоких
# machine draft
empty = пусто
# BandaStation: code/modules/clothing/clothing.dm
low = низких
# machine draft
dangerously-high = опасно высокий
# machine draft
its-ink-levels-look = Уровень чернил: { $a1 ->
        [high] высокий
        [empty] нулевой
        [low] низкий
       *[other] опасно высокий
    }.
# machine draft
already-contains = { CAPITALIZE(CASE($a1, "nom")) } уже содержит { CASE($a2, "acc") }!
# machine draft
you-install-into = Вы устанавливаете { CASE($a1, "acc") } в { CASE($a2, "acc") }.
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
you-remove-from = Вы извлекаете { CASE($a1, "acc") } из { CASE($a2, "acc") }.
# machine draft
is-inhaling-toner-from-it-looks-like = { CAPITALIZE(CASE($a1, "nom")) } вдыхает тонер из { CASE($a2, "gen") }! Похоже на попытку самоубийства!
# machine draft
is-spraying-toner-on-self-from-it = { CAPITALIZE(CASE($a1, "nom")) } обрызгивает себя тонером из { CASE($a3, "gen") }! Похоже на попытку самоубийства.
