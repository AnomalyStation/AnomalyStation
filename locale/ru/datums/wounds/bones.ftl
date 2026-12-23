# BandaStation: code/datums/wounds/bones.dm
drops-in-shock = { CAPITALIZE(CASE($a1, "nom")) } бросает { CASE($a2, "acc") } от шока!
# machine draft
the-force-on-your-causes-you-to = <b>Нагрузка на { CASE($a1, "acc") } заставляет вас выронить { CASE($a2, "acc") }!</b>
# BandaStation: code/datums/wounds/bones.dm
you-feel-a-sharp-pain-in-your = Вы чувствуете острую боль в ваших костях, пока они возвращают свою форму!
# machine draft
your-has-recovered-from-its = { CAPITALIZE(CASE($a1, "nom")) } оправил{ GENDER($a1) ->
        [female] ась
        [neuter] ось
        [plural] ись
       *[male] ся
    } от { CASE($a2, "gen") }!
# machine draft
the-fracture-in-your-shoots-with-pain = Перелом в { CASE($a1, "pre") } пронзает болью, когда вы бьёте { CASE($a2, "acc") }!
# machine draft
weakly-strikes-with-broken-recoiling-fro = { CAPITALIZE(CASE($a1, "nom")) } слабо бьёт { CASE($a2, "acc") } сломанной { CASE($a4, "ins") }, отшатываясь от боли!
# machine draft
the-fracture-in-your-explodes-with-pain = Перелом в { CASE($a1, "pre") } взрывается болью, когда { CASE($a2, "nom") } отдаёт!
# BandaStation: code/datums/wounds/bones.dm
a-thin-stream-of-blood-drips-from = Тонкая струйка крови капает из рта { CASE($a1, "gen") } после удара по { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    } груди.
# BandaStation: code/datums/wounds/bones.dm
you-cough-up-a-bit-of-blood = Вы откашливаете немного крови после удара в грудь.
# BandaStation: code/datums/wounds/bones.dm
blood-spews-out-of-s-mouth-from = Кровь брызгает из рта { CASE($a1, "gen") } после удара по { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    } груди!
# BandaStation: code/datums/wounds/bones.dm
you-spit-out-a-string-of-blood = Вы сплевываете струйкой крови после удара в грудь!
# BandaStation: code/datums/wounds/bones.dm
blood-spurts-out-of-s-mouth-from = Кровь фонтанирует из рта { CASE($a1, "gen") } после удара по { GENDER($a1) ->
       *[male] его
        [female] её
        [neuter] их
        [plural] их
    } груди!
# BandaStation: code/datums/wounds/bones.dm
you-choke-up-on-a-spray-of = Вы задыхаетесь от струи крови после удара в грудь!
# machine draft
text = , { $a1 }
# BandaStation: code/datums/wounds/bones.dm
and-appears-to-be-reforming-itself-under = и, похоже, начинает восстанавливаться под хирургической лентой!
# BandaStation: code/datums/wounds/bones.dm
with-fizzing-flecks-of-blue-bone-gel = с шипящими кусочками синего костного геля, что искрами разлетается от кости!
# machine draft
is-already-coated-with-bone-gel = { CAPITALIZE(CASE($a2, "nom")) } { $a1 } уже покрыт{ GENDER($a2) ->
        [female] а
        [neuter] о
        [plural] ы
       *[male] {""}
    } костным гелем!
