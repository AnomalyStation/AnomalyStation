# BandaStation: code/_onclick/hud/screen_objects/alert.dm
do-you-have-any-last-words = Что Вы хотите сказать напоследок?
# machine draft
is-offering = { CAPITALIZE(CASE($a1, "nom")) } предлагает { CASE($a2, "acc") }
# machine draft
is-offering-2 = { CAPITALIZE(CASE($a1, "nom")) } предлагает { CASE($a2, "acc") }. { $a3 }
# BandaStation: code/_onclick/hud/screen_objects/alert.dm
is-offering-you-the-following-item-click = { $a1 } предлагает Вам предмет (нажмите на уведомление чтобы взять!):
# machine draft
a-high-five = дать пять
# BandaStation: code/_onclick/hud/screen_objects/alert.dm
rushes-in-to-high-five-but = { $a1 } спешит, чтобы дать пять { $a2 }, но...
# BandaStation: code/_onclick/hud/screen_objects/alert.dm
falls-for-your-trick-just-as-planned = { CAPITALIZE($a1) } попался на твой трюк, как и планировалось, бросившись за несуществующей пятнюней! Классика!
# BandaStation: code/_onclick/hud/screen_objects/alert.dm
you-go-in-for-s-high-five = Ты тянешься, чтобы дать { $a1 } пять, но...
# BandaStation: code/_onclick/hud/screen_objects/alert.dm
pulls-away-from-s-slap-at-the = { CAPITALIZE($a1) } убирает руку от шлепка { $a2 } в последнюю секунду, полностью уклоняясь от пятюни!
# machine draft
fails-to-make-contact-with-your-hand = { CAPITALIZE(CASE($a1, "nom")) } не дотягивается до вашей руки, выставляя себя полным дураком!
# BandaStation: code/_onclick/hud/screen_objects/alert.dm
you-hear-a-disappointing-sound-of-flesh = Вы слышите разочаровывающий звук того, как плоть не соприкасается с плотью!
# BandaStation: code/_onclick/hud/screen_objects/alert.dm
no-pulls-hand-away-from-yours-youre = НЕТ! { $a1 } ОТДЕРГИВАЕТ СВОЮ РУКУ! ТЫ ДЕЙСТВУЕШЬ СЛИШКОМ МЕДЛЕННО!
# machine draft
s-arm-appears-tensed-up-as-if = Рука { CASE($a1, "gen") } напряжена, будто { WORD($a2) } вот-вот резко отдёрн{ GENDER($a2) ->
        [plural] ут
       *[other] ет
    } её...
# machine draft
click-this-alert-to-take-it-and = Нажмите на это уведомление и позвольте { CASE($a1, "dat") } таскать вас за собой!
# machine draft
text = { WORD($a1) } { $a2 }
# BandaStation: code/_onclick/hud/screen_objects/alert.dm
click-this-alert-to-let-them-help = Нажмите на это уведомление, чтобы вам помогли подняться!
# machine draft
poll = { $a1 ->
        [Leave] Покинуть опрос
       *[Enter] Участвовать в опросе
    }
