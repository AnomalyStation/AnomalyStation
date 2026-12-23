# machine draft
theres-in-the-charger = В зарядном устройстве { $a1 }.
# machine draft
text = \a { $a1 }
# machine draft
no-cell = нет батареи
# machine draft
current-charge = Текущий заряд: { $a1 }%.
# machine draft
the-status-display-reads-charging-power = Дисплей статуса показывает: зарядка мощности: <b>{ $a1 }</b>.
# machine draft
is-broken = { CAPITALIZE(CASE($a1, "nom")) } сломан{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
isnt-attached-to-the-ground = { CAPITALIZE(CASE($a1, "nom")) } не прикреплён к земле!
# machine draft
there-is-already-a-cell-in-the = В зарядном устройстве уже есть батарея!
# machine draft
blinks-red-as-you-try-to-insert = { CAPITALIZE(CASE($a1, "nom")) } мигает красным, когда вы пытаетесь вставить элемент питания!
# machine draft
inserts-a-cell-into = { CAPITALIZE(CASE($a1, "nom")) } вставляет батарею в { CASE($a2, "acc") }.
# machine draft
you-insert-a-cell-into = Вы вставляете батарею в { CASE($a1, "acc") }.
# machine draft
removes-from = { CAPITALIZE(CASE($a1, "nom")) } снимает { CASE($a2, "acc") } с { CASE($a3, "gen") }.
# BandaStation: code/modules/research/anomaly/anomaly_refinery.dm
you-remove-from = Вы извлекаете { CASE($a1, "acc") } из { CASE($a2, "acc") }.
# machine draft
you-telekinetically-remove-from = Вы телекинетически снимаете { CASE($a1, "acc") } с { CASE($a2, "gen") }.