# BandaStation: code/datums/wounds/bones.dm
your = у вас
# machine draft
s = { CASE($a1, "gen") }
# machine draft
begins-hastily-applying-to-s = { CAPITALIZE(CASE($a1, "nom")) } поспешно начинает наносить { CASE($a2, "acc") } на { CASE($a4, "acc") } { CASE($a3, "gen") }...
# BandaStation: code/datums/wounds/burns.dm
your-2 = вас
# machine draft
finishes-applying-to-s-emitting-a-fizzin = { CAPITALIZE(CASE($a1, "nom")) } заканчивает наносить { CASE($a2, "acc") } на { CASE($a3, "acc") } { CASE($a4, "gen") }, издавая шипение!
# machine draft
you-finish-applying-to-s = Вы заканчиваете наносить { CASE($a1, "acc") } на { CASE($a3, "acc") } { CASE($a2, "gen") }!
# machine draft
finishes-applying-to-your-and-you-can = { CAPITALIZE(CASE($a1, "nom")) } заканчивает накладывать { CASE($a2, "acc") } на { CASE($a3, "acc") }, и вы чувствуете, как кости взрываются болью, пока начинают плавиться и восстанавливаться!
# machine draft
fails-to-finish-applying-to-passing-out = { CAPITALIZE(CASE($a1, "nom")) } не может закончить наносить { CASE($a2, "acc") } на { CASE($a4, "acc") }, теряя сознание от боли!
# machine draft
finishes-applying-to-grimacing-from-the = { CAPITALIZE(CASE($a1, "nom")) } заканчивает наносить { CASE($a2, "acc") } на { CASE($a4, "acc") }, морщась от боли!
# machine draft
you-finish-applying-to-your-and-your = Вы заканчиваете наносить { CASE($a1, "acc") } на { GENDER($a2) ->
        [female] свою
        [neuter] своё
        [plural] свои
       *[male] свой
    } { CASE($a2, "acc") }, и ваши кости взрываются болью!
# machine draft
begins-applying-to-s = { CAPITALIZE(CASE($a1, "nom")) } начинает накладывать { CASE($a2, "acc") } на { CASE($a4, "acc") } { CASE($a3, "gen") }...
# machine draft
you-begin-applying-to = Вы начинаете наносить { CASE($a1, "acc") } на { CASE($a3, "acc") } у { $a2 }...
# machine draft
finishes-applying-to-your-and-you-feel = { CAPITALIZE(CASE($a1, "nom")) } заканчивает накладывать { CASE($a2, "acc") } на { CASE($a3, "acc") }, и вы чувствуете забавное шипучее покалывание, когда кости начинают восстанавливаться!
# machine draft
finishes-applying-to-emitting-a-funny-fi = { CAPITALIZE(CASE($a1, "nom")) } заканчивает наносить { CASE($a2, "acc") } на { CASE($a4, "acc") }, издавая забавное шипение!
# machine draft
you-finish-applying-to-your-and-feel = Вы заканчиваете накладывать { CASE($a1, "acc") } на { CASE($a2, "acc") } и чувствуете забавное шипучее покалывание, пока кость начинает восстанавливаться!
# machine draft
is-already-wrapped-in-and-reforming = { CAPITALIZE(CASE($a2, "nom")) } { $a1 } уже обёрнут{ GENDER($a2) ->
        [female] а
        [neuter] о
        [plural] ы
       *[male] {""}
    } в { CASE($a3, "acc") } и восстанавливается!