# machine draft
never-for-this-round = { $a1 }«Никогда в этом раунде»
# BandaStation: code/_onclick/hud/screen_objects/alert.dm
recharging-stations-are-available-in = {" "}Станции зарядки доступны в { $a1 }.
# BandaStation: code/_onclick/hud/screen_objects/alert.dm
power-ports-are-available-in = {" "}Зарядники мехов доступны в { $a1 }.
# BandaStation
alert = Предупреждение
# BandaStation
crushing-gravity = Сокрушительная гравитация
# BandaStation: code/_onclick/hud/screen_objects/alert.dm
youre-getting-crushed-by-high-gravity-pi-2 = Вас давит высокая гравитация, из-за чего подбор предметов и передвижение замедлятся. Также вы чувствуете как ваши кости начинают трещать!
# machine draft
something-seems-to-have-gone-wrong-with = Кажется, с этим оповещением что-то пошло не так, пожалуйста, сообщите об этой ошибке
# machine draft
choking-no-o2 = Удушье (нет O2)
# machine draft
youre-not-getting-enough-oxygen-find-som = Вам не хватает кислорода. Найдите место с нормальным воздухом, пока не потеряли сознание! В коробке в вашем рюкзаке лежат кислородный баллон и дыхательная маска.
# machine draft
choking-o2 = Удушье (O2)
# machine draft
theres-too-much-oxygen-in-the-air = В воздухе слишком много кислорода, и вы им дышите! Найдите место с нормальным воздухом, пока не потеряли сознание!
# machine draft
choking-no-n2 = Удушье (нет N2)
# machine draft
youre-not-getting-enough-nitrogen-find-s = Вам не хватает азота. Найдите место с нормальным воздухом, пока не потеряли сознание!
# machine draft
choking-n2 = Удушье (N2)
# machine draft
theres-too-much-nitrogen-in-the-air = В воздухе слишком много азота, и вы им дышите! Найдите место с нормальным воздухом, пока не потеряли сознание!
# machine draft
choking-no-co2 = Удушье (нет CO2)
# machine draft
youre-not-getting-enough-carbon-dioxide = Вам не хватает углекислого газа. Найдите место с нормальным воздухом, пока не потеряли сознание!
# machine draft
choking-co2 = Удушье (CO2)
# machine draft
theres-too-much-carbon-dioxide-in-the = В воздухе слишком много углекислого газа, и вы им дышите! Найдите место с нормальным воздухом, пока не потеряли сознание!
# machine draft
choking-no-plasma = Удушье (нет плазмы)
# machine draft
youre-not-getting-enough-plasma-find-som = Вам не хватает плазмы. Найдите место с нормальным воздухом, пока не потеряли сознание! В коробке в вашем рюкзаке лежит запасной баллон с плазмой.
# machine draft
choking-plasma = Удушье (плазма)
# machine draft
theres-highly-flammable-toxic-plasma-in = В воздухе легковоспламеняющаяся ядовитая плазма, и вы ею дышите. Найдите свежий воздух. В коробке в вашем рюкзаке лежат кислородный баллон и дыхательная маска.
# machine draft
choking-no-n2o = Удушье (нет N2O)
# machine draft
youre-not-getting-enough-n2o-find-some = Вам не хватает N2O. Найдите место с нормальным воздухом, пока не потеряли сознание!
# machine draft
choking-n2o = Удушье (N2O)
# machine draft
theres-sleeping-gas-in-the-air-and = В воздухе усыпляющий газ, и вы им дышите. Найдите свежий воздух. В коробке в вашем рюкзаке лежат кислородный баллон и дыхательная маска.
# machine draft
negative-gravity = Отрицательная гравитация
# machine draft
youre-getting-pulled-upwards-while-you-w = Вас тянет вверх. Зато можно больше не бояться упасть вниз, хотя теперь вы можете случайно упасть вверх!
# machine draft
weightless = Невесомость
# machine draft
gravity-has-ceased-affecting-you-and-you = Гравитация перестала на вас действовать, и вы бесцельно парите. Чтобы двигаться, нужно оттолкнуться от чего-то большого и тяжёлого, например от стены или решётки. Реактивный ранец позволит свободно перемещаться. Магнитные ботинки позволят нормально ходить по полу. Если их нет, можно бросать предметы, использовать огнетушитель или стрелять из оружия, чтобы двигаться по третьему закону Ньютона.
# machine draft
high-gravity = Высокая гравитация
# machine draft
youre-getting-crushed-by-high-gravity-pi = Вас придавливает высокая гравитация, подбирать предметы и двигаться вы будете медленнее.
# machine draft
succumb = Сдаться
# machine draft
shuffle-off-this-mortal-coil = Покинуть этот бренный мир.
# machine draft
your-blood-sense-is-leading-you-to = Чувство крови ведёт вас к { CASE($a1, "dat") }
# machine draft
narsie-demands-that-be-sacrificed-before = Нар'Си требует принести в жертву { CASE($a1, "acc") }, прежде чем сможет начаться ритуал призыва.
# machine draft
the-sacrifice-is-complete-summon-narsie = Жертвоприношение свершилось, призовите Нар'Си! Призыв возможен только здесь: { $a1 }!
# machine draft
you-can-no-longer-sense-your-targets = Вы больше не чувствуете присутствия своей цели.
# machine draft
you-are-currently-tracking-in = Сейчас вы отслеживаете { CASE($a1, "acc") }. Место: { $a2 }
# machine draft
examine = Осмотреть
# machine draft
take = Взять { CASE($a1, "acc") }
# machine draft
jump-to = Переместиться
# machine draft
cancel = Отменить:{" "}
