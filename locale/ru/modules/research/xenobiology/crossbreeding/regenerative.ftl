# BandaStation: code/modules/research/xenobiology/crossbreeding/regenerative.dm
will-not-work-on-the-dead = { CAPITALIZE($a1) } не сработает на мёртвых!
# machine draft
crushes-over-the-milky-goo-quickly-regen = { CAPITALIZE(CASE($a1, "nom")) } раздавливает { CASE($a2, "acc") } над { CASE($a3, "ins") }, и молочная слизь быстро заживляет все раны!
# machine draft
you-squeeze-and-it-bursts-over-the = Вы раздавливаете { CASE($a1, "acc") }, и { GENDER($a1) ->
        [female] она
        [neuter] оно
        [plural] они
       *[male] он
    } лопается над { CASE($a2, "ins") }, а молочная слизь заживляет раны.
# machine draft
crushes-over-self-the-milky-goo-quickly = { CAPITALIZE(CASE($a1, "nom")) } раздавливает { CASE($a2, "acc") } над собой, и молочная слизь быстро заживляет все раны!
# BandaStation: code/modules/research/xenobiology/crossbreeding/regenerative.dm
you-squeeze-and-it-bursts-in-your = Вы раздавливаете { CASE($a1, "acc") } и он лопается в вашей руке, покрывая вас молочной слизью, которая быстро заживляет ваши ранения!
# BandaStation: code/modules/research/xenobiology/crossbreeding/regenerative.dm
the-boils-over = { CAPITALIZE($a1) } закипает!
# BandaStation: code/modules/research/xenobiology/crossbreeding/regenerative.dm
the-milky-goo-in-the-extract-gets = Молочное желе из экстракта разливается на пол!
# machine draft
the-milky-goo-hardens-and-reshapes-itsel = Молочная слизь затвердевает и меняет форму, заключая { CASE($a1, "acc") } в себя!
# machine draft
is-too-big-and-immediately-breaks-open = { CAPITALIZE(CASE($a1, "nom")) } слишком велик и тут же ломает { CASE($a2, "acc") }!
# BandaStation: code/modules/research/xenobiology/crossbreeding/regenerative.dm
you-feel-a-strange-electrical-pulse-and = Ты чувствуешь странный электрический импульс, один из твоих электрических приборов перезарядился.
# BandaStation: code/modules/research/xenobiology/crossbreeding/regenerative.dm
the-milky-goo-congeals-into-clothing = Молочное желе застывает в виде одежды!
# BandaStation: code/modules/research/xenobiology/crossbreeding/regenerative.dm
some-of-s-clothing-gets-coated-in = Часть одежды { CASE($a1, "acc") } покрывается желе и становится синей!
# BandaStation: code/modules/research/xenobiology/crossbreeding/regenerative.dm
you-feel-satiated = Ты чувствуешь себя сытым.
# BandaStation: code/modules/research/xenobiology/crossbreeding/regenerative.dm
disappears-in-a-shower-of-sparks = { CAPITALIZE($a1) } испаряется в столпе искр!
# BandaStation: code/modules/research/xenobiology/crossbreeding/regenerative.dm
the-milky-goo-teleports-you-somewhere-it = Молочное желе телепортирует тебя в запомненное место!
# BandaStation: code/modules/research/xenobiology/crossbreeding/regenerative.dm
sparks-briefly-but-is-prevented-from-tel = { CAPITALIZE($a1) } немного искрит, но не может телепортироваться!
# BandaStation: code/modules/research/xenobiology/crossbreeding/regenerative.dm
you-try-to-forget-how-you-feel = Ты пытаешься забыть где ты находился.
# BandaStation: code/modules/research/xenobiology/crossbreeding/regenerative.dm
some-of-the-milky-goo-congeals-in = Часть молочного желе застывает в твоих руках!
# machine draft
the-milky-goo-coating-leaves-a-different = Молочная слизь покрывает { CASE($a1, "acc") } и перекрашивает { GENDER($a1) ->
        [female] её
        [neuter] его
        [plural] их
       *[male] его
    } в другой цвет!
# BandaStation: code/modules/research/xenobiology/crossbreeding/regenerative.dm
you-feel-faster = Ты чувствуешь себя... <i>быстрее.</i>
# BandaStation: code/modules/research/xenobiology/crossbreeding/regenerative.dm
the-suddenly-changes-color = { CAPITALIZE($a1) } внезапно меняет цвет!
# machine draft
you-feel-more-calm = Вы чувствуете себя спокойнее.
# BandaStation: code/modules/research/xenobiology/crossbreeding/regenerative.dm
the-milky-goo-flows-over-falling-into = Молочное желе обтекает по { CASE($a1, "dat") }, стекая в маленькую лужицу.
# BandaStation: code/modules/research/xenobiology/crossbreeding/regenerative.dm
the-milky-goo-flows-from-your-skin = Молочное желе обтекает по тебе, формируя неидеальную копию тебя.
# BandaStation: code/modules/research/xenobiology/crossbreeding/regenerative.dm
some-of-the-milky-goo-sprays-onto = Часть молочного желе попадает так же и на тебя!
# machine draft
slimy-closet = слизистый шкаф
    .gen = слизистого шкафа
    .dat = слизистому шкафу
    .acc = слизистый шкаф
    .ins = слизистым шкафом
    .pre = слизистом шкафу
    .gender = male
# machine draft
looking-closer-it-seems-to-be-made = Если присмотреться, он будто сделан из какой-то твёрдой непрозрачной металлоподобной слизи.
# machine draft
fireproofed = { GENDER($a1) ->
        [female] огнеупорная
        [neuter] огнеупорное
        [plural] огнеупорные
       *[male] огнеупорный
    } { $a1 }
    .gen = { GENDER($a1) ->
        [female] огнеупорной
        [neuter] огнеупорного
        [plural] огнеупорных
       *[male] огнеупорного
    } { CASE($a1, "gen") }
    .dat = { GENDER($a1) ->
        [female] огнеупорной
        [neuter] огнеупорному
        [plural] огнеупорным
       *[male] огнеупорному
    } { CASE($a1, "dat") }
    .acc = { GENDER($a1) ->
        [female] огнеупорную
        [neuter] огнеупорное
        [plural] огнеупорные
       *[male] огнеупорный
    } { CASE($a1, "acc") }
    .ins = { GENDER($a1) ->
        [female] огнеупорной
        [neuter] огнеупорным
        [plural] огнеупорными
       *[male] огнеупорным
    } { CASE($a1, "ins") }
    .pre = { GENDER($a1) ->
        [female] огнеупорной
        [neuter] огнеупорном
        [plural] огнеупорных
       *[male] огнеупорном
    } { CASE($a1, "pre") }
    .gender = { GENDER($a1) }