# machine draft
finishes-applying-to-your-you-immediatel = { CAPITALIZE(CASE($a1, "nom")) } заканчивает наносить { CASE($a2, "acc") } на { CASE($a3, "acc") }, и вы сразу чувствуете, как ваши кости начинают восстанавливаться!
# machine draft
finishes-applying-to = { CAPITALIZE(CASE($a1, "nom")) } заканчивает накладывать { CASE($a2, "acc") } на { CASE($a4, "acc") }!
# machine draft
you-finish-applying-to-your-and-you = Вы заканчиваете накладывать { CASE($a1, "acc") } на { CASE($a2, "acc") }, и сразу чувствуете, как ваши кости начинают восстанавливаться!
# BandaStation: code/datums/wounds/bones.dm
recommended-treatment-apply-bone-gel-dir = Рекомендуемое лечение: Нанесите костный гель непосредственно на повреждённую конечность. Существо из костей, похоже, не так сильно реагирует на нанесение костного геля, как особь с плотью. Хирургическая лента также будет ненужен.{"\u000A"}
# machine draft
text-2 = { $a1 }{"\u000A"}
# BandaStation: code/datums/wounds/bones.dm
note-bone-regeneration-in-effect-bone-is = Примечание: Регенерация костей в процессе. Кости восстановлены на { $a1 }%.
# BandaStation: code/datums/wounds/bones.dm
alternative-treatment-apply-bone-gel-dir = Альтернативное лечение: Нанесите костный гель непосредственно на повреждённую конечность, затем нанесите хирургическую ленту, чтобы начать регенерацию костей. Это крайне болезненно и медленно, рекомендуется только в крайних случаях.{"\u000A"}
# BandaStation: code/datums/wounds/bones.dm
continue-alternative-treatment-apply-sur = Продолжайте альтернативное лечение: Нанесите хирургическую ленту непосредственно на повреждённую конечность, чтобы начать регенерацию костей. Обратите внимание, что это крайне болезненно и медленно, хотя сон или лежание ускорят восстановление.
# machine draft
cranial-trauma-detected-patient-will-suf = Обнаружена черепная травма: пациента будут мучить случайные приступы { $a1 ->
         [mild] лёгких
        *[severe] тяжёлых
    } травм мозга, пока кость не будет восстановлена.
