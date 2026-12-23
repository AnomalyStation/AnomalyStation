# machine draft
inserts = { CAPITALIZE(CASE($a1, "nom")) } вставляет { CASE($a2, "acc") }.
# machine draft
you-insert = Вы вставляете { CASE($a1, "acc") }.
# BandaStation: code/modules/food_and_drinks/machinery/gibber.dm
is-attached-to-something = Тело { CASE($a1, "gen") } к чему-то пристегнуто!
# machine draft
starts-putting-into-the = { CAPITALIZE(CASE($a1, "nom")) } начинает класть { CASE($a2, "acc") } в { CASE($a3, "acc") }!
# machine draft
starts-emptying-s-contents-onto-the-floo = { CAPITALIZE(CASE($a1, "nom")) } начинает высыпать содержимое { CASE($a2, "gen") } на пол.
# machine draft
you-start-emptying-s-contents-onto-the = Вы начинаете высыпать содержимое { CASE($a1, "gen") } на пол...
# machine draft
you-empty = Вы опустошаете { CASE($a1, "acc") }.
# machine draft
is-already-empty = { CAPITALIZE(CASE($a1, "nom")) } уже пуст{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }!
# machine draft
freight-pod-dispenser-is-recharging-plea = Диспенсер грузовых капсул перезаряжается. Пожалуйста, подождите.
# machine draft
forms-around = { CAPITALIZE(CASE($a1, "nom")) } образуется вокруг { CASE($a2, "gen") }.
# machine draft
materializes-around-you = { CAPITALIZE(CASE($a1, "nom")) } материализуется вокруг вас.
# machine draft
this-station-will-create-a-pod-for = Эта станция создаст для вас капсулу, ждать её не нужно.
