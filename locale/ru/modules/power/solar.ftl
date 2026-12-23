# machine draft
takes-the-glass-off = { CAPITALIZE(CASE($a1, "nom")) } снимает стекло с { CASE($a2, "gen") }.
# machine draft
you-take-the-glass-off = Вы снимаете стекло с { CASE($a1, "gen") }.
# machine draft
something-in-the-way = что-то мешает!
# machine draft
the-tracker-only-accepts-standard-un-rei = Трекер принимает только обычное неармированное стекло.
# machine draft
you-dont-have-enough-glass-to-complete = У вас недостаточно стекла, чтобы завершить трекер.
# machine draft
places-the-glass-on-the-solar-assembly = { CAPITALIZE(CASE($a1, "nom")) } кладёт стекло на солнечную сборку.
# machine draft
you-place-the-glass-on-the-solar = Вы кладёте стекло на солнечную сборку.
# machine draft
inserts-the-electronics-into-the-solar-a = { CAPITALIZE(CASE($a1, "nom")) } вставляет электронику в сборку солнечной панели.
# machine draft
you-insert-the-electronics-into-the-sola = Вы вставляете электронику в сборку солнечной панели.
# machine draft
you-need-to-secure-the-assembly-before = Нужно закрепить сборку, прежде чем добавлять стекло.
# machine draft
you-need-at-least-two-sheets-of = Для завершения солнечной панели нужно не менее двух листов стекла!
# machine draft
cant-secure-in-space = нельзя закрепить в космосе!
# machine draft
secured-assembly-in-the-way = мешает закреплённая сборка!
# machine draft
wrenches-the-solar-assembly = { CAPITALIZE(CASE($a1, "nom")) } { $a2 ->
        [un] откручивает солнечную сборку
       *[other] прикручивает солнечную сборку на место
    }.
# BandaStation: code/game/objects/objs.dm
un = от
# machine draft
into-place = {" "}на место
# machine draft
you-wrench-the-solar-assembly = Вы { $a1 ->
        [un] откручиваете солнечную сборку
       *[other] прикручиваете солнечную сборку на место
    }.
# machine draft
takes-out-the-electronics-from-the-solar = { CAPITALIZE(CASE($a1, "nom")) } достаёт электронику из солнечной сборки.
# machine draft
you-take-out-the-electronics-from-the = Вы достаёте электронику из солнечной сборки.
# machine draft
the-broken-glass-falls-out = Разбитое стекло выпадает.
# machine draft
you-disconnect-the-monitor = Вы отсоединяете монитор.
# machine draft
the-solar-array-will-only-accept-glass = Солнечная панель принимает только стекло или неармированные стеклянные сплавы.