# BandaStation: code/datums/wounds/bones.dm
mild = незначительных
# BandaStation: code/modules/surgery/bodyparts/_bodyparts.dm
severe = тяжёлые
# BandaStation: code/datums/wounds/bones.dm
ribcage-trauma-detected-further-trauma-t = Обнаружена травма грудной клетки: Дальнейшая травма груди, вероятно, усугубит внутреннее кровотечение до восстановления кости.
# BandaStation: code/datums/wounds/bones.dm
the-bones-in-this-limb-appear-badly = Кости выглядят сильно поврежденными.
# machine draft
it-feels-dislocated = Ощущение вывиха!
# machine draft
s-dislocated-pops-back-into-place = { CAPITALIZE(CASE($a2, "nom")) } { CASE($a1, "gen") } с хлопком вправляется на место!
# machine draft
your-dislocated-pops-back-into-place-ow = { CAPITALIZE(CASE($a1, "nom")) } с хлопком встаёт на место! Ай!
# machine draft
you-must-have-in-an-aggressive-grab = Чтобы вылечить { CASE($a3, "acc") }, вы должны держать { CASE($a1, "acc") } в агрессивном захвате!
# machine draft
begins-twisting-and-straining-s-dislocat = { CAPITALIZE(CASE($a1, "nom")) } начинает выкручивать и растягивать вывихнутую { CASE($a3, "acc") } { CASE($a2, "gen") }!
# machine draft
you-begin-twisting-and-straining-s-dislo = Вы начинаете выкручивать и растягивать вывихнутую { CASE($a2, "acc") } { CASE($a1, "gen") }...
# machine draft
begins-twisting-and-straining-your-dislo = { CAPITALIZE(CASE($a1, "nom")) } начинает выкручивать и растягивать вашу вывихнутую { CASE($a2, "acc") }!
# machine draft
snaps-s-dislocated-back-into-place = { CAPITALIZE(CASE($a1, "nom")) } вправляет вывихнутую { CASE($a3, "acc") } { CASE($a2, "gen") } на место!
# machine draft
you-snap-s-dislocated-back-into-place = Вы вправляете вывихнутую { CASE($a2, "acc") } { CASE($a1, "gen") } на место!
# machine draft
snaps-your-dislocated-back-into-place = { CAPITALIZE(CASE($a1, "nom")) } вправляет вашу вывихнутую { CASE($a2, "acc") } на место!
# machine draft
wrenches-s-dislocated-around-painfully = { CAPITALIZE(CASE($a1, "nom")) } болезненно выкручивает вывихнутую { CASE($a3, "acc") } { CASE($a2, "gen") }!
# machine draft
you-wrench-s-dislocated-around-painfully = Вы болезненно выкручиваете вывихнутую { CASE($a2, "acc") } { CASE($a1, "gen") }!
# machine draft
wrenches-your-dislocated-around-painfull = { CAPITALIZE(CASE($a1, "nom")) } болезненно выкручивает вашу вывихнутую { CASE($a2, "acc") }!
# machine draft
snaps-s-dislocated-with-a-sickening-crac = { CAPITALIZE(CASE($a1, "nom")) } вправляет вывихнутую { CASE($a3, "acc") } { CASE($a2, "gen") } с тошнотворным хрустом!
# machine draft
you-snap-s-dislocated-with-a-sickening = Вы вправляете вывихнутую { CASE($a2, "acc") } { CASE($a1, "gen") } с тошнотворным хрустом!
# machine draft
snaps-your-dislocated-with-a-sickening-c = { CAPITALIZE(CASE($a1, "nom")) } вправляет вашу вывихнутую { CASE($a2, "acc") } с тошнотворным хрустом!
# machine draft
begins-resetting-with = { CAPITALIZE(CASE($a1, "nom")) } { $a2 } начинает вправлять { CASE($a4, "acc") } с помощью { CASE($a5, "gen") }.
# BandaStation: code/datums/wounds/bones.dm
expertly = опытно
# machine draft
you-begin-resetting-your-with = Вы начинаете вправлять { CASE($a1, "acc") } с помощью { CASE($a2, "gen") }{ $a3 }...
# BandaStation: code/datums/wounds/bones.dm
keeping-the-holo-images-indications-in-m = , держа в голове показатели сканера
# machine draft
begins-resetting-s-with = { CAPITALIZE(CASE($a1, "nom")) } начинает { $a2 } вправлять { CASE($a4, "acc") } у { CASE($a3, "gen") } с помощью { CASE($a5, "gen") }...
# machine draft
you-begin-resetting-s-with = Вы начинаете вправлять { CASE($a2, "acc") } у { CASE($a1, "gen") } с помощью { CASE($a3, "gen") }{ $a4 }...
# machine draft
finishes-resetting = { CAPITALIZE(CASE($a1, "nom")) } заканчивает вправлять { CASE($a3, "acc") }!
# machine draft
you-reset-your = Вы вправляете себе { CASE($a1, "acc") }!
# machine draft
finishes-resetting-s = { CAPITALIZE(CASE($a1, "nom")) } заканчивает вправлять { CASE($a3, "acc") } у { CASE($a2, "gen") }!
# machine draft
you-finish-resetting-s = Вы заканчиваете вправлять { CASE($a2, "acc") } у { CASE($a1, "gen") }!
# machine draft
resets-your = { CAPITALIZE(CASE($a1, "nom")) } вправляет вам { CASE($a2, "acc") }!
# BandaStation: code/datums/wounds/bones.dm
splits-open-exposing-a-bare-cracked-skul = раскрывается, обнажая голую, треснувшую черепную кость сквозь плоть и кровь
# BandaStation: code/datums/wounds/bones.dm
has-an-unsettling-indent-with-bits-of = имеет тревожную вмятину, из которой торчат кусочки черепа
# machine draft
you-fail-to-strike-as-the-fracture = Вам не удаётся ударить { CASE($a1, "acc") }: перелом в { CASE($a2, "pre") } вспыхивает невыносимой болью!
# machine draft
you-begin-hastily-applying-to-disregardi = Вы спешно начинаете накладывать { CASE($a1, "acc") } на { CASE($a3, "acc") } у { $a2 }, не обращая внимания на предупреждение на этикетке...
# machine draft
you-pass-out-from-the-pain-of = Вы теряете сознание от боли, накладывая { CASE($a1, "acc") } на { CASE($a2, "acc") }, так и не закончив!
# machine draft
must-be-coated-with-bone-gel-to = Чтобы провести эту экстренную операцию, { CASE($a2, "acc") } { $a1 } нужно покрыть костным гелем!
