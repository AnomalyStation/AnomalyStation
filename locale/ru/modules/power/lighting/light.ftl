# machine draft
it-is-turned = Светильник { $a1 ->
        [on] включён
       *[off] выключен
    }.
# BandaStation: code/modules/food_and_drinks/machinery/stove_component.dm
on = включить
# BandaStation: code/datums/components/seclight_attachable.dm
off = выключается
# machine draft
the-has-been-removed = { CAPITALIZE(CASE($a1, "nom")) } убран{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
the-is-burnt-out = { CAPITALIZE(CASE($a1, "nom")) } перегорел{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] и
    }.
# machine draft
the-has-been-smashed = { CAPITALIZE(CASE($a1, "nom")) } разбит{ GENDER($a1) ->
       *[male] {""}
        [female] а
        [neuter] о
        [plural] ы
    }.
# machine draft
its-backup-power-charge-meter-reads = Индикатор резервного заряда показывает { $a1 }%.
# machine draft
there-is-a-already-inserted = Там уже вставлен { $a1 }!
# machine draft
this-type-of-light-requires-a = Этому типу света требуется { CASE($a1, "nom") }!
# machine draft
you-replace = Вы заменяете { CASE($a1, "acc") }.
# machine draft
you-insert = Вы вставляете { CASE($a1, "acc") }.
# machine draft
you-stick-into-the-light-socket = Вы суёте { CASE($a1, "acc") } в патрон лампы!
# machine draft
opens-s-casing = { CAPITALIZE(CASE($a1, "nom")) } открывает корпус { CASE($a2, "gen") }.
# machine draft
you-open-s-casing = Вы открываете корпус { CASE($a1, "gen") }.
# machine draft
you-hear-unscrewing = Вы слышите откручивание.
# machine draft
short-circuits-from-too-powerful-of-a = { CAPITALIZE(CASE($a1, "nom")) } замыкает от слишком мощной батареи!
# machine draft
there-is-no-in-this-light = В этом свете нет { CASE($a1, "gen") }!
# machine draft
you-remove-the-light = Вы снимаете лампу { $a1 }.
# machine draft
you-start-channeling-some-power-through = Вы начинаете направлять немного энергии через { CASE($a1, "acc") } в своё тело.
# machine draft
you-receive-some-charge-from-the = Вы получаете немного заряда от { CASE($a1, "gen") }.
# machine draft
you-cant-receive-charge-from-the = Вы не можете получить заряд от { CASE($a1, "gen") }!
# machine draft
you-telekinetically-remove-the-light = Вы телекинезом извлекаете лампу { $a1 }.
# machine draft
you-feel-your-burning-but-the-light = Вы чувствуете жжение в { CASE($a1, "pre") }, но лампочка начинает поддаваться...
# machine draft
you-manage-to-remove-the-light-shatterin = Вам удаётся снять лампу { CASE($a1, "acc") }, разбив { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] его
        [plural] их
    } при этом.
# machine draft
you-try-to-remove-the-light-but = Вы пытаетесь снять лампу { CASE($a1, "acc") }, но обжигаете об неё руку!
# machine draft
emergency-lights-for-this-fixture-have-b = Аварийное освещение этого светильника { $a1 }.
# BandaStation: code/modules/bitrunning/netpod/_netpod.dm
disabled = выключено
# BandaStation: code/modules/bitrunning/netpod/_netpod.dm
enabled = включено
# machine draft
light-fixture = светильник
    .gen = светильника
    .dat = светильнику
    .acc = светильник
    .ins = светильником
    .pre = светильнике
    .gender = male
# machine draft
a-lighting-fixture = Осветительный прибор.
# machine draft
remove-bulb = Вынуть лампу
